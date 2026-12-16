<#
.SYNOPSIS
    Creates a verified, compressed backup of the [fitness-home] SQL Server Express database.
.DESCRIPTION
    Executes BACKUP DATABASE WITH CHECKSUM, verifies integrity with RESTORE VERIFYONLY,
    compresses the .bak to a timestamped .zip archive (since SQL Express does not support
    native BACKUP WITH COMPRESSION), deletes the uncompressed .bak, prunes expired archives,
    and optionally copies the verified archive to an off-site folder (NAS/OneDrive/USB).
#>
[CmdletBinding()]
param(
    [string]$SqlServerInstance = '.\SQLEXPRESS',
    [string]$DatabaseName = 'fitness-home',
    [string]$BackupRoot = 'C:\ProgramData\FitnessHome\backups',
    [int]$RetentionDays = 30,
    [string]$OffsiteCopyPath = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Write-BackupLog {
    param([string]$Message, [string]$Level = 'INFO')
    $logDir = Join-Path $env:ProgramData 'FitnessHome\logs'
    if (-not (Test-Path $logDir)) {
        [void](New-Item -Path $logDir -ItemType Directory -Force)
    }
    $line = "{0} [{1}] {2}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Level, $Message
    Add-Content -Path (Join-Path $logDir 'backup.log') -Value $line
    Write-Host $line
}

function Ensure-BackupFolderPermissions {
    param([string]$Folder)

    if (-not (Test-Path $Folder)) {
        [void](New-Item -Path $Folder -ItemType Directory -Force)
    }

    try {
        $acl = Get-Acl -Path $Folder
        $sqlSvcSid = 'NT SERVICE\MSSQL$SQLEXPRESS'
        $account = New-Object System.Security.Principal.NTAccount($sqlSvcSid)
        $inherit = [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [System.Security.AccessControl.InheritanceFlags]::ObjectInherit
        $prop = [System.Security.AccessControl.PropagationFlags]::None
        $rule = New-Object System.Security.AccessControl.FileSystemAccessRule($account, 'Modify', $inherit, $prop, 'Allow')
        $acl.AddAccessRule($rule)
        Set-Acl -Path $Folder -AclObject $acl
    }
    catch {
        Write-BackupLog "Could not adjust ACL for NT SERVICE\MSSQL`$SQLEXPRESS on '$Folder': $($_.Exception.Message)" 'WARN'
    }
}

$bakFile = $null
try {
    Ensure-BackupFolderPermissions -Folder $BackupRoot

    $timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
    $safeName = $DatabaseName -replace '[^a-zA-Z0-9_-]', '_'
    $bakFile = Join-Path $BackupRoot "${safeName}_${timestamp}.bak"
    $zipFile = Join-Path $BackupRoot "${safeName}_${timestamp}.zip"

    $dbBracket = $DatabaseName.Replace(']', ']]')
    $bakLiteral = $bakFile.Replace("'", "''")

    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $builder['Data Source'] = $SqlServerInstance
    $builder['Initial Catalog'] = 'master'
    $builder['Integrated Security'] = $true
    $builder['Encrypt'] = $true
    $builder['TrustServerCertificate'] = $true
    $builder['Connect Timeout'] = 15

    $conn = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
    try {
        $conn.Open()

        Write-BackupLog "Starting database backup for [$DatabaseName] to '$bakFile'..."
        $cmdBackup = $conn.CreateCommand()
        $cmdBackup.CommandTimeout = 300
        $cmdBackup.CommandText = "BACKUP DATABASE [$dbBracket] TO DISK = N'$bakLiteral' WITH INIT, CHECKSUM, STATS = 25;"
        [void]$cmdBackup.ExecuteNonQuery()

        Write-BackupLog "Verifying backup integrity via RESTORE VERIFYONLY..."
        $cmdVerify = $conn.CreateCommand()
        $cmdVerify.CommandTimeout = 300
        $cmdVerify.CommandText = "RESTORE VERIFYONLY FROM DISK = N'$bakLiteral' WITH CHECKSUM;"
        [void]$cmdVerify.ExecuteNonQuery()
    }
    finally {
        $conn.Dispose()
    }

    Write-BackupLog "Compressing verified backup to '$zipFile'..."
    Compress-Archive -Path $bakFile -DestinationPath $zipFile -CompressionLevel Optimal -Force
    Remove-Item -Path $bakFile -Force
    $bakFile = $null

    if (-not [string]::IsNullOrWhiteSpace($OffsiteCopyPath)) {
        if (-not (Test-Path $OffsiteCopyPath)) {
            [void](New-Item -Path $OffsiteCopyPath -ItemType Directory -Force)
        }
        Copy-Item -Path $zipFile -Destination (Join-Path $OffsiteCopyPath (Split-Path $zipFile -Leaf)) -Force
        Write-BackupLog "Copied archive to off-site destination '$OffsiteCopyPath'."
    }

    if ($RetentionDays -gt 0) {
        $cutoff = (Get-Date).AddDays(-$RetentionDays)
        $expired = Get-ChildItem -Path $BackupRoot -Filter "${safeName}_*.zip" -File |
            Where-Object { $_.LastWriteTime -lt $cutoff }

        foreach ($item in $expired) {
            Remove-Item -Path $item.FullName -Force
            Write-BackupLog "Pruned expired backup archive: $($item.Name)"
        }
    }

    $sizeMb = [Math]::Round(((Get-Item $zipFile).Length / 1MB), 2)
    Write-BackupLog "Backup succeeded cleanly: $zipFile ($sizeMb MB)."
}
catch {
    Write-BackupLog "Backup FAILED: $($_.Exception.Message)" 'ERROR'
    if ($null -ne $bakFile -and (Test-Path $bakFile)) {
        Remove-Item -Path $bakFile -Force -ErrorAction SilentlyContinue
    }
    throw
}

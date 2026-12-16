<#
.SYNOPSIS
    Provisions local SQL Server Express for FitnessHome in production (same-machine Windows setup).
.DESCRIPTION
    1. Ensures local SQL Server Express service is running (if local instance).
    2. Creates the [fitness-home] database with SIMPLE recovery model.
    3. Applies EF Core 10 migrations (--migrate).
    4. Configures least-privilege database access (Windows Auth by default, or optional SQL Auth with DPAPI LocalMachine secret).
    5. Bootstraps initial Administrator, Head Trainer, and 6 Membership Plans (or demo data if -SeedDemoData is specified).
    6. Writes locked-down production override configuration under %ProgramData%\FitnessHome\appsettings.json.
#>
[CmdletBinding()]
param(
    [string]$SqlServerInstance = '.\SQLEXPRESS',
    [string]$DatabaseName = 'fitness-home',
    [string]$WindowsGroupName = 'FitnessHomeUsers',
    [string]$AppExePath = '',
    [switch]$UseSqlAuth,
    [string]$SqlLoginName = 'fitnesshome_app',
    [switch]$SeedDemoData,
    [switch]$EnableInAppBackups,
    [switch]$SkipPrompts
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Assert-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]$identity
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw "Setup-SqlExpress.ps1 must be run from an elevated (Administrator) PowerShell prompt."
    }
}

function Resolve-AppExecutable {
    param([string]$ProvidedPath)

    if (-not [string]::IsNullOrWhiteSpace($ProvidedPath)) {
        if (-not (Test-Path $ProvidedPath)) {
            throw "Provided AppExePath does not exist: $ProvidedPath"
        }
        return (Resolve-Path $ProvidedPath).Path
    }

    $repoRoot = Split-Path -Parent $PSScriptRoot
    $candidates = @(
        (Join-Path $PSScriptRoot 'FitnessHome.Desktop.exe'),
        (Join-Path $repoRoot 'src\FitnessHome.Desktop\bin\Release\net10.0-windows\FitnessHome.Desktop.exe'),
        (Join-Path $repoRoot 'src\FitnessHome.Desktop\bin\Debug\net10.0-windows\FitnessHome.Desktop.exe')
    )

    foreach ($c in $candidates) {
        if (Test-Path $c) {
            return (Resolve-Path $c).Path
        }
    }

    throw "Could not locate FitnessHome.Desktop.exe. Build or publish the desktop application first, or pass -AppExePath."
}

function Invoke-MasterSql {
    param(
        [string]$Server,
        [string]$Query
    )

    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $builder['Data Source'] = $Server
    $builder['Initial Catalog'] = 'master'
    $builder['Integrated Security'] = $true
    $builder['Encrypt'] = $true
    $builder['TrustServerCertificate'] = $true
    $builder['Connect Timeout'] = 15

    $conn = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
    try {
        $conn.Open()
        $cmd = $conn.CreateCommand()
        $cmd.CommandTimeout = 60
        $cmd.CommandText = $Query
        [void]$cmd.ExecuteNonQuery()
    }
    finally {
        $conn.Dispose()
    }
}

function Escape-SqlBracket {
    param([string]$Identifier)
    return $Identifier.Replace(']', ']]')
}

function Escape-SqlLiteral {
    param([string]$Value)
    return $Value.Replace("'", "''")
}

function Set-RestrictedDirectoryAcl {
    param(
        [string]$Path,
        [string]$ReadPrincipal
    )

    if (-not (Test-Path $Path)) {
        [void](New-Item -Path $Path -ItemType Directory -Force)
    }

    $acl = New-Object System.Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true, $false)

    $inherit = [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [System.Security.AccessControl.InheritanceFlags]::ObjectInherit
    $prop = [System.Security.AccessControl.PropagationFlags]::None

    $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule('BUILTIN\Administrators', 'FullControl', $inherit, $prop, 'Allow')))
    $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule('NT AUTHORITY\SYSTEM', 'FullControl', $inherit, $prop, 'Allow')))
    $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule($ReadPrincipal, 'ReadAndExecute', $inherit, $prop, 'Allow')))

    Set-Acl -Path $Path -AclObject $acl
}

function Ensure-LocalGroup {
    param([string]$GroupName)

    if (-not (Get-LocalGroup -Name $GroupName -ErrorAction SilentlyContinue)) {
        Write-Host "Creating local Windows security group '$GroupName'..."
        New-LocalGroup -Name $GroupName -Description 'Standard users permitted to run FitnessHome Desktop and query [fitness-home]' | Out-Null
    }

    $currentUser = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $members = Get-LocalGroupMember -Group $GroupName -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name
    if ($members -notcontains $currentUser) {
        Add-LocalGroupMember -Group $GroupName -Member $currentUser
        Write-Host "Added '$currentUser' to local group '$GroupName'."
    }
}

function Read-PlainPasswordFromPrompt {
    param([string]$PromptText)
    $sec = Read-Host -Prompt $PromptText -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

Assert-Administrator
$exe = Resolve-AppExecutable -ProvidedPath $AppExePath
Write-Host "Using application binary: $exe"

if ($SqlServerInstance -like '.\*' -or $SqlServerInstance -like 'localhost*' -or $SqlServerInstance -like "$env:COMPUTERNAME*") {
    $svc = Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
    if ($null -ne $svc) {
        if ($svc.StartType -ne 'Automatic') {
            Set-Service -Name 'MSSQL$SQLEXPRESS' -StartupType Automatic
        }
        if ($svc.Status -ne 'Running') {
            Write-Host 'Starting MSSQL$SQLEXPRESS service...'
            Start-Service -Name 'MSSQL$SQLEXPRESS'
        }
    }
}

$dbBracket = Escape-SqlBracket $DatabaseName
$dbLit = Escape-SqlLiteral $DatabaseName

Write-Host "Ensuring database [$DatabaseName] exists with SIMPLE recovery..."
$createDbSql = @"
IF DB_ID(N'$dbLit') IS NULL
BEGIN
    CREATE DATABASE [$dbBracket];
END;
ALTER DATABASE [$dbBracket] SET RECOVERY SIMPLE;
"@
Invoke-MasterSql -Server $SqlServerInstance -Query $createDbSql

$programDataDir = Join-Path $env:ProgramData 'FitnessHome'
Ensure-LocalGroup -GroupName $WindowsGroupName
$readPrincipal = "$env:COMPUTERNAME\$WindowsGroupName"

Set-RestrictedDirectoryAcl -Path $programDataDir -ReadPrincipal $readPrincipal

$configPath = Join-Path $programDataDir 'appsettings.json'
$authModeString = if ($UseSqlAuth) { 'Sql' } else { 'Windows' }
$prodConfig = [ordered]@{
    Database = [ordered]@{
        Server = $SqlServerInstance
        Database = $DatabaseName
        AuthMode = $authModeString
        Encrypt = $true
        TrustServerCertificate = $true
        ConnectTimeoutSeconds = 10
        CommandTimeoutSeconds = 30
        MaxPoolSize = 50
        AutoMigrate = $false
        SeedDemoData = $false
    }
    Payments = [ordered]@{
        EnableSimulatedCards = [bool]$SeedDemoData
        AdmissionFeeLkr = 2700
    }
}
$prodConfig | ConvertTo-Json -Depth 4 | Set-Content -Path $configPath -Encoding UTF8
Write-Host "Wrote production configuration to $configPath (AuthMode=$authModeString)."

if ($UseSqlAuth) {
    $sqlPassword = if (-not [string]::IsNullOrEmpty($env:FITNESSHOME_SQL_PASSWORD)) {
        $env:FITNESSHOME_SQL_PASSWORD
    } elseif ($SkipPrompts) {
        throw "FITNESSHOME_SQL_PASSWORD environment variable is required when using -UseSqlAuth and -SkipPrompts."
    } else {
        Read-PlainPasswordFromPrompt "Enter strong SQL Login password for [$SqlLoginName]"
    }

    $loginBracket = Escape-SqlBracket $SqlLoginName
    $loginLit = Escape-SqlLiteral $SqlLoginName
    $passLit = Escape-SqlLiteral $sqlPassword

    $backupGrant = if ($EnableInAppBackups) {
        "IF IS_ROLEMEMBER(N'db_backupoperator', N'$loginLit') <> 1 EXEC sp_addrolemember N'db_backupoperator', N'$loginLit';"
    } else {
        ""
    }
    $sqlAuthGrant = @"
IF SUSER_ID(N'$loginLit') IS NULL
BEGIN
    CREATE LOGIN [$loginBracket] WITH PASSWORD = N'$passLit', CHECK_POLICY = ON, DEFAULT_DATABASE = [$dbBracket];
END
ELSE
BEGIN
    ALTER LOGIN [$loginBracket] WITH PASSWORD = N'$passLit', CHECK_POLICY = ON;
END;
USE [$dbBracket];
IF DATABASE_PRINCIPAL_ID(N'$loginLit') IS NULL
BEGIN
    CREATE USER [$loginBracket] FOR LOGIN [$loginBracket];
END;
IF IS_ROLEMEMBER(N'db_datareader', N'$loginLit') <> 1 EXEC sp_addrolemember N'db_datareader', N'$loginLit';
IF IS_ROLEMEMBER(N'db_datawriter', N'$loginLit') <> 1 EXEC sp_addrolemember N'db_datawriter', N'$loginLit';
$backupGrant
"@
    Invoke-MasterSql -Server $SqlServerInstance -Query $sqlAuthGrant

    $env:FITNESSHOME_SQL_USER = $SqlLoginName
    $env:FITNESSHOME_SQL_PASSWORD = $sqlPassword
    try {
        & $exe --configure-db
        if ($LASTEXITCODE -ne 0) { throw "Failed storing encrypted SQL credentials (exit code $LASTEXITCODE)." }
    }
    finally {
        Remove-Item Env:\FITNESSHOME_SQL_USER -ErrorAction SilentlyContinue
        Remove-Item Env:\FITNESSHOME_SQL_PASSWORD -ErrorAction SilentlyContinue
    }
}
else {
    $winPrincipal = "$env:COMPUTERNAME\$WindowsGroupName"
    $winBracket = Escape-SqlBracket $winPrincipal
    $winLit = Escape-SqlLiteral $winPrincipal

    $backupGrant = if ($EnableInAppBackups) {
        "IF IS_ROLEMEMBER(N'db_backupoperator', N'$winLit') <> 1 EXEC sp_addrolemember N'db_backupoperator', N'$winLit';"
    } else {
        ""
    }
    $winAuthGrant = @"
IF SUSER_ID(N'$winLit') IS NULL
BEGIN
    CREATE LOGIN [$winBracket] FROM WINDOWS WITH DEFAULT_DATABASE = [$dbBracket];
END;
USE [$dbBracket];
IF DATABASE_PRINCIPAL_ID(N'$winLit') IS NULL
BEGIN
    CREATE USER [$winBracket] FOR LOGIN [$winBracket];
END;
IF IS_ROLEMEMBER(N'db_datareader', N'$winLit') <> 1 EXEC sp_addrolemember N'db_datareader', N'$winLit';
IF IS_ROLEMEMBER(N'db_datawriter', N'$winLit') <> 1 EXEC sp_addrolemember N'db_datawriter', N'$winLit';
$backupGrant
"@
    Invoke-MasterSql -Server $SqlServerInstance -Query $winAuthGrant
    $rolesDesc = if ($EnableInAppBackups) { "db_datareader + db_datawriter + db_backupoperator" } else { "db_datareader + db_datawriter" }
    Write-Host "Granted least-privilege roles ($rolesDesc) on [$DatabaseName] to '$winPrincipal'."
}

if ($EnableInAppBackups) {
    $backupDir = Join-Path $programDataDir 'backups'
    if (-not (Test-Path $backupDir)) {
        [void](New-Item -Path $backupDir -ItemType Directory -Force)
    }
    try {
        $acl = Get-Acl -Path $backupDir
        $inherit = [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [System.Security.AccessControl.InheritanceFlags]::ObjectInherit
        $prop = [System.Security.AccessControl.PropagationFlags]::None
        $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule($readPrincipal, 'Modify', $inherit, $prop, 'Allow')))
        $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule('NT SERVICE\MSSQL$SQLEXPRESS', 'Modify', $inherit, $prop, 'Allow')))
        Set-Acl -Path $backupDir -AclObject $acl
        Write-Host "Configured backup folder ACL at $backupDir for in-app backups."
    }
    catch {
        Write-Warning "Could not update ACL on '$backupDir': $($_.Exception.Message)"
    }
}

Write-Host "Applying EF Core 10 database migrations..."
& $exe --migrate
if ($LASTEXITCODE -ne 0) { throw "Database migration failed with exit code $LASTEXITCODE." }

if ($SeedDemoData) {
    Write-Host "Seeding development/staging demo accounts and membership plans..."
    & $exe --seed-demo
    if ($LASTEXITCODE -ne 0) { throw "Demo seeding failed with exit code $LASTEXITCODE." }
}
else {
    if (-not $SkipPrompts) {
        Write-Host ""
        Write-Host "--- Initial Administrator Setup ---" -ForegroundColor Cyan
        & $exe --bootstrap-admin
        if ($LASTEXITCODE -ne 0) { throw "Admin bootstrap failed with exit code $LASTEXITCODE." }

        Write-Host ""
        Write-Host "--- Initial Head Trainer Setup (required for Membership Plans) ---" -ForegroundColor Cyan
        & $exe --bootstrap-trainer
        if ($LASTEXITCODE -ne 0) { throw "Trainer bootstrap failed with exit code $LASTEXITCODE." }

        Write-Host ""
        Write-Host "--- Seeding Membership Plans ---" -ForegroundColor Cyan
        & $exe --seed-plans
        if ($LASTEXITCODE -ne 0) { throw "Plan seeding failed with exit code $LASTEXITCODE." }
    }
}

Write-Host ""
Write-Host "FitnessHome SQL Server Express provisioning completed cleanly." -ForegroundColor Green

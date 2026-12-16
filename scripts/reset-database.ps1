<#
.SYNOPSIS
    Drops the local development database so you can start clean.
.DESCRIPTION
    Destructive. Refuses to run when DOTNET_ENVIRONMENT is Production, when the server is not
    the local .\SQLEXPRESS instance, or when a production %ProgramData%\FitnessHome\appsettings.json
    exists. You must type the database name to confirm. Uses Windows Authentication only.
.EXAMPLE
    .\scripts\reset-database.ps1
.EXAMPLE
    .\scripts\reset-database.ps1 -Reseed
#>
[CmdletBinding()]
param(
    [string]$Server = '.\SQLEXPRESS',

    [string]$Database = 'fitness-home',

    # Recreates the database and demo data right after the drop.
    [switch]$Reseed
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Assert-SafeToReset {
    if ($env:DOTNET_ENVIRONMENT -eq 'Production') {
        throw 'DOTNET_ENVIRONMENT is Production. Refusing to drop a database.'
    }

    if ($Server -notin @('.\SQLEXPRESS', '(local)\SQLEXPRESS', 'localhost\SQLEXPRESS')) {
        throw "Server '$Server' is not the local SQL Express instance. Refusing to drop a database."
    }

    $productionSettings = Join-Path $env:ProgramData 'FitnessHome\appsettings.json'
    if (Test-Path $productionSettings) {
        throw "Found $productionSettings, so this looks like a production workstation. Refusing to drop a database."
    }
}

function Remove-LocalDatabase {
    $safeName = $Database.Replace(']', ']]')
    $query = "IF DB_ID(N'$($Database.Replace("'", "''"))') IS NOT NULL BEGIN " +
        "ALTER DATABASE [$safeName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
        "DROP DATABASE [$safeName]; END"

    $connection = New-Object System.Data.SqlClient.SqlConnection(
        "Server=$Server;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True")
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $query
        [void]$command.ExecuteNonQuery()
    }
    finally {
        $connection.Dispose()
    }
}

Invoke-Main {
    Assert-Prerequisites -SkipDatabase
    Assert-SafeToReset

    $service = Get-Service -Name $script:SqlServiceName -ErrorAction SilentlyContinue
    if (-not $service -or $service.Status -ne 'Running') {
        throw "SQL Server Express service is not running. Start-Service '$($script:SqlServiceName)' first."
    }

    Write-Host "This permanently deletes database [$Database] on $Server, including every member," -ForegroundColor Yellow
    Write-Host 'payment, and attendance row in it.' -ForegroundColor Yellow
    $typed = Read-Host "Type the database name ($Database) to confirm"
    if ($typed -cne $Database) {
        throw 'Confirmation did not match. Nothing was deleted.'
    }

    Write-Step "Dropping [$Database]"
    Remove-LocalDatabase
    Write-Host 'Database dropped.' -ForegroundColor Green

    if ($Reseed) {
        & (Join-Path $PSScriptRoot 'setup.ps1')
        if ($LASTEXITCODE -ne 0) {
            throw 'Reseed failed.'
        }
    }
    else {
        Write-Host 'Run .\scripts\setup.cmd or .\scripts\run.cmd to recreate it.' -ForegroundColor DarkGray
    }
}

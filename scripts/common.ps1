# Shared helpers for the FitnessHome developer scripts. Dot-source this file, do not run it.
# Keep this file ASCII only and PowerShell 5.1 compatible. Windows PowerShell reads BOM-less
# UTF-8 as ANSI, so non-ASCII characters would turn into garbage.

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

$script:RepoRoot = Split-Path -Parent $PSScriptRoot
$script:Solution = Join-Path $script:RepoRoot 'FitnessHome.slnx'
$script:DesktopProject = Join-Path $script:RepoRoot 'src\FitnessHome.Desktop'
$script:DocsFolder = Join-Path $script:RepoRoot 'docs'
$script:SqlServiceName = 'MSSQL$SQLEXPRESS'

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Green
}

function Write-Problem {
    param([string]$Problem, [string]$Fix)
    Write-Host "  [missing] $Problem" -ForegroundColor Red
    Write-Host "            Fix: $Fix" -ForegroundColor Yellow
}

# Runs a body and turns any failure into one readable red line plus exit code 1,
# so a double-click launcher can show the message instead of a PowerShell stack trace.
function Invoke-Main {
    param([scriptblock]$Body)

    try {
        & $Body
    }
    catch {
        Write-Host ''
        Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }
}

function Invoke-Native {
    param([string]$FilePath, [string[]]$Arguments)

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$FilePath $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

# Simple function on purpose: $args passes flags like -c and -v to dotnet untouched,
# while an advanced function would let PowerShell treat them as its own parameters.
function Invoke-Dotnet {
    Invoke-Native -FilePath 'dotnet' -Arguments $args
}

# Resolves the active Database configuration using the same precedence as Program.cs:
# appsettings.json -> appsettings.{env}.json -> appsettings.{env}.local.json
# -> %ProgramData%\FitnessHome\appsettings.json (skipped for Demo/Sqlite) -> FITNESSHOME_Database__* env vars.
function Get-EffectiveDatabaseConfig {
    $config = @{
        Provider = 'SqlServer'
        Server = '.\SQLEXPRESS'
        Database = 'fitness-home'
        AuthMode = 'Windows'
    }

    $envName = if ([string]::IsNullOrWhiteSpace($env:DOTNET_ENVIRONMENT)) { 'Development' } else { $env:DOTNET_ENVIRONMENT }
    $localPaths = @(
        (Join-Path $script:DesktopProject 'appsettings.json'),
        (Join-Path $script:DesktopProject "appsettings.$envName.json"),
        (Join-Path $script:DesktopProject "appsettings.$envName.local.json")
    )

    foreach ($path in $localPaths) {
        if (-not (Test-Path $path)) {
            continue
        }

        $json = Get-Content -Path $path -Raw | ConvertFrom-Json
        if ($null -ne $json -and $null -ne $json.PSObject.Properties['Database']) {
            $db = $json.Database
            if ($null -ne $db.PSObject.Properties['Provider'] -and -not [string]::IsNullOrWhiteSpace($db.Provider)) {
                $config.Provider = [string]$db.Provider
            }
            if ($null -ne $db.PSObject.Properties['Server'] -and -not [string]::IsNullOrWhiteSpace($db.Server)) {
                $config.Server = [string]$db.Server
            }
            if ($null -ne $db.PSObject.Properties['Database'] -and -not [string]::IsNullOrWhiteSpace($db.Database)) {
                $config.Database = [string]$db.Database
            }
            if ($null -ne $db.PSObject.Properties['AuthMode'] -and -not [string]::IsNullOrWhiteSpace($db.AuthMode)) {
                $config.AuthMode = [string]$db.AuthMode
            }
        }
    }

    $isDemoOrSqlite = ($envName -ieq 'Demo') -or ($config.Provider -ieq 'Sqlite')
    $programDataPath = Join-Path $env:ProgramData 'FitnessHome\appsettings.json'
    if (-not $isDemoOrSqlite -and (Test-Path $programDataPath)) {
        $json = Get-Content -Path $programDataPath -Raw | ConvertFrom-Json
        if ($null -ne $json -and $null -ne $json.PSObject.Properties['Database']) {
            $db = $json.Database
            if ($null -ne $db.PSObject.Properties['Provider'] -and -not [string]::IsNullOrWhiteSpace($db.Provider)) {
                $config.Provider = [string]$db.Provider
            }
            if ($null -ne $db.PSObject.Properties['Server'] -and -not [string]::IsNullOrWhiteSpace($db.Server)) {
                $config.Server = [string]$db.Server
            }
            if ($null -ne $db.PSObject.Properties['Database'] -and -not [string]::IsNullOrWhiteSpace($db.Database)) {
                $config.Database = [string]$db.Database
            }
            if ($null -ne $db.PSObject.Properties['AuthMode'] -and -not [string]::IsNullOrWhiteSpace($db.AuthMode)) {
                $config.AuthMode = [string]$db.AuthMode
            }
        }
    }

    if (-not [string]::IsNullOrWhiteSpace($env:FITNESSHOME_Database__Provider)) {
        $config.Provider = $env:FITNESSHOME_Database__Provider
    }
    if (-not [string]::IsNullOrWhiteSpace($env:FITNESSHOME_Database__Server)) {
        $config.Server = $env:FITNESSHOME_Database__Server
    }
    if (-not [string]::IsNullOrWhiteSpace($env:FITNESSHOME_Database__Database)) {
        $config.Database = $env:FITNESSHOME_Database__Database
    }
    if (-not [string]::IsNullOrWhiteSpace($env:FITNESSHOME_Database__AuthMode)) {
        $config.AuthMode = $env:FITNESSHOME_Database__AuthMode
    }

    return $config
}

function Test-SqlTcpEndpoint {
    param([string]$Server)

    $endpointHost = $Server
    $port = 1433
    if ($Server -match '^([^,]+),(\d+)$') {
        $endpointHost = $Matches[1].Trim()
        $port = [int]$Matches[2]
    }
    elseif ($Server -match '^tcp:([^,]+),(\d+)$') {
        $endpointHost = $Matches[1].Trim()
        $port = [int]$Matches[2]
    }

    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $async = $client.BeginConnect($endpointHost, $port, $null, $null)
        if (-not $async.AsyncWaitHandle.WaitOne(2000, $false)) {
            return $false
        }
        $client.EndConnect($async)
        return $true
    }
    catch {
        return $false
    }
    finally {
        $client.Dispose()
    }
}

# Checks the SDK, the OS, and (unless skipped) the configured SQL Server endpoint.
# Reports every problem with its fix, then stops once, so you can fix them in one pass.
function Assert-Prerequisites {
    param([switch]$SkipDatabase)

    $problems = 0

    if ($env:OS -ne 'Windows_NT') {
        Write-Problem 'Windows 10 or 11 is required (WinForms and DPAPI).' 'Run this on a Windows machine.'
        $problems++
    }

    $sdkVersion = $null
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($dotnet) {
        Push-Location $script:RepoRoot
        try {
            $sdkVersion = (& dotnet --version 2>$null | Select-Object -First 1)
        }
        finally {
            Pop-Location
        }
    }

    if (-not $sdkVersion -or $sdkVersion -notmatch '^10\.') {
        $found = if ($sdkVersion) { $sdkVersion } else { 'none' }
        Write-Problem ".NET 10 SDK (found: $found, global.json pins 10.0.405)." 'winget install Microsoft.DotNet.SDK.10'
        $problems++
    }

    if (-not $SkipDatabase) {
        $dbConfig = Get-EffectiveDatabaseConfig
        if ($dbConfig.Provider -ieq 'Sqlite') {
            Write-Host 'Prerequisites OK (SQLite mode).' -ForegroundColor DarkGray
            return
        }

        $isLocalSqlExpress = $dbConfig.AuthMode -ieq 'Windows' -and (
            $dbConfig.Server -in @('.\SQLEXPRESS', '(local)\SQLEXPRESS', 'localhost\SQLEXPRESS')
        )

        if ($isLocalSqlExpress) {
            $service = Get-Service -Name $script:SqlServiceName -ErrorAction SilentlyContinue
            if (-not $service) {
                Write-Problem 'SQL Server Express (.\SQLEXPRESS) is not installed.' `
                    'Install it from https://www.microsoft.com/en-us/sql-server/sql-server-downloads or use Docker SQL Server (see docs/src/content/docs/guides/docker-sql-server.md).'
                $problems++
            }
            elseif ($service.Status -ne 'Running') {
                Write-Problem "SQL Server Express service is $($service.Status)." `
                    "Start-Service '$($script:SqlServiceName)' (needs an elevated PowerShell)."
                $problems++
            }
        }
        else {
            if (-not (Test-SqlTcpEndpoint -Server $dbConfig.Server)) {
                Write-Problem "SQL Server at '$($dbConfig.Server)' (AuthMode=$($dbConfig.AuthMode)) is not reachable." `
                    'Start Docker Desktop and run: docker compose up -d --wait'
                $problems++
            }
        }
    }

    if ($problems -gt 0) {
        throw "$problems prerequisite problem(s) found. Fix them and run the script again."
    }

    Write-Host 'Prerequisites OK.' -ForegroundColor DarkGray
}

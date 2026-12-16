<#
.SYNOPSIS
    Builds FitnessHome and starts the desktop app.
.DESCRIPTION
    Defaults to DOTNET_ENVIRONMENT=Development (SQL Server Express or Docker SQL Server).
    Pass -Demo to launch with DOTNET_ENVIRONMENT=Demo (portable SQLite database).
.EXAMPLE
    .\scripts\run.ps1
.EXAMPLE
    .\scripts\run.ps1 -Demo
.EXAMPLE
    .\scripts\run.ps1 -Configuration Release
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [switch]$Demo
)

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    if ($Demo) {
        $env:DOTNET_ENVIRONMENT = 'Demo'
    }
    elseif ([string]::IsNullOrWhiteSpace($env:DOTNET_ENVIRONMENT)) {
        $env:DOTNET_ENVIRONMENT = 'Development'
    }

    Assert-Prerequisites

    Write-Step "Building ($Configuration)"
    Invoke-Dotnet build $script:Solution -c $Configuration --nologo --verbosity quiet

    if ($Demo) {
        Write-Step 'Starting FitnessHome in SQLite Demo mode'
    }
    else {
        Write-Step 'Starting FitnessHome (the first launch creates and seeds the database)'
    }

    Invoke-Dotnet run --project $script:DesktopProject -c $Configuration --no-build
}

<#
.SYNOPSIS
    Prepares the local development database without opening the UI.
.DESCRIPTION
    Creates [fitness-home] if needed, applies EF Core migrations, seeds the six membership
    plans, and seeds the demo accounts. Safe to run more than once. No passwords are accepted
    or passed on the command line.
.EXAMPLE
    .\scripts\setup.ps1
#>
[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites

    Write-Step 'Building (Debug)'
    Invoke-Dotnet build $script:Solution -c Debug --nologo --verbosity quiet

    $env:DOTNET_ENVIRONMENT = 'Development'
    foreach ($flag in @('--migrate', '--seed-plans', '--seed-demo')) {
        Write-Step "FitnessHome.Desktop $flag"
        Invoke-Dotnet run --project $script:DesktopProject -c Debug --no-build -- $flag
    }

    Write-Host ''
    Write-Host 'Database ready. Run .\scripts\run.cmd and sign in with a demo account from the README.' -ForegroundColor Green
}

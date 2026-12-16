<#
.SYNOPSIS
    Restores packages and builds the FitnessHome solution.
.EXAMPLE
    .\scripts\build.ps1
.EXAMPLE
    .\scripts\build.ps1 -Configuration Release
.EXAMPLE
    .\scripts\build.ps1 -Both
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [switch]$Both
)

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    Write-Step 'Restoring packages'
    Invoke-Dotnet restore $script:Solution --nologo --verbosity quiet

    $configurations = if ($Both) { @('Debug', 'Release') } else { @($Configuration) }
    foreach ($name in $configurations) {
        Write-Step "Building ($name)"
        Invoke-Dotnet build $script:Solution -c $name --no-restore --nologo
    }

    Write-Host 'Build finished.' -ForegroundColor Green
}

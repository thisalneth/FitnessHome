<#
.SYNOPSIS
    Runs the FitnessHome xUnit suite (unit tests plus SQLite in-memory integration tests).
.EXAMPLE
    .\scripts\test.ps1
.EXAMPLE
    .\scripts\test.ps1 -Filter "FullyQualifiedName~FitnessMetricsCalculator"
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    # Passed to dotnet test --filter. Leave empty to run every test.
    [string]$Filter = ''
)

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    $arguments = @('test', $script:Solution, '-c', $Configuration, '--nologo')
    if ($Filter) {
        $arguments += @('--filter', $Filter)
    }

    Write-Step "Running tests ($Configuration)"
    Invoke-Dotnet @arguments

    Write-Host 'All tests passed.' -ForegroundColor Green
}

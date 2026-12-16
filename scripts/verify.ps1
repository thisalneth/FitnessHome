<#
.SYNOPSIS
    Runs the full verification gate: restore, package audit, Debug build with zero warnings,
    Release build, and the xUnit suite. Stops at the first failure.
.EXAMPLE
    .\scripts\verify.ps1
#>
[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    Write-Step 'Restoring packages'
    Invoke-Dotnet restore $script:Solution --nologo --verbosity quiet

    & (Join-Path $PSScriptRoot 'audit-packages.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw 'Package audit failed.'
    }

    # Debug must finish with zero warnings, so warnings fail the build here.
    Write-Step 'Building (Debug, warnings as errors)'
    Invoke-Dotnet build $script:Solution -c Debug --no-restore --nologo -warnaserror

    Write-Step 'Building (Release)'
    Invoke-Dotnet build $script:Solution -c Release --no-restore --nologo

    Write-Step 'Running tests'
    Invoke-Dotnet test $script:Solution -c Debug --no-build --nologo

    Write-Host ''
    Write-Host 'Verify passed: Debug build, Release build, and all tests are green.' -ForegroundColor Green
}

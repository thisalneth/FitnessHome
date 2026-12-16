<#
.SYNOPSIS
    Fails when any direct or transitive NuGet package has a known vulnerability.
.EXAMPLE
    .\scripts\audit-packages.ps1
#>
[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    Write-Step 'Checking packages for known vulnerabilities'
    $output = & dotnet list $script:Solution package --vulnerable --include-transitive 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) {
        Write-Host $output
        throw 'dotnet list package failed. Run .\scripts\build.ps1 first to restore packages.'
    }

    if ($output -match 'has the following vulnerable packages') {
        Write-Host $output
        throw 'Vulnerable packages found. Upgrade them in Directory.Packages.props.'
    }

    Write-Host 'No vulnerable packages found.' -ForegroundColor Green
}

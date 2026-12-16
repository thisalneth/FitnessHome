<#
.SYNOPSIS
    Previews or builds the Astro + Starlight documentation site under docs/.
.EXAMPLE
    .\scripts\docs.ps1
.EXAMPLE
    .\scripts\docs.ps1 -Build
#>
[CmdletBinding()]
param(
    # Runs a production build instead of the live preview.
    [switch]$Build
)

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    if (-not (Get-Command npm -ErrorAction SilentlyContinue)) {
        Write-Problem 'Node.js 22 or later (npm) is required for the docs site.' 'winget install OpenJS.NodeJS'
        throw 'npm was not found.'
    }

    if (-not (Test-Path (Join-Path $script:DocsFolder 'node_modules'))) {
        Write-Step 'Installing documentation dependencies'
        Invoke-Native -FilePath 'npm' -Arguments @('--prefix', $script:DocsFolder, 'ci')
    }

    if ($Build) {
        Write-Step 'Building the documentation site'
        Invoke-Native -FilePath 'npm' -Arguments @('--prefix', $script:DocsFolder, 'run', 'build')
        return
    }

    Write-Step 'Starting the preview at http://localhost:4321/ (Ctrl+C to stop)'
    Invoke-Native -FilePath 'npm' -Arguments @('--prefix', $script:DocsFolder, 'run', 'dev')
}

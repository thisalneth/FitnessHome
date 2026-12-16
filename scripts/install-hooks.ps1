<#
.SYNOPSIS
    Installs an optional validation-only git pre-push hook that verifies the
    Astro + Starlight docs build locally whenever files under docs/ changed.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = (git rev-parse --show-toplevel).Trim()
$hookPath = Join-Path $repoRoot '.git\hooks\pre-push'

$hookScript = @'
#!/bin/sh
changed=$(git diff --name-only @{u}..HEAD 2>/dev/null || git diff --name-only HEAD~1..HEAD 2>/dev/null)
if echo "$changed" | grep -q '^docs/'; then
  echo "[pre-push] docs/ changed, verifying Astro + Starlight build..."
  npm --prefix docs run build || exit 1
fi
'@

[System.IO.File]::WriteAllText($hookPath, $hookScript.Replace("`r`n", "`n"), [System.Text.UTF8Encoding]::new($false))
Write-Host "Installed validation-only pre-push hook at $hookPath"

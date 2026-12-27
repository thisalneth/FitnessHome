<#
.SYNOPSIS
    Publishes the self-contained win-x64 SQLite Demo package and zips it for distribution.
.DESCRIPTION
    Uses Properties\PublishProfiles\Demo-win-x64.pubxml, which writes appsettings.Demo.json
    as appsettings.json in the publish output only without modifying the repository default.
.EXAMPLE
    .\scripts\publish-demo.ps1
#>
[CmdletBinding()]
param(
    [string]$OutputRoot = ''
)

. (Join-Path $PSScriptRoot 'common.ps1')

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    $root = if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
        Join-Path $script:RepoRoot 'artifacts'
    }
    else {
        $OutputRoot
    }

    $publishDir = Join-Path $root 'demo-win-x64'
    $zipPath = Join-Path $root 'FitnessHome-Demo-Portable-win-x64.zip'
    $csproj = Join-Path $script:DesktopProject 'FitnessHome.Desktop.csproj'

    if (Test-Path $publishDir) {
        Remove-Item -Path $publishDir -Recurse -Force
    }
    if (Test-Path $zipPath) {
        Remove-Item -Path $zipPath -Force
    }

    New-Item -ItemType Directory -Path $root -Force | Out-Null

    Write-Step 'Publishing self-contained win-x64 Demo package'
    Invoke-Dotnet publish $csproj -p:PublishProfile=Demo-win-x64 -o $publishDir --nologo

    Write-Step 'Validating publish output'
    $exePath = Join-Path $publishDir 'FitnessHome.Desktop.exe'
    if (-not (Test-Path $exePath)) {
        throw "Expected executable not found at $exePath"
    }

    $appSettingsPath = Join-Path $publishDir 'appsettings.json'
    if (-not (Test-Path $appSettingsPath)) {
        throw "Expected appsettings.json not found at $appSettingsPath"
    }

    $settings = Get-Content -Path $appSettingsPath -Raw | ConvertFrom-Json
    if ($settings.Database.Provider -ne 'Sqlite') {
        throw "Expected Database.Provider to be 'Sqlite' in $appSettingsPath, found '$($settings.Database.Provider)'."
    }
    if (-not $settings.Database.AutoMigrate) {
        throw "Expected Database.AutoMigrate to be true in $appSettingsPath."
    }

    foreach ($forbidden in @('appsettings.Demo.json', 'appsettings.Development.json', 'appsettings.Development.local.json')) {
        $forbiddenPath = Join-Path $publishDir $forbidden
        if (Test-Path $forbiddenPath) {
            throw "Unexpected file leaked into Demo publish output: $forbiddenPath"
        }
    }

    foreach ($locale in @('cs', 'de', 'es', 'fr', 'it', 'ja', 'ko', 'pl', 'pt-BR', 'ru', 'tr', 'zh-Hans', 'zh-Hant')) {
        $localePath = Join-Path $publishDir $locale
        if (Test-Path $localePath) {
            throw "Unexpected satellite locale folder in Demo publish output: $localePath"
        }
    }

    $pdbFiles = Get-ChildItem -Path $publishDir -Filter '*.pdb' -Recurse
    if ($pdbFiles) {
        throw "Unexpected .pdb file(s) found in Demo publish output: $($pdbFiles.Name -join ', ')"
    }

    Write-Step "Creating archive $zipPath"
    Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath $zipPath -CompressionLevel Optimal -Force

    Write-Host ''
    Write-Host "Demo package ready: $zipPath" -ForegroundColor Green
}

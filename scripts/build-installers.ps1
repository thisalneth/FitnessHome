<#
.SYNOPSIS
    Publishes Demo & Production builds, compiles branded Inno Setup 6.7+ installers,
    packages the Portable Demo ZIP, and generates SHA256SUMS.txt.
.EXAMPLE
    .\scripts\build-installers.ps1
.EXAMPLE
    .\scripts\build-installers.ps1 -Version 1.0.0.0
#>
[CmdletBinding()]
param(
    [string]$Version = '1.0.0.0',
    [string]$OutputRoot = ''
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Resolve-InnoCompiler {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            return $candidate
        }
    }

    throw 'Inno Setup 6 compiler (ISCC.exe) was not found. Install it with: winget install --id JRSoftware.InnoSetup'
}

Invoke-Main {
    Assert-Prerequisites -SkipDatabase

    if ($Version -notmatch '^([0-9]+)\.([0-9]+)\.([0-9]+)(?:\.([0-9]+))?$') {
        throw "Invalid version '$Version'. Expected numeric format such as 1.0.0 or 1.0.0.0."
    }

    $appVersion = "$($Matches[1]).$($Matches[2]).$($Matches[3])"
    $rev = if ($Matches[4]) { $Matches[4] } else { '0' }
    $appVersionFull = "$appVersion.$rev"

    $iscc = Resolve-InnoCompiler
    Write-Host "Using Inno Setup compiler: $iscc" -ForegroundColor DarkGray

    $root = if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
        Join-Path $script:RepoRoot 'artifacts'
    }
    else {
        $OutputRoot
    }

    $demoDir = Join-Path $root 'demo-win-x64'
    $prodDir = Join-Path $root 'prod-win-x64'
    $releaseDir = Join-Path $root 'release'
    $csproj = Join-Path $script:DesktopProject 'FitnessHome.Desktop.csproj'
    $issScript = Join-Path $script:RepoRoot 'packaging\inno\FitnessHome.iss'
    $deployDir = Join-Path $script:RepoRoot 'deploy'

    foreach ($dir in @($demoDir, $prodDir, $releaseDir)) {
        if (Test-Path $dir) {
            Remove-Item -Path $dir -Recurse -Force
        }
    }
    New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null

    $forbiddenConfigs = @('appsettings.Demo.json', 'appsettings.Development.json', 'appsettings.Development.local.json')
    $forbiddenLocales = @('cs', 'de', 'es', 'fr', 'it', 'ja', 'ko', 'pl', 'pt-BR', 'ru', 'tr', 'zh-Hans', 'zh-Hant')

    # 1. Self-contained Portable Demo (SQLite)
    Write-Step 'Publishing self-contained win-x64 Demo package'
    Invoke-Dotnet publish $csproj -p:PublishProfile=Demo-win-x64 -p:AssemblyVersion=$appVersionFull -p:FileVersion=$appVersionFull -o $demoDir --nologo

    $demoSettings = Get-Content -Path (Join-Path $demoDir 'appsettings.json') -Raw | ConvertFrom-Json
    if ($demoSettings.Database.Provider -ne 'Sqlite') {
        throw "Demo package Database.Provider must be 'Sqlite', got '$($demoSettings.Database.Provider)'."
    }
    foreach ($forbidden in $forbiddenConfigs) {
        if (Test-Path (Join-Path $demoDir $forbidden)) {
            throw "Forbidden file leaked into Demo package: $forbidden"
        }
    }
    foreach ($locale in $forbiddenLocales) {
        if (Test-Path (Join-Path $demoDir $locale)) {
            throw "Unexpected satellite locale folder in Demo package: $locale"
        }
    }
    if (Get-ChildItem -Path $demoDir -Filter '*.pdb' -Recurse) {
        throw 'Unexpected .pdb file found in Demo package.'
    }

    # 2. Framework-dependent Production package (SQL Server Express + deploy/)
    Write-Step 'Publishing framework-dependent win-x64 Production package'
    Invoke-Dotnet publish $csproj -p:PublishProfile=Production-win-x64 -p:AssemblyVersion=$appVersionFull -p:FileVersion=$appVersionFull -o $prodDir --nologo

    $prodSettings = Get-Content -Path (Join-Path $prodDir 'appsettings.json') -Raw | ConvertFrom-Json
    $prodProvider = if ($null -ne $prodSettings.Database.PSObject.Properties['Provider']) { [string]$prodSettings.Database.Provider } else { 'SqlServer' }
    if ($prodProvider -ieq 'Sqlite') {
        throw 'Production package must not default to Sqlite.'
    }
    if ($prodSettings.Database.AuthMode -ne 'Windows') {
        throw "Production package Database.AuthMode must be 'Windows', got '$($prodSettings.Database.AuthMode)'."
    }
    foreach ($forbidden in $forbiddenConfigs) {
        if (Test-Path (Join-Path $prodDir $forbidden)) {
            throw "Forbidden file leaked into Production package: $forbidden"
        }
    }
    foreach ($locale in $forbiddenLocales) {
        if (Test-Path (Join-Path $prodDir $locale)) {
            throw "Unexpected satellite locale folder in Production package: $locale"
        }
    }
    if (Get-ChildItem -Path $prodDir -Filter '*.pdb' -Recurse) {
        throw 'Unexpected .pdb file found in Production package.'
    }

    Copy-Item -Path $deployDir -Destination (Join-Path $prodDir 'deploy') -Recurse -Force

    # 3. Compile branded Inno Setup installers
    Write-Step "Compiling Demo Inno Setup installer (v$appVersion)"
    Invoke-Native -FilePath $iscc -Arguments @(
        '/Q',
        "/DEdition=Demo",
        "/DAppVersion=$appVersion",
        "/DAppVersionFull=$appVersionFull",
        "/DPublishDir=$demoDir",
        "/DOutputDir=$releaseDir",
        $issScript
    )

    Write-Step "Compiling Production Inno Setup installer (v$appVersion)"
    Invoke-Native -FilePath $iscc -Arguments @(
        '/Q',
        "/DEdition=Production",
        "/DAppVersion=$appVersion",
        "/DAppVersionFull=$appVersionFull",
        "/DPublishDir=$prodDir",
        "/DOutputDir=$releaseDir",
        $issScript
    )

    # 4. Portable Demo multi-file ZIP (cleaned of non-English satellite folders)
    Write-Step 'Creating Portable Demo ZIP'
    $demoZip = Join-Path $releaseDir 'FitnessHome-Demo-Portable-win-x64.zip'
    Compress-Archive -Path (Join-Path $demoDir '*') -DestinationPath $demoZip -CompressionLevel Optimal -Force

    # 5. SHA-256 checksums
    Write-Step 'Generating SHA256SUMS.txt'
    $demoSetup = Join-Path $releaseDir 'FitnessHome-Demo-Setup-win-x64.exe'
    $prodSetup = Join-Path $releaseDir 'FitnessHome-Production-Setup-win-x64.exe'
    $assets = @($demoSetup, $prodSetup, $demoZip)
    foreach ($asset in $assets) {
        if (-not (Test-Path $asset)) {
            throw "Expected release asset missing: $asset"
        }
    }

    $checksumLines = foreach ($file in $assets) {
        $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
        $name = Split-Path -Leaf $file
        "$hash  $name"
    }
    $checksumPath = Join-Path $releaseDir 'SHA256SUMS.txt'
    [System.IO.File]::WriteAllText($checksumPath, ($checksumLines -join "`n") + "`n", [System.Text.UTF8Encoding]::new($false))

    Write-Host ''
    Write-Host "Release artifacts ready in ${releaseDir}:" -ForegroundColor Green
    Get-Item @($demoSetup, $prodSetup, $demoZip, $checksumPath) |
        Select-Object Name, @{ Name = 'SizeMB'; Expression = { [math]::Round($_.Length / 1MB, 2) } } |
        Format-Table -AutoSize
}

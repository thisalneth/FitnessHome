; FitnessHome Unified Inno Setup 6.7+ Installer Script
; Compiles both:
;   - FitnessHome-Demo-Setup-win-x64.exe       (per-user, SQLite Demo, zero UAC)
;   - FitnessHome-Production-Setup-win-x64.exe (per-machine, SQL Server Express + deploy/)
;
; Hardened for minimal Windows Defender false positives & compiler warnings:
;   - SolidCompression=no + Compression=zip/9 (transparent non-solid DEFLATE stream)
;   - Complete PE VersionInfo* matching FitnessHome.Desktop.exe
;   - Minimal [Code] with zero shell/script execution (clean uninstall-before-install only)
;   - Modern 64-bit directives (ArchitecturesAllowed/InstallIn64BitMode=x64compatible)

#ifndef Edition
  #define Edition "Demo"
#endif
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef AppVersionFull
  #define AppVersionFull "1.0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\..\artifacts\demo-win-x64"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\artifacts\release"
#endif

#if Edition == "Demo"
  #define MyAppName "FitnessHome Demo"
  #define MyAppId "{{A8F2D6B4-7C1E-4A93-9D5E-3E4F81B2C701}"
  #define MyAppIdRaw "{A8F2D6B4-7C1E-4A93-9D5E-3E4F81B2C701}"
  #define MyOutputBaseFilename "FitnessHome-Demo-Setup-win-x64"
  #define MyDefaultDirName "{autopf}\FitnessHome Demo"
  #define MyPrivilegesRequired "lowest"
  #define MyAppDescription "FitnessHome Portable SQLite Demo (Windows Desktop)"
#elif Edition == "Production"
  #define MyAppName "FitnessHome"
  #define MyAppId "{{F3B7C2E9-4A6D-4E81-B2C5-9D1A63E8F402}"
  #define MyAppIdRaw "{F3B7C2E9-4A6D-4E81-B2C5-9D1A63E8F402}"
  #define MyOutputBaseFilename "FitnessHome-Production-Setup-win-x64"
  #define MyDefaultDirName "{autopf}\FitnessHome"
  #define MyPrivilegesRequired "admin"
  #define MyAppDescription "FitnessHome Gym Management Workstation (SQL Server Express)"
#else
  #error Invalid Edition. Expected Demo or Production.
#endif

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppVerName={#MyAppName} {#AppVersion}
AppPublisher=Nethmina Gunasekara
AppPublisherURL=https://github.com/thisalneth/FitnessHome
AppSupportURL=https://fitnesshome.nethmina.me/
AppUpdatesURL=https://github.com/thisalneth/FitnessHome/releases/latest
AppComments={#MyAppDescription}
DefaultDirName={#MyDefaultDirName}
DefaultGroupName=FitnessHome
DisableWelcomePage=no
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
PrivilegesRequired={#MyPrivilegesRequired}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#OutputDir}
OutputBaseFilename={#MyOutputBaseFilename}
SetupIconFile=..\..\src\FitnessHome.Desktop\Resources\images\icon.ico
UninstallDisplayIcon={app}\FitnessHome.Desktop.exe
UninstallDisplayName={#MyAppName}
WizardStyle=modern dark includetitlebar
WizardImageFile=assets\wizard-image.png
WizardImageStretch=yes
WizardSmallImageFile=assets\wizard-small-100.png,assets\wizard-small-150.png,assets\wizard-small-200.png
Compression=zip/9
SolidCompression=no
SignedUninstaller=no
CloseApplications=yes
CloseApplicationsFilter=*.exe
RestartApplications=no
VersionInfoVersion={#AppVersionFull}
VersionInfoProductVersion={#AppVersionFull}
VersionInfoCompany=Nethmina Gunasekara
VersionInfoDescription={#MyAppName} Installer
VersionInfoProductName={#MyAppName}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoTextVersion={#AppVersion}
VersionInfoCopyright=Copyright (c) 2026 Nethmina Gunasekara & Shanuka Ravishan

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
#if Edition == "Production"
; Preserve admin-edited appsettings.json across uninstall-before-install upgrades
Source: "{#PublishDir}\appsettings.json"; DestDir: "{app}"; Flags: ignoreversion onlyifdoesntexist uninsneveruninstall
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "appsettings.json"; Flags: ignoreversion recursesubdirs createallsubdirs
#else
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#endif

[Icons]
Name: "{autoprograms}\FitnessHome\{#MyAppName}"; Filename: "{app}\FitnessHome.Desktop.exe"; WorkingDir: "{app}"; Comment: "{#MyAppDescription}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\FitnessHome.Desktop.exe"; WorkingDir: "{app}"; Comment: "{#MyAppDescription}"; Tasks: desktopicon

[Run]
Filename: "{app}\FitnessHome.Desktop.exe"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
function FindPreviousUninstallInfo(var RegRoot: Integer; var UninstallKey: String; var UninstallExe: String): Boolean;
var
  KeyPath: String;
  RawCmd: String;
begin
  Result := False;
  KeyPath := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#MyAppIdRaw}_is1';
  UninstallKey := KeyPath;
  UninstallExe := '';

#if Edition == "Demo"
  if RegQueryStringValue(HKCU64, KeyPath, 'UninstallString', RawCmd) then
  begin
    RegRoot := HKCU64;
    Result := True;
  end
  else if RegQueryStringValue(HKCU32, KeyPath, 'UninstallString', RawCmd) then
  begin
    RegRoot := HKCU32;
    Result := True;
  end;
#else
  if RegQueryStringValue(HKLM64, KeyPath, 'UninstallString', RawCmd) then
  begin
    RegRoot := HKLM64;
    Result := True;
  end
  else if RegQueryStringValue(HKLM32, KeyPath, 'UninstallString', RawCmd) then
  begin
    RegRoot := HKLM32;
    Result := True;
  end;
#endif

  if Result then
  begin
    UninstallExe := RemoveQuotes(Trim(RawCmd));
    if (UninstallExe = '') or (not FileExists(UninstallExe)) then
      Result := False;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  RegRoot: Integer;
  UninstallKey: String;
  UninstallExe: String;
  ResultCode: Integer;
  WaitMs: Integer;
begin
  Result := '';

  if FindPreviousUninstallInfo(RegRoot, UninstallKey, UninstallExe) then
  begin
    Log('Previous installation detected. Uninstalling before installing the new version: ' + UninstallExe);
    if not Exec(UninstallExe, '/VERYSILENT /NORESTART /SUPPRESSMSGBOXES', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    begin
      Result := 'Failed to launch the existing uninstaller (' + SysErrorMessage(ResultCode) + '). Please uninstall {#MyAppName} from Windows Settings first.';
      Exit;
    end;

    if ResultCode <> 0 then
    begin
      Result := 'The existing {#MyAppName} uninstaller exited with code ' + IntToStr(ResultCode) + '. Please uninstall it from Windows Settings and try again.';
      Exit;
    end;

    // Wait for Inno Setup's cloned second-phase uninstaller to finish removing unins000.exe and its registry key
    WaitMs := 0;
    while (WaitMs < 15000) and (FileExists(UninstallExe) or RegKeyExists(RegRoot, UninstallKey)) do
    begin
      Sleep(150);
      WaitMs := WaitMs + 150;
    end;
  end;
end;

; Built by .github/workflows/release-windows.yml with: /DAppVersion /DSourceDir (publish folder) /DIconPath
#ifndef AppVersion
  #error AppVersion is required, for example /DAppVersion=1.4.0
#endif

[Setup]
AppId={{A3C1D5E7-5B2F-4C8D-9E61-7F0A2B4D6C18}
AppName=Drona Annotator
AppVersion={#AppVersion}
AppPublisher=Debanjan Bhattacharya
DefaultDirName={autopf}\Drona Annotator
DefaultGroupName=Drona Annotator
OutputBaseFilename=Drona-Annotator-Setup-{#AppVersion}-x64
SetupIconFile={#IconPath}
UninstallDisplayIcon={app}\Drona.Wpf.exe
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Drona Annotator"; Filename: "{app}\Drona.Wpf.exe"

[Run]
Filename: "{app}\Drona.Wpf.exe"; Description: "Start Drona Annotator"; Flags: nowait postinstall skipifsilent

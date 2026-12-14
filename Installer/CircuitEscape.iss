; Inno Setup script for the Windows installer of Circuit Escape.
; Build the game first (Build/Presentation), then compile with:
;   ISCC.exe /DAppVersion=1.0.0 Installer\CircuitEscape.iss
; Output: ..\tmp\release\CircuitEscape-Setup.exe

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#define AppName "Circuit Escape"
#define AppExe "Circuit Escape.exe"
#define BuildDir "..\Build\Presentation"

[Setup]
AppId={{F1B7ABEA-1429-421A-A374-508FDD5665E5}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Pixel Forge Studio (YAM415 Group GX)
AppPublisherURL=https://erkanrzgc.github.io/circuit-escape/
AppSupportURL=https://github.com/erkanrzgc/circuit-escape
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\tmp\release
OutputBaseFilename=CircuitEscape-Setup
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

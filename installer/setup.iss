#ifndef AppVersion
  #error Specify /DAppVersion=1.2.0
#endif

#define AppName "Bilibili Download Lite"
#define AppExe "Bilibili-Download-Lite-win-x64.exe"

[Setup]
AppId=BilibiliDownloadLite.fepicture
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=fepicture
AppPublisherURL=https://github.com/fepicture/bilibili-download
AppSupportURL=https://github.com/fepicture/bilibili-download
AppUpdatesURL=https://github.com/fepicture/bilibili-download/releases/latest
DefaultDirName={localappdata}\Programs\Bilibili Download Lite
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\dist
OutputBaseFilename=Bilibili-Download-Lite-Setup-win-x64
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "chinesesimplified"; MessagesFile: "..\dist\installer-input\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\installer-input\tools\*.exe"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "..\dist\installer-input\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

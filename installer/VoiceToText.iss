; Inno Setup 6 Script for VoiceToText
; Compiles into VoiceToText-Setup-v{MyAppVersion}.exe
; Run via: iscc /DMyAppVersion=1.0.0 /DPublishDir="..\dist\v1.0.0\publish" /DOutputDir="..\dist\v1.0.0" installer\VoiceToText.iss

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\dist\v" + MyAppVersion + "\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist\v" + MyAppVersion
#endif
#ifndef VariantSuffix
  #define VariantSuffix ""
#endif

#define MyAppName "VoiceToText"
#define MyAppExeName "VoiceToText.exe"
#define MyAppPublisher "VoiceToText"

[Setup]
AppId={{8F6C3E1A-4D2B-4B9E-9A71-5E2C8D1F4A90}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir={#OutputDir}
OutputBaseFilename=VoiceToText-Setup-v{#MyAppVersion}{#VariantSuffix}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=force
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

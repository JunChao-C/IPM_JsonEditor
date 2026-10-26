#define MyAppName "TestConfigEditor"
#define MyAppDisplayName "测试配置编辑器"
#define MyAppVersion "1.1.1"
#define MyAppPublisher "IPM"
#define MyAppExeName "TestConfigEditor.exe"
#ifndef PublishDir
#define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{9D1D7920-AB69-4C35-98A4-1AF09F0715B8}
AppName={#MyAppDisplayName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppDisplayName}安装程序
VersionInfoProductName={#MyAppDisplayName}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppDisplayName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\release
OutputBaseFilename=TestConfigEditor-Setup-{#MyAppVersion}-x64
SetupIconFile=..\src\TestConfigEditor\Assets\icon.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "logs\*"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\{#MyAppDisplayName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppDisplayName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加快捷方式："; Flags: unchecked

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "运行{#MyAppDisplayName}"; Flags: nowait postinstall skipifsilent

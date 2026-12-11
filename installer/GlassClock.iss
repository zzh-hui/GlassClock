; Inno Setup 6 脚本
; 用于生成 GlassClock 安装包
; 注意：.NET Framework 4.0 需要用户系统自带，或由安装程序引导安装。

#define MyAppName "GlassClock"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "zzh-hui"
#define MyAppURL "https://github.com/zzh-hui/GlassClock"
#define MyAppExeName "GlassClock.exe"

[Setup]
AppId={{6F2A8C31-1B11-4A70-9E1E-8B9FF6A0A111}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=..\installer-output
OutputBaseFilename=GlassClockSetup-{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=6.0

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "其他快捷方式:"; Flags: unchecked

[Files]
Source: "..\bin\Release\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸载 {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "运行 {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
function Net40Installed(): Boolean;
var
  Installed: Cardinal;
begin
  Result := False;
  if RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Installed', Installed) then
    Result := Installed = 1;
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not Net40Installed() then
  begin
    if MsgBox('未检测到 .NET Framework 4.x。' + #13#10 +
              'GlassClock 需要 .NET Framework 4.0 或更高版本。' + #13#10 +
              'Windows 10/11 通常已经自带兼容版本。' + #13#10 + #13#10 +
              '是否仍要继续安装？', mbConfirmation, MB_YESNO) = IDNO then
      Result := False;
  end;
end;

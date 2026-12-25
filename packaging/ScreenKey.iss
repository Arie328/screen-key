[Setup]
AppId=Arie328.ScreenKey
AppName=键映
AppVersion=1.1.1
AppPublisher=Arie328
AppPublisherURL=https://github.com/Arie328/screen-key
DefaultDirName={localappdata}\Programs\ScreenKey
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\ScreenKey.exe
SetupIconFile=screen-key.ico
OutputDir=..\dist
OutputBaseFilename=JianYing-1.1.1-Setup
Compression=lzma2
WizardStyle=modern
[Files]
Source: "..\dist\ScreenKey.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"
[Icons]
Name: "{userprograms}\键映"; Filename: "{app}\ScreenKey.exe"
Name: "{userdesktop}\键映"; Filename: "{app}\ScreenKey.exe"; Tasks: desktopicon
[Tasks]
Name: desktopicon; Description: "创建桌面快捷方式"; Flags: unchecked
[Run]
Filename: "{app}\ScreenKey.exe"; Description: "启动键映"; Flags: nowait postinstall skipifsilent

[Code]
procedure RemovePreviousShortcut(const LinkPath: String);
var
  Shell, Link: Variant;
begin
  if not FileExists(LinkPath) then exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(LinkPath);
    if CompareText(Link.TargetPath, ExpandConstant('{app}\ScreenKey.exe')) = 0 then
      DeleteFile(LinkPath);
  except
    Log('Could not inspect previous shortcut: ' + LinkPath);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then begin
    RemovePreviousShortcut(ExpandConstant('{userprograms}\Screen Key.lnk'));
    RemovePreviousShortcut(ExpandConstant('{userdesktop}\Screen Key.lnk'));
  end;
end;

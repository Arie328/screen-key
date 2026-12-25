[Setup]
AppId=Arie328.ScreenKey
AppName=Screen Key
AppVersion=1.0.0
AppPublisher=Arie328
AppPublisherURL=https://github.com/Arie328/screen-key
DefaultDirName={localappdata}\Programs\ScreenKey
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\ScreenKey.exe
SetupIconFile=screen-key.ico
OutputDir=..\dist
OutputBaseFilename=ScreenKey-1.0.0-Setup
Compression=lzma2
WizardStyle=modern
[Files]
Source: "..\dist\ScreenKey.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"
[Icons]
Name: "{userprograms}\Screen Key"; Filename: "{app}\ScreenKey.exe"
Name: "{userdesktop}\Screen Key"; Filename: "{app}\ScreenKey.exe"; Tasks: desktopicon
[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked
[Run]
Filename: "{app}\ScreenKey.exe"; Description: "Launch Screen Key"; Flags: nowait postinstall skipifsilent

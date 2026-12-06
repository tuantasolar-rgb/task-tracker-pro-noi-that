; =============================================================================
; Task Tracker Pro v1.1.1 — Inno Setup script
; Build DUY NHAT tren GitHub Actions (windows-latest):
;   dotnet publish WPF win-x64 self-contained  ->  iscc TaskTrackerPro.iss
; KHONG build tren may nguoi dung, KHONG cai SDK, KHONG winget, KHONG
; restore/build luc cai, KHONG can mang luc cai.
; Duong build-tren-may cu (stub + setup.bat) DA NGUNG — xem
; packaging/setup.bat.DEPRECATED (chi giu de doi chieu, khong dung nua).
; Kiem chung: packaging/CHECKLIST.md
; =============================================================================

#define MyAppName "Task Tracker Pro"
#define MyAppVersion "1.1.1"
#define MyAppPublisher "Task Tracker Pro"
#define MyAppExeName "TaskTrackerPro.exe"
#define MyAppId "{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}"

[Setup]
AppId={{#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppSupportURL=https://github.com/tuantasolar-rgb/task-tracker-pro-noi-that
AppUpdatesURL=https://github.com/tuantasolar-rgb/task-tracker-pro-noi-that/releases
DefaultDirName={userpf}\{#MyAppName}
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest
OutputDir=..\installer
OutputBaseFilename=CaiDat-TaskTrackerPro-v1.1.1
SetupIconFile=..\code\src\TaskTrackerPro.Wpf\app.ico
UninstallDisplayIcon={app}\app\{#MyAppExeName}
VersionInfoVersion=1.1.1.0
VersionInfoDescription={#MyAppName} - Theo doi viec thi cong noi that
VersionInfoProductName={#MyAppName}
Compression=lzma2/ultra
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern
DisableProgramGroupPage=yes
ShowLanguageDialog=no
UninstallDisplayName={#MyAppName} {#MyAppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
; Chi file DA PUBLISH (exe + runtime .NET 8 + SQLite native + wwwroot).
; Khong mang ma nguon, khong mang goi NuGet.
Source: "..\publish\*"; DestDir: "{app}\app"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "TaskTrackerPro.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "uninstall.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "HUONG-DAN.md"; DestDir: "{app}"; Flags: ignoreversion

[Run]
Filename: "{app}\app\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  OldAppBackedUp: Boolean;

{ --- Lay thu muc that tu registry Shell Folders (chong OneDrive doi huong).
    Khong bao gio hardcode %USERPROFILE%\Desktop hay %USERPROFILE%\Start Menu.
    Doc khong duoc thi fallback ve hang Inno (no cung phan giai qua shell API). --- }
function GetShellFolder(const ValueName, Fallback: String): String;
var
  S: String;
begin
  if RegQueryStringValue(HKEY_CURRENT_USER,
      'Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders',
      ValueName, S) and (S <> '') and DirExists(S) then
    Result := S
  else
    Result := Fallback;
end;

function GetDesktopDir(): String;
begin
  Result := GetShellFolder('Desktop', ExpandConstant('{autodesktop}'));
end;

function GetStartMenuProgramsDir(): String;
var
  S: String;
begin
  if RegQueryStringValue(HKEY_CURRENT_USER,
      'Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders',
      'Start Menu', S) and (S <> '') and DirExists(S) then
    Result := S + '\Programs\{#MyAppName}'
  else
    Result := ExpandConstant('{autoprograms}\{#MyAppName}');
end;

function CreateLink(const LinkPath, TargetPath, WorkDir, Description: String): Boolean;
var
  Shell, Link: Variant;
begin
  Result := False;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(LinkPath);
    Link.TargetPath := TargetPath;
    Link.WorkingDirectory := WorkDir;
    Link.Description := Description;
    Link.Save;
    Result := True;
  except
    Log('Khong tao duoc shortcut: ' + LinkPath + ' - ' + GetExceptionMessage());
  end;
end;

procedure CreateShortcuts();
var
  ExePath, WorkDir, DesktopLink, GroupDir, StartLink: String;
begin
  ExePath := ExpandConstant('{app}\app\{#MyAppExeName}');
  WorkDir := ExpandConstant('{app}\app');
  if WizardIsTaskSelected('desktopicon') then
  begin
    DesktopLink := GetDesktopDir() + '\{#MyAppName}.lnk';
    if CreateLink(DesktopLink, ExePath, WorkDir, '{#MyAppName} - Theo doi viec thi cong noi that') then
      Log('DESKTOP OK: ' + DesktopLink)
    else
      Log('DESKTOP FAIL: ' + DesktopLink);
  end
  else
    Log('DESKTOP SKIP: nguoi dung khong chon tao icon Desktop.');
  GroupDir := GetStartMenuProgramsDir();
  if not DirExists(GroupDir) then
    ForceDirectories(GroupDir);
  StartLink := GroupDir + '\{#MyAppName}.lnk';
  if CreateLink(StartLink, ExePath, WorkDir, '{#MyAppName} - Theo doi viec thi cong noi that') then
    Log('STARTMENU OK: ' + StartLink)
  else
    Log('STARTMENU FAIL: ' + StartLink);
  Log('BAT FALLBACK: ' + ExpandConstant('{app}\TaskTrackerPro.bat'));
end;

procedure DeleteShortcuts();
var
  DesktopLink, StartLink, GroupDir: String;
begin
  DesktopLink := GetDesktopDir() + '\{#MyAppName}.lnk';
  if FileExists(DesktopLink) then
    DeleteFile(DesktopLink);
  GroupDir := GetStartMenuProgramsDir();
  StartLink := GroupDir + '\{#MyAppName}.lnk';
  if FileExists(StartLink) then
    DeleteFile(StartLink);
  if DirExists(GroupDir) then
    RemoveDir(GroupDir);
end;

function IsAppRunning(): Boolean;
var
  ResultCode: Integer;
  TempFile: String;
  Output: AnsiString;
  OutputStr: String;
begin
  { tasklist chi liet ke tien trinh khop bo loc — khong tu khop nhu probe PowerShell. }
  TempFile := ExpandConstant('{tmp}\ttpro_tasklist.txt');
  Exec('cmd.exe', '/c tasklist /FI "IMAGENAME eq {#MyAppExeName}" /NH > "' + TempFile + '"',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := False;
  { LoadStringFromFile doi var AnsiString (khong phai String/UnicodeString) —
    sai kieu la iscc bao "Type mismatch" o dong nay. Doi sang String roi moi Pos. }
  if LoadStringFromFile(TempFile, Output) then
  begin
    OutputStr := Output;
    Result := Pos('{#MyAppExeName}', OutputStr) > 0;
  end;
  if FileExists(TempFile) then
    DeleteFile(TempFile);
end;

procedure KillOldApp();
var
  ResultCode: Integer;
  I: Integer;
begin
  if not IsAppRunning() then
    Exit;
  Log('Phat hien app dang chay - se tat de cai de.');
  Exec('taskkill.exe', '/F /IM {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  for I := 1 to 10 do
  begin
    Sleep(500);
    if not IsAppRunning() then
    begin
      Log('[OK] Da tat app cu.');
      Exit;
    end;
  end;
  RaiseException('Khong tat duoc Task Tracker Pro dang chay. Hay tat app roi chay lai bo cai dat. Neu khong thay cua so app, mo Task Manager, tim {#MyAppExeName} roi End task.');
end;

procedure BackupOldApp();
var
  AppDir, OldDir: String;
begin
  OldAppBackedUp := False;
  AppDir := ExpandConstant('{app}\app');
  OldDir := ExpandConstant('{app}\app.old');
  if DirExists(OldDir) then
    DelTree(OldDir, True, True, True);
  if DirExists(AppDir) then
  begin
    if not RenameFile(AppDir, OldDir) then
      RaiseException('Khong doi duoc thu muc app cu (co the app van dang chay). Hay tat Task Tracker Pro roi chay lai bo cai dat.');
    OldAppBackedUp := True;
    Log('Da doi app cu sang app.old de rollback khi can.');
  end;
end;

procedure RollbackOldApp();
begin
  if DirExists(ExpandConstant('{app}\app')) then
    DelTree(ExpandConstant('{app}\app'), True, True, True);
  if OldAppBackedUp and DirExists(ExpandConstant('{app}\app.old')) then
  begin
    RenameFile(ExpandConstant('{app}\app.old'), ExpandConstant('{app}\app'));
    Log('Da khoi phuc ban cu tu app.old.');
  end;
end;

function RunSelfCheck(): Boolean;
var
  ResultCode: Integer;
begin
  Log('[*] Dang tu kiem tra ban vua cai (--selfcheck)...');
  Result := False;
  if not Exec(ExpandConstant('{app}\app\{#MyAppExeName}'), '--selfcheck', '',
      SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    ResultCode := 1;
  Log('Selfcheck exit code: ' + IntToStr(ResultCode));
  Result := ResultCode = 0;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
  begin
    KillOldApp();
    BackupOldApp();
  end;
  if CurStep = ssPostInstall then
  begin
    if not RunSelfCheck() then
    begin
      Log('[LOI] Tu kiem tra that bai. Dang khoi phuc ban cu...');
      RollbackOldApp();
      RaiseException('Tu kiem tra that bai. Ban cu da duoc khoi phuc neu co. Xem %TEMP%\ttpro_selfcheck.log de biet chi tiet.');
    end;
    Log('[OK] Tu kiem tra dat: mo duoc DB, Web 8080 mo duoc.');
    if DirExists(ExpandConstant('{app}\app.old')) then
      DelTree(ExpandConstant('{app}\app.old'), True, True, True);
    CreateShortcuts();
  end;
end;

procedure CurUninstallStepChanged(CurStep: TUninstallStep);
begin
  { Giu lai du lieu: KHONG xoa %LocalAppData%\TaskTrackerPro. Inno chi go
    nhung gi no cai; thu muc du lieu khong nam trong danh sach cai. }
  if CurStep = usUninstall then
  begin
    DeleteShortcuts();
    if DirExists(ExpandConstant('{app}\app.old')) then
      DelTree(ExpandConstant('{app}\app.old'), True, True, True);
  end;
end;

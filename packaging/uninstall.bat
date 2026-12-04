@echo off
REM Go cai dat Task Tracker Pro - khong xoa du lieu lam viec
set "APPDIR=%~dp0"
if "%APPDIR:~-1%"=="\" set "APPDIR=%APPDIR:~0,-1%"
echo Dang go cai dat Task Tracker Pro...
taskkill /F /IM TaskTrackerPro.exe >nul 2>&1
timeout /t 2 /nobreak >nul
set "REALDESKTOP="
for /f "tokens=2*" %%a in ('reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders" /v Desktop 2^>nul') do set "REALDESKTOP=%%b"
if not defined REALDESKTOP set "REALDESKTOP=%USERPROFILE%\Desktop"
if exist "%REALDESKTOP%\Task Tracker Pro.lnk" del "%REALDESKTOP%\Task Tracker Pro.lnk"
set "REALSTARTMENU="
for /f "tokens=2*" %%a in ('reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders" /v "Start Menu" 2^>nul') do set "REALSTARTMENU=%%b"
if defined REALSTARTMENU if exist "%REALSTARTMENU%\Programs\Task Tracker Pro\Task Tracker Pro.lnk" del "%REALSTARTMENU%\Programs\Task Tracker Pro\Task Tracker Pro.lnk"
if defined REALSTARTMENU if exist "%REALSTARTMENU%\Programs\Task Tracker Pro" rmdir "%REALSTARTMENU%\Programs\Task Tracker Pro" >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{CBEB487B-FAC1-475A-9FB5-2A8AA69682F8}_is1" /f >nul 2>&1
echo Da go xong. Du lieu van giu lai tai %LOCALAPPDATA%\TaskTrackerPro
echo De xoa ca du lieu, xoa tay thu muc tren.
echo Dang don dep thu muc cai dat...
echo @echo off > "%TEMP%\ttpro_cleanup.bat"
echo timeout /t 3 /nobreak ^>nul >> "%TEMP%\ttpro_cleanup.bat"
echo rmdir /s /q "%APPDIR%" >> "%TEMP%\ttpro_cleanup.bat"
echo ^(goto^) 2^>nul ^& del "%%~f0" >> "%TEMP%\ttpro_cleanup.bat"
start "" "%TEMP%\ttpro_cleanup.bat"
exit /b 0

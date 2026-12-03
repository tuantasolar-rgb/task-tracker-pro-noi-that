@echo off
REM Task Tracker Pro - chay app da cai (ban Inno Setup).
REM Chi chay, khong build: app da duoc publish san trong thu muc app.
REM Neu chua cai dat, chay bo cai CaiDat-TaskTrackerPro-v1.0.0.exe truoc.
set "APPDIR=%~dp0"
if "%APPDIR:~-1%"=="\" set "APPDIR=%APPDIR:~0,-1%"
if not exist "%APPDIR%\app\TaskTrackerPro.exe" goto :missing
start "" "%APPDIR%\app\TaskTrackerPro.exe" %*
exit /b 0
:missing
echo Khong thay file app. Hay chay bo cai dat CaiDat-TaskTrackerPro-v1.0.0.exe
pause
exit /b 1

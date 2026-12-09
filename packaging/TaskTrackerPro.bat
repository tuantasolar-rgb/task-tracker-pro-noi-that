@echo off
REM Task Tracker Pro - chay app da cai
set "APPDIR=%~dp0"
if "%APPDIR:~-1%"=="\" set "APPDIR=%APPDIR:~0,-1%"
if not exist "%APPDIR%\app\TaskTrackerPro.exe" goto :missing
start "" "%APPDIR%\app\TaskTrackerPro.exe" %*
exit /b 0
:missing
echo Khong thay file app. Hay chay lai bo cai dat CaiDat-TaskTrackerPro-v3.0.0.exe
pause
exit /b 1

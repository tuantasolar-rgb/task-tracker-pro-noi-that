@echo off
REM Task Tracker Pro 3.0.0 - Setup
REM Duoc goi tu bo cai dat CaiDat-TaskTrackerPro-v3.0.0.exe
REM Goi cai dat chua app DA PUBLISH, khong build tu ma nguon luc cai.
REM File nay phai luu dang CRLF. Khong dung khoi ngoac don trong :log.
setlocal EnableDelayedExpansion
set "LOG=%TEMP%\ttpro_install.log"
echo [%date% %time%] Bat dau cai dat Task Tracker Pro 3.0.0 > "%LOG%"
title Task Tracker Pro - Dang cai dat...

call :log "============================================================"
call :log "  TASK TRACKER PRO NOI THAT - Cai dat tu dong"
call :log "  Phien ban 3.0.0 - WPF + SQLite + Web tho 8080"
call :log "============================================================"
call :log ""

REM Cat backslash cuoi cua %~dp0 ngay dau, neu khong moi duong dan truyen cho
REM chuong trinh ngoai se bi bien thanh ky tu quote le
set "SRCDIR=%~dp0"
if "%SRCDIR:~-1%"=="\" set "SRCDIR=%SRCDIR:~0,-1%"
set "APPDIR=%USERPROFILE%\TaskTrackerPro"
set "VER="
if exist "%SRCDIR%\version.txt" set /p VER=<"%SRCDIR%\version.txt"
if "%VER%"=="" set "VER=3.0.0"
set "ROLLED=0"

REM ---------- 0. Kiem tra goi cai dat giai nen day du ----------
if not exist "%SRCDIR%\app\TaskTrackerPro.exe" goto :missing_exe
if not exist "%SRCDIR%\app\TaskTrackerPro.dll" goto :missing_dll
if not exist "%SRCDIR%\TaskTrackerPro.bat" goto :missing_bat
if not exist "%SRCDIR%\uninstall.bat" goto :missing_uninst
if not exist "%SRCDIR%\create_shortcuts.ps1" goto :missing_ps1
if not exist "%SRCDIR%\version.txt" goto :missing_ver
if not exist "%SRCDIR%\HUONG-DAN.md" goto :missing_doc
if not exist "%SRCDIR%\LICENSES.md" goto :missing_lic
call :log "[OK] Goi cai dat day du."
goto :stop_old
:missing_exe
call :log "[LOI] Goi cai dat thieu file app\TaskTrackerPro.exe."
goto :fail_missing
:missing_dll
call :log "[LOI] Goi cai dat thieu file app\TaskTrackerPro.dll."
goto :fail_missing
:missing_bat
call :log "[LOI] Goi cai dat thieu file TaskTrackerPro.bat."
goto :fail_missing
:missing_uninst
call :log "[LOI] Goi cai dat thieu file uninstall.bat."
goto :fail_missing
:missing_ps1
call :log "[LOI] Goi cai dat thieu file create_shortcuts.ps1."
goto :fail_missing
:missing_ver
call :log "[LOI] Goi cai dat thieu file version.txt."
goto :fail_missing
:missing_doc
call :log "[LOI] Goi cai dat thieu file HUONG-DAN.md."
goto :fail_missing
:missing_lic
call :log "[LOI] Goi cai dat thieu file LICENSES.md."
goto :fail_missing
:fail_missing
call :log "Hay tai lai file CaiDat-TaskTrackerPro-v3.0.0.exe."
call :log "Thu muc giai nen:"
call :log "%SRCDIR%\."
goto :fail

REM ---------- 1. Tat app cu neu dang chay ----------
:stop_old
tasklist /FI "IMAGENAME eq TaskTrackerPro.exe" /NH 2>nul | findstr /i /c:"TaskTrackerPro.exe" >nul
if %errorlevel% neq 0 goto :backup_old
call :log "Phat hien app dang chay - se tat de cai de."
taskkill /F /IM TaskTrackerPro.exe >> "%LOG%" 2>&1
timeout /t 5 /nobreak >nul
tasklist /FI "IMAGENAME eq TaskTrackerPro.exe" /NH 2>nul | findstr /i /c:"TaskTrackerPro.exe" >nul
if %errorlevel% equ 0 goto :still_running
call :log "[OK] Da tat app cu."
goto :backup_old
:still_running
call :log "[LOI] Khong tat duoc app dang chay."
call :log "Hay tat Task Tracker Pro roi chay lai bo cai dat."
call :log "Neu khong thay cua so app, mo Task Manager, tim TaskTrackerPro.exe roi End task."
goto :fail

REM ---------- 2. Doi app cu sang app.old de rollback khi can ----------
REM Khong rmtree truoc khi chep. File danh dau phien ban version.txt giu lai
REM ban cu trong version.old.txt de rollback khoi phuc dung ban cu.
:backup_old
if not exist "%APPDIR%\app" goto :copy_app
if exist "%APPDIR%\version.txt" copy /y "%APPDIR%\version.txt" "%APPDIR%\version.old.txt" >> "%LOG%" 2>&1
if exist "%APPDIR%\app.old" rmdir /s /q "%APPDIR%\app.old"
if exist "%APPDIR%\app.old" goto :backup_fail
rename "%APPDIR%\app" "app.old"
if %errorlevel% neq 0 goto :backup_fail
set "ROLLED=1"
call :log "[OK] Da doi app cu sang app.old de rollback khi can."
goto :copy_app
:backup_fail
call :log "[LOI] Khong doi duoc thu muc app cu - co the app van dang chay."
goto :fail

REM ---------- 3. Chep ung dung da publish ----------
:copy_app
call :log "[1/4] Dang chep ung dung..."
if not exist "%APPDIR%" mkdir "%APPDIR%"
if not exist "%APPDIR%\app" mkdir "%APPDIR%\app"
xcopy /e /y /q "%SRCDIR%\app\*" "%APPDIR%\app" >> "%LOG%" 2>&1
if %errorlevel% neq 0 goto :copy_fail
copy /y "%SRCDIR%\TaskTrackerPro.bat" "%APPDIR%\TaskTrackerPro.bat" >> "%LOG%" 2>&1
copy /y "%SRCDIR%\uninstall.bat" "%APPDIR%\uninstall.bat" >> "%LOG%" 2>&1
copy /y "%SRCDIR%\HUONG-DAN.md" "%APPDIR%\HUONG-DAN.md" >> "%LOG%" 2>&1
copy /y "%SRCDIR%\LICENSES.md" "%APPDIR%\LICENSES.md" >> "%LOG%" 2>&1
copy /y "%SRCDIR%\version.txt" "%APPDIR%\version.txt" >> "%LOG%" 2>&1
if not exist "%APPDIR%\app\TaskTrackerPro.exe" goto :copy_fail
if not exist "%APPDIR%\version.txt" goto :copy_fail
call :log "[OK] Da chep vao: %APPDIR%"
goto :shortcuts
:copy_fail
call :log "[LOI] Chep file that bai."
goto :rollback

REM ---------- 4. Shortcut Desktop + Start Menu ----------
REM Thu muc that lay tu registry Shell Folders trong create_shortcuts.ps1,
REM khong hardcode %USERPROFILE%\Desktop. Loi shortcut la best-effort:
REM ghi dung stdout/stderr that cua PowerShell vao log, khong dung installer.
:shortcuts
call :log "[2/4] Dang tao shortcut..."
if not exist "%SRCDIR%\create_shortcuts.ps1" goto :missing_ps1b
powershell -NoProfile -ExecutionPolicy Bypass -File "%SRCDIR%\create_shortcuts.ps1" -AppDir "%APPDIR%" >> "%LOG%" 2>&1
call :log "PowerShell tao shortcut thoat ma %errorlevel%."
findstr /c:"DESKTOP " /c:"STARTMENU " /c:"BAT FALLBACK" "%LOG%"
goto :selfcheck
:missing_ps1b
call :log "[LOI] Khong thay file create_shortcuts.ps1 trong goi cai dat."
goto :fail

REM ---------- 5. Tu kiem tra ban vua cai ----------
:selfcheck
call :log "[3/4] Dang tu kiem tra ban vua cai..."
if exist "%TEMP%\ttpro_selfcheck.log" del "%TEMP%\ttpro_selfcheck.log"
"%APPDIR%\app\TaskTrackerPro.exe" --selfcheck >> "%LOG%" 2>&1
call :log "Selfcheck thoat ma %errorlevel%."
findstr /c:"SELFCHECK OK" "%TEMP%\ttpro_selfcheck.log" >nul 2>&1
if %errorlevel% neq 0 goto :selfcheck_fail
call :log "[OK] Tu kiem tra dat: app khoi dong duoc."
goto :launch
:selfcheck_fail
call :log "[LOI] Tu kiem tra that bai. Dang khoi phuc ban cu..."
goto :rollback

REM ---------- 6. Khoi phuc ban cu khi loi ----------
:rollback
if "%ROLLED%"=="1" goto :do_rollback
call :log "Khong co ban cu de khoi phuc."
goto :fail
:do_rollback
if exist "%APPDIR%\app" rmdir /s /q "%APPDIR%\app"
rename "%APPDIR%\app.old" "app"
if exist "%APPDIR%\version.old.txt" copy /y "%APPDIR%\version.old.txt" "%APPDIR%\version.txt" >> "%LOG%" 2>&1
call :log "[OK] Da khoi phuc ban cu tu app.old."
goto :fail

REM ---------- 7. Tu mo app sau khi cai xong ----------
:launch
call :log "[4/4] Cai dat xong."
call :log ""
call :log "============================================================"
call :log "  CAI DAT HOAN TAT! Dang mo ung dung..."
call :log "  Mo bang shortcut Desktop / Start Menu neu app khong tu mo."
call :log "============================================================"
REM Vong 7 - mo app bang PowerShell Start-Process voi stdout/stderr redirect ra file:
REM `start` de app ke thua handle stdout/stderr cua chuoi cai dat; app con chay thi
REM ben doi installer khong bao gio thay pipe dong (run #9 timeout 600s du cai dat da
REM xong [4/4] va stub + cmd da thoat). Redirect ra file cat pipe o nguon; app GUI
REM van mo cua so binh thuong. Neu PowerShell loi thi fallback `start` de app van mo.
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%APPDIR%\app\TaskTrackerPro.exe' -RedirectStandardOutput '%TEMP%\ttpro_app_stdout.log' -RedirectStandardError '%TEMP%\ttpro_app_stderr.log'" >> "%LOG%" 2>&1
if %errorlevel% neq 0 start "" "%APPDIR%\app\TaskTrackerPro.exe"
exit /b 0

:fail
call :log "Cai dat that bai. Log chi tiet: %LOG%"
REM Chi pause khi chay tuong tac de nguoi dung doc loi: tren CI (bien CI=true
REM do GitHub Actions dat, ke thua qua stub.exe -> cmd) khong co ai bam phim
REM nen pause se treo bo cai dat vinh vien (run 48322294399 ket step 15).
REM Khong co pause thi van thoat ma 1, loi da ghi trong %LOG%.
if not defined CI pause
exit /b 1

:log
echo %*
echo %* >> "%LOG%"
exit /b

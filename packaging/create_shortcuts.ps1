param([string]$AppDir)
# Tao shortcut Task Tracker Pro tren Desktop + Start Menu.
# Thu muc that lay tu registry Shell Folders, khong hardcode %USERPROFILE%\Desktop
# vi OneDrive co the chuyen huong Desktop that.
$ErrorActionPreference = "Stop"

function Get-ShellFolder($name, $fallback) {
    try {
        $v = (Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders" -Name $name -ErrorAction Stop).$name
        if ($v -and (Test-Path $v)) { return $v }
    } catch { }
    return $fallback
}

$exe = Join-Path $AppDir "app\TaskTrackerPro.exe"
if (-not (Test-Path $exe)) {
    Write-Output "SHORTCUT FAIL: khong thay file $exe"
    exit 1
}

$desktop = Get-ShellFolder "Desktop" (Join-Path $env:USERPROFILE "Desktop")
$oneDriveDesktop = Join-Path $env:USERPROFILE "OneDrive\Desktop"
if (-not (Test-Path $desktop) -and (Test-Path $oneDriveDesktop)) { $desktop = $oneDriveDesktop }
$startMenu = Get-ShellFolder "Start Menu" (Join-Path $env:USERPROFILE "Start Menu")

$ws = New-Object -ComObject WScript.Shell
$results = @()
try {
    $sc = $ws.CreateShortcut((Join-Path $desktop "Task Tracker Pro.lnk"))
    $sc.TargetPath = $exe
    $sc.WorkingDirectory = (Join-Path $AppDir "app")
    $sc.Description = "Task Tracker Pro - Theo doi viec thi cong noi that"
    $sc.Save()
    $results += "DESKTOP OK: $(Join-Path $desktop 'Task Tracker Pro.lnk')"
} catch {
    $results += "DESKTOP FAIL: $($_.Exception.Message)"
}
try {
    $progDir = Join-Path $startMenu "Programs\Task Tracker Pro"
    if (-not (Test-Path $progDir)) { New-Item -ItemType Directory -Path $progDir -Force | Out-Null }
    $sc2 = $ws.CreateShortcut((Join-Path $progDir "Task Tracker Pro.lnk"))
    $sc2.TargetPath = $exe
    $sc2.WorkingDirectory = (Join-Path $AppDir "app")
    $sc2.Description = "Task Tracker Pro - Theo doi viec thi cong noi that"
    $sc2.Save()
    $results += "STARTMENU OK: $(Join-Path $progDir 'Task Tracker Pro.lnk')"
} catch {
    $results += "STARTMENU FAIL: $($_.Exception.Message)"
}
$results += "BAT FALLBACK: $(Join-Path $AppDir 'TaskTrackerPro.bat')"
$results | ForEach-Object { Write-Output $_ }

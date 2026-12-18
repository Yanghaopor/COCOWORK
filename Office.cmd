@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "COCO_OFFICE_ROOT=%~dp0"
set "COCO_OFFICE_ENTRY=%~1"
set "COCO_OFFICE_MODE=photos"
if /i "%~1"=="--live" (
    set "COCO_OFFICE_MODE=live"
    set "COCO_OFFICE_ENTRY=%~2"
)
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NoLogo -NonInteractive -Command "$ErrorActionPreference='Stop'; $root=$env:COCO_OFFICE_ROOT; $files='Cast','Room','Activity','Props','Screen','Office' | ForEach-Object { Join-Path $root ('office\'+$_+'.cs') }; Add-Type -Path $files; [Coco.Office]::Run($root,(Join-Path $env:LOCALAPPDATA 'COCO\employees'),$env:COCO_OFFICE_ENTRY,($env:COCO_OFFICE_MODE -eq 'photos'))"
if errorlevel 1 (
    echo COCO office could not open. 1>&2
    pause >nul
    exit /b 1
)
exit /b 0

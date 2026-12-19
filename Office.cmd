@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "COCO_OFFICE_ENTRY=%~1"
set "mode=Photos"
if /i "%~1"=="--live" (
    set "mode=Live"
    set "COCO_OFFICE_ENTRY=%~2"
)
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "%~dp0company\Start.ps1" -Mode %mode%
exit /b %errorlevel%

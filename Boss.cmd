@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "mode=Company"
set "inside="
if /I "%~1"=="--inside" set "inside=-Inside"
if /I "%~1"=="--rp" set "mode=RP"
if /I "%~2"=="--rp" set "mode=RP"
if /I "%~1"=="--project" set "mode=Project"
if /I "%~1"=="--init" set "mode=Init"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "%~dp0company\Start.ps1" -Mode %mode% %inside%
exit /b %errorlevel%

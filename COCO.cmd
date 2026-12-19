@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "boss=%~dp0Boss.cmd"
set "checker=%~dp0CliUpdates.ps1"
set "ps=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
set "fromPath="
if /i "%~0"=="coco" set "fromPath=1"
if /i "%~1"=="--here" (
    set "fromPath=1"
    shift /1
)
if /i "%~1"=="--help" goto commandHelp
if /i "%~1"=="-h" goto commandHelp
if /i "%~1"=="--install" (
    "%ps%" -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Install.ps1"
    exit /b
)
if /i "%~1"=="init" goto initProject
if /i "%~1"=="--init" goto initProject
if /i "%~1"=="--project" goto openProject
if defined fromPath if "%~1"=="" goto openProject
if /i "%~1"=="--gallery" shift /1
if /i "%~1"=="--rp" (
    call "%boss%" --rp
    exit /b
)
if /i "%~1"=="--boss" (
    call "%boss%"
    exit /b
)
if /i "%~1"=="--check" (
    "%ps%" -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File "%checker%" -Mode Check
    exit /b
)
set "mode=Gallery"
if /i "%~1"=="--print" (
    set "mode=Print"
    shift /1
)
set "COCO_GALLERY_ENTRY=%~1"
goto start

:openProject
"%boss%" --project
exit /b

:initProject
if not "%~2"=="" (
    echo Run coco init inside the target folder. 1>&2
    exit /b 2
)
"%boss%" --init
exit /b

:commandHelp
set "mode=Help"
:start
"%ps%" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "%~dp0company\Start.ps1" -Mode %mode%
exit /b %errorlevel%

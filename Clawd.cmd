@echo off
setlocal EnableExtensions EnableDelayedExpansion
rem One logical pixel occupies one terminal cell before scaling.
set "art[1]=..############.."
set "art[2]=..##o######o##.."
set "art[3]=################"
set "art[4]=..############.."
set "art[5]=...#.#....#.#..."

if not "%~1"=="" if /i not "%~1"=="--print" (
    echo Usage: Clawd.cmd [--print] 1>&2
    exit /b 2
)
rem Read the visible window, not MODE's localized text or scrollback size.
set "cols=80"
set "rows=24"
set "ps=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
for /f "tokens=1,2" %%W in ('%ps% -NoLogo -NoProfile -NonInteractive -Command "$s = $Host.UI.RawUI.WindowSize; if ($s.Width -gt 0 -and $s.Height -gt 0) { '{0} {1}' -f $s.Width,$s.Height }"') do (
    set "cols=%%W"
    set "rows=%%X"
)
if !cols! lss 17 goto tooSmall
if !rows! lss 6 goto tooSmall
set /a "scale=(cols*3/5+8)/16, limit=(rows*2/3+2)/5" >nul
if !scale! gtr !limit! set "scale=!limit!"
if !scale! lss 1 set "scale=1"
set /a "left=(cols-16*scale)/2, top=(rows-5*scale)/2" >nul

for /f %%E in ('echo prompt $E^| "%ComSpec%" /d /q') do set "esc=%%E"
set "color[#]=!esc![48;2;217;119;87m"
set "color[o]=!esc![48;2;30;25;23m"
set "color[.]=!esc![49m"
set "space="
set "margin="
for /l %%I in (1,1,!scale!) do set "space=!space! "
for /l %%I in (1,1,!left!) do set "margin=!margin! "

if "%~1"=="" (
    <nul set /p "=!esc![?1049h!esc![?25l!esc![0m!esc![2J!esc![H"
    for /l %%I in (1,1,!top!) do echo(
)
for /l %%Y in (1,1,5) do (
    set "row=!art[%%Y]!"
    set "line=!margin!"
    set "last=."
    for /l %%X in (0,1,15) do (
        set "pixel=!row:~%%X,1!"
        for %%P in (!pixel!) do (
            if not "%%P"=="!last!" set "line=!line!!color[%%P]!"
            set "line=!line!!space!"
            set "last=%%P"
        )
    )
    for /l %%I in (1,1,!scale!) do echo(!line!!esc![0m
)
if "%~1"=="" (
    pause >nul
    <nul set /p "=!esc![0m!esc![?25h!esc![?1049l"
)
exit /b 0

:tooSmall
echo Clawd needs at least 17 columns and 6 rows. 1>&2
if "%~1"=="" pause >nul
exit /b 1

@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "data=%~dp0staff.txt"
set "logic=%~dp0company.cmd"
set "office=%~dp0Office.cmd"
set "boss=%~dp0Boss.cmd"
set "checker=%~dp0CliUpdates.ps1"
set "ps=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
set "cocoHome=%LOCALAPPDATA%\COCO\employees"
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
if /i "%~1"=="--gallery" shift
if not exist "%data%" (
    echo Missing staff.txt next to COCO.cmd. 1>&2
    exit /b 1
)
set "printOnly="
set "oldCP="
set "active="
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
if /i "%~1"=="--print" (
    set "printOnly=1"
    shift
)
set "requested=%~1"
set "cols=116"
set "rows=30"
if not defined printOnly (
    for /f "tokens=1,2" %%W in ('%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoLogo -NoProfile -NonInteractive -Command "$s = $Host.UI.RawUI.WindowSize; if ($s.Width -gt 0 -and $s.Height -gt 0) { '{0} {1}' -f $s.Width,$s.Height }"') do (
        set "cols=%%W"
        set "rows=%%X"
    )
)
if %cols% lss 38 goto tooSmall
if %rows% lss 14 goto tooSmall
for /f "tokens=2 delims=:" %%C in ('chcp') do for %%D in (%%C) do set "oldCP=%%D"
chcp 65001 >nul || exit /b 1
setlocal EnableDelayedExpansion
for /f %%E in ('echo prompt $E^| "%ComSpec%" /d /q') do set "esc=%%E"
set "reset=!esc![0m"
set "accent=!esc![38;2;236;148;111m"
set "muted=!esc![38;2;150;162;182m"
set "brand=!esc![48;2;217;119;87;38;2;26;23;25m COCO !reset!"
set "blank=                                                                "
set "blank=!blank!!blank!"
set "keys="
set "selected=0"
set "page=0"
set "status=0"

rem Each record has a name, a local RGB palette and ten rows of pixels.
for /f "usebackq tokens=1-6 delims=|" %%A in ("!data!") do (
    if "%%A"=="@" (
        set "id=%%B"
        set "keys=!keys!%%B"
        set "name[%%B]=%%C"
        set "role[%%B]=%%D"
        set "cmd[%%B]=%%E"
        set "route[%%B]=%%F"
        set "y=0"
    ) else if "%%A"=="+" (
        for %%P in (%%B) do set "ink[!id!]%%~P"
    ) else (
        set "art[!id!.!y!]=%%A"
        set /a y+=1 >nul
    )
)
if not "!keys!"=="123456789ABCDEFG" (
    echo Invalid COCO roster in staff.txt. 1>&2
    set "status=1"
    goto finish
)
for /l %%I in (0,1,15) do (
    set "id=!keys:~%%I,1!"
    if /i "!requested!"=="!id!" set /a selected=%%I+1 >nul
    for %%J in (!id!) do (
        set "text=!name[%%J]!"
        for /l %%K in (0,1,15) do if not "!text:~%%K,1!"=="" set /a "length[%%J]=%%K+1" >nul
        if not defined art[%%J.9] (
            echo Incomplete portrait %%J. 1>&2
            set "status=1"
            goto finish
        )
    )
)
if defined requested if !selected!==0 (
    echo Usage: coco [init / --boss / --rp / --gallery / --check / --help] 1>&2
    echo        COCO.cmd [--print] [1-9 or A-G] 1>&2
    set "status=2"
    goto finish
)
set "trait[1]=严谨"
set "trait[2]=好奇"
set "trait[3]=直率"
set "trait[4]=沉稳"
set "trait[5]=风趣"
set "trait[6]=细心"
set "team=0"
set "listPage=0"
set "notice="
if not exist "!logic!" (
    echo Missing company.cmd. 1>&2
    set "status=1"
    goto finish
)
call "!logic!" scan
if !cols! gtr 200 set "cols=200"
if !rows! gtr 80 set "rows=80"
set /a "trait=hired%%6+1,perPage=rows-7" >nul
set /a "across=(cols-1)/19, down=(rows-2)/6" >nul
if !across! gtr 4 set "across=4"
if !down! gtr 4 set "down=4"
set /a "capacity=across*down,pages=(15+capacity)/capacity,slot=(cols-1)/across" >nul
if !slot! gtr 30 set "slot=30"
set /a "inset=(cols-slot*across)/2,pad=(slot-16)/2,tail=slot-16-pad" >nul
set "indent=!blank:~0,%inset%!"
set "before=!blank:~0,%pad%!"
set "after=!blank:~0,%tail%!"
if not defined printOnly (
    <nul set /p "=!esc![?1049h!esc![?25l"
    set "active=1"
    call :updates Startup
)

:show
if not defined printOnly <nul set /p "=!reset!!esc![2J!esc![H"
if !team!==1 (call :teamView) else if !selected! equ 0 (call :gallery) else call :detail
if defined printOnly goto finish
set "notice="
%SystemRoot%\System32\choice.exe /n /c !keys!0NPHTSRWVUOLQ >nul
set "key=!errorlevel!"
if !key! geq 29 goto finish
if !key!==28 (
    call "!boss!" --inside --rp
    call "!logic!" scan
    goto show
)
if !key!==27 (
    call "!boss!" --inside
    call "!logic!" scan
    goto show
)
if !key!==26 (
    call :updates Review
    call "!logic!" scan
    goto show
)
if !key!==25 (
    if !team!==1 (
        call "!office!" --live team
    ) else if !selected! gtr 0 (
        call "!office!" --live !id!
    ) else call "!office!" --live all
    goto show
)
if !key!==24 (
    set "view=all"
    if !selected! gtr 0 set "view=!id!"
    if !team!==1 set "view=team"
    call "!office!" !view!
    goto show
)
if !key! leq 0 goto finish
if !key! leq 17 (
    set "team=0"
    set "selected=!key!"
    if !key!==17 set "selected=0"
)
if !key!==23 call "!logic!" scan
if !key!==22 if !team!==0 if !selected! gtr 0 set /a "trait=trait%%6+1" >nul
if !key!==21 (
    set /a "team=1-team,listPage=0" >nul
)
if !key!==20 if !team!==0 if !selected! gtr 0 call "!logic!" hire !id!
if !key! geq 18 if !key! leq 19 (
    set "delta=1"
    if !key!==19 set "delta=-1"
    if !team!==1 (
        set /a "listPage=(listPage+listPages+delta)%%listPages" >nul
    ) else if !selected!==0 (
        set /a "page=(page+pages+delta)%%pages" >nul
    ) else (
        set /a "selected=(selected+15+delta)%%16+1" >nul
    )
)
if !selected! gtr 0 set /a "page=(selected-1)/capacity" >nul
goto show

:gallery
set /a "start=page*capacity,number=page+1,free=rows-down*6" >nul
set "gap=0"
if !free! geq 5 set "gap=1"
set "head=!brand!  全员图鉴"
if !cols! geq 76 set "head=!head!    !seats!    !accent!橙色编号!reset!  本机发现 !found! 种工具"
if !pages! gtr 1 set "head=!head!  !number!/!pages!"
if !free! geq 2 echo(!indent!!head!
if !free! geq 6 echo(
set /a "lastGroup=down-1,lastCol=across-1" >nul
for /l %%R in (0,1,!lastGroup!) do (
    set "labels=!indent!"
    for /l %%Y in (1,1,5) do set "line[%%Y]=!indent!"
    for /l %%C in (0,1,!lastCol!) do (
        set /a "n=start+%%R*across+%%C" >nul
        for %%N in (!n!) do set "who=!keys:~%%N,1!"
        if !n! lss 16 for %%J in (!who!) do (
            if not defined mini[%%J.1] call :paint %%J 1 mini
            for /l %%Y in (1,1,5) do set "line[%%Y]=!line[%%Y]!!before!!mini[%%J.%%Y]!!after!"
            set /a "l=(slot-length[%%J]-2)/2,r=slot-length[%%J]-2-l" >nul
            set "numberInk=!muted!"
            if defined found[%%J] set "numberInk=!accent!"
            for %%L in (!l!) do for %%T in (!r!) do set "labels=!labels!!blank:~0,%%L!!numberInk!%%J!reset! !name[%%J]!!blank:~0,%%T!"
        )
    )
    for /l %%Y in (1,1,5) do echo(!line[%%Y]!
    if %%R equ !lastGroup! (
        if !free! equ 0 (
            <nul set /p "=!reset!!labels!"
        ) else echo(!labels!
    ) else (
        echo(!labels!
        if !gap!==1 echo(
    )
)
if !free! gtr 0 (
    set "help=O公司 L酒馆 编号查看 W照 V动作 Q退"
    if !cols! geq 70 set "help=O 公司  L 酒馆  1-9/A-G 档案  W 照片  V 动作  T 名册  U 更新  Q 退"
    if !pages! gtr 1 set "help=O公司 L酒馆 P/N翻页 V动作 T册 U更 Q退"
    call :footer
)
exit /b

:detail
set /a "idx=selected-1,zoom=(rows-8)/5,maxX=(cols-1)/16" >nul
if !zoom! gtr !maxX! set "zoom=!maxX!"
if !zoom! gtr 1 set /a "zoom=zoom/2*2" >nul
if !zoom! lss 1 set "zoom=1"
set /a "high=5*zoom,offset=(cols-16*zoom)/2" >nul
for %%N in (!idx!) do set "id=!keys:~%%N,1!"
call :paint !id! !zoom! large
if !cols! geq 56 (
    echo( !brand!  !accent!!id!!reset!  !name[%id%]!    !role[%id%]!
) else echo(!accent!!id!!reset! !name[%id%]!
echo(
for /l %%Y in (1,1,!high!) do echo(!blank:~0,%offset%!!large[%id%.%%Y]!
echo(
set "available=未发现命令"
if defined found[%id%] set "available=已发现 !found[%id%]!"
if !cols! geq 74 (
    echo(   !muted!!available! / !route[%id%]!    !seats!    性格 !trait[%trait%]!!reset!
) else (
    echo(!available!   !trait[%trait%]!
    echo(!seats!
)
if defined notice echo(!accent!!notice!!reset!
set "help=S性格 H招 W照 V动作 U更新 T册 0全 Q退"
if !cols! geq 68 set "help=P/N 切换  S 性格  H 招聘  W 照片  V 动作  U 更新  T 名册  0全员 Q退"
call :footer
exit /b

:teamView
set /a "listPages=(hired+perPage-1)/perPage" >nul
if !listPages! lss 1 set "listPages=1"
if !listPage! geq !listPages! set "listPage=0"
set /a "first=listPage*perPage+1,last=first+perPage-1,current=listPage+1" >nul
if !last! gtr !hired! set "last=!hired!"
echo( !brand!   花名册  !current!/!listPages!
echo( !seats!
if !cols! geq 55 echo( !muted!!budgetInfo!!reset!
if defined stateError echo( !accent!!stateError!!reset!
echo(
if !hired!==0 echo( 选择角色，再按 H 招聘。
for /l %%A in (!first!,1,!last!) do for %%I in (!number[%%A]!) do for %%J in (!member[%%I]!) do (
    if !cols! geq 62 (
        echo( !accent!#%%I!reset!   !name[%%J]!   !role[%%J]!   !style[%%I]!
    ) else echo( #%%I  !name[%%J]!   !style[%%I]!
)
set "help=P/N翻页 W照 V动作 U更新 R刷新 0全 Q退"
call :footer
exit /b

:updates
<nul set /p "=!reset!!esc![2J!esc![H"
"!ps!" -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File "!checker!" -Mode %1
if errorlevel 1 (
    echo 版本检查未完成，按任意键继续。
    pause >nul
)
exit /b

:footer
if !cols! lss 40 set "indent="
if defined printOnly (
    echo(!indent!!muted!!help!!reset!
) else (
    <nul set /p "=!esc![!rows!;1H!indent!!muted!!help!!reset!"
)
exit /b

rem Small portraits combine two vertical pixels into one terminal cell.
rem Even zoom levels use full background cells, as in Clawd.cmd.
:paint
set /a "step=1,copies=%2/2,out=0" >nul
if %2==1 set /a "step=2,copies=1" >nul
set "unit=!blank:~0,%2!"
for /l %%Y in (0,!step!,9) do (
    set /a "lower=%%Y+step-1" >nul
    set "up=!art[%1.%%Y]!"
    for %%L in (!lower!) do set "dn=!art[%1.%%L]!"
    set "strip="
    set "prev=.."
    set "glyph=!unit!"
    for /l %%X in (0,1,15) do (
        set "a=!up:~%%X,1!"
        set "b=!dn:~%%X,1!"
        if not "!a!!b!"=="!prev!" (
            set "prev=!a!!b!"
            for %%U in (!a!) do for %%V in (!b!) do (
                if "%%U"=="%%V" (
                    set "glyph=!unit!"
                    if "%%U"=="." (
                        set "strip=!strip!!reset!"
                    ) else set "strip=!strip!!esc![48;2;!ink[%1]%%U!m"
                ) else if "%%U"=="." (
                    set "strip=!strip!!esc![49;38;2;!ink[%1]%%V!m"
                    set "glyph=▄"
                ) else if "%%V"=="." (
                    set "strip=!strip!!esc![49;38;2;!ink[%1]%%U!m"
                    set "glyph=▀"
                ) else (
                    set "strip=!strip!!esc![38;2;!ink[%1]%%U!;48;2;!ink[%1]%%V!m"
                    set "glyph=▀"
                )
            )
        )
        set "strip=!strip!!glyph!"
    )
    for /l %%I in (1,1,!copies!) do (
        set /a "out+=1" >nul
        set "%3[%1.!out!]=!strip!!reset!"
    )
)
exit /b

:finish
if defined active <nul set /p "=!reset!!esc![?25h!esc![?1049l"
if defined oldCP chcp !oldCP! >nul
exit /b !status!

:tooSmall
echo COCO needs at least 38 columns and 14 rows. 1>&2
exit /b 1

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
set "oldCP="
for /f "tokens=2 delims=:" %%C in ('chcp') do for %%D in (%%C) do set "oldCP=%%D"
chcp 65001 >nul || exit /b 1
echo COCO   /   在项目文件夹里运行
echo   coco             创建或打开当前项目，进入终端工作台
echo   coco init        只初始化，不启动员工
echo   coco --boss      默认公司
echo   coco --rp        默认 RP 酒馆
echo   coco --gallery   原型图鉴
echo   coco --check     只检查 CLI 版本
if defined oldCP chcp %oldCP% >nul
exit /b 0

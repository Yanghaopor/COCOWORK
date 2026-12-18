@echo off
rem Called by COCO.cmd in the same local environment. No agent process is started.
if not defined cocoHome exit /b 2
if not defined keys exit /b 2
if "%~1"=="scan" goto scan
if "%~1"=="hire" goto hire
exit /b 2

:scan
set "found=0"
for /l %%I in (0,1,15) do for %%J in ("!keys:~%%I,1!") do (
    set "found[%%~J]="
    for %%C in (!cmd[%%~J]!) do for %%X in (%%C.exe %%C.cmd %%C.bat) do (
        if not "%%~$PATH:X"=="" set "found[%%~J]=%%C"
    )
    if defined found[%%~J] set /a found+=1 >nul
)
call :budget
call :readTeam
exit /b 0

:budget
rem Demo policy for hosted models. The units here are logical CPUs and MiB.
set "keepCPU=2"
set "keepRAM=2048"
set "jobCPU=2"
set "jobRAM=1536"
set "limit="
set "budgetInfo=无法读取系统余量，暂停招聘"
for /f "tokens=1-3" %%A in ('%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -NoLogo -NonInteractive -Command "$ErrorActionPreference='Stop'; $cpu=(Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Property Name,PercentProcessorTime -OperationTimeoutSec 3).Where({$_.Name -eq '_Total'}).PercentProcessorTime; $ram=(Get-CimInstance Win32_OperatingSystem -Property FreePhysicalMemory -OperationTimeoutSec 3).FreePhysicalMemory; if ($null -ne $cpu -and $cpu -le 100 -and $null -ne $ram) { '{0} {1} {2}' -f [Environment]::ProcessorCount,$cpu,[math]::Floor($ram/1024) }"') do (
    set "threads=%%A"
    set "busy=%%B"
    set "memory=%%C"
    set /a "cpuSlots=(threads*(100-busy)/100-keepCPU)/jobCPU,ramSlots=(memory-keepRAM)/jobRAM" >nul
    set "limit=!cpuSlots!"
    if !limit! gtr !ramSlots! set "limit=!ramSlots!"
    if !limit! lss 0 set "limit=0"
    set "budgetInfo=CPU !busy!%% / !threads! 线程    可用内存 !memory! MiB"
)
exit /b

:readTeam
set "hired=0"
set "stateError="
set "lastNumber=0"
for /d %%D in ("!cocoHome!\*") do set /a lastNumber+=1 >nul
rem Slots are numbered consecutively. Never overwrite or skip a damaged record.
for /l %%I in (1,1,!lastNumber!) do if not exist "!cocoHome!\%%I\departed.txt" (
    set /a hired+=1 >nul
    for %%A in (!hired!) do set "number[%%A]=%%I"
    set "record="
    if exist "!cocoHome!\%%I\profile.txt" set /p "record="<"!cocoHome!\%%I\profile.txt"
    set "member[%%I]="
    for /l %%J in (0,1,15) do for /l %%P in (1,1,6) do (
        if "!record!"=="!keys:~%%J,1!.%%P" (
            set "member[%%I]=!keys:~%%J,1!"
            set "style[%%I]=!trait[%%P]!"
        )
    )
    if not defined member[%%I] set "stateError=员工档案 %%I 无法读取，暂停招聘"
)
set "seats=上限未知"
if defined limit set "seats=在职 !hired! / 估算上限 !limit!"
if defined stateError set "seats=档案异常"
exit /b

:hire
if not defined found[%2] (
    set "notice=本机未发现该命令"
    exit /b 1
)
call :budget
call :readTeam
if defined stateError (
    set "notice=!stateError!"
    exit /b 1
)
if not defined limit (
    set "notice=!budgetInfo!"
    exit /b 1
)
if !hired! geq !limit! (
    set "notice=当前没有空余名额"
    exit /b 1
)
set /a "next=lastNumber+1" >nul
rem Directory creation reserves an ID even if a second window hires at the same time.
mkdir "!cocoHome!\!next!"
if errorlevel 1 (
    set "notice=无法创建档案，按 R 刷新"
    exit /b 1
)
>"!cocoHome!\!next!\profile.txt" echo %2.!trait!
call :readTeam
if defined stateError (
    set "notice=!stateError!"
    exit /b 1
)
set "notice=入职成功  #!next!  !trait[%trait%]!"
set /a "trait=trait%%6+1" >nul
exit /b 0

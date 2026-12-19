[CmdletBinding()]
param([string]$BinDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'company\Locale.ps1')
$custom=$PSBoundParameters.ContainsKey('BinDirectory')
if(!$custom){$BinDirectory=Join-Path $env:USERPROFILE '.local\bin'}
$bin=[IO.Path]::GetFullPath($BinDirectory).TrimEnd('\')
$target=Join-Path $bin 'coco.cmd'
$main=Join-Path $PSScriptRoot 'COCO.cmd'
if(!(Test-Path -LiteralPath $main -PathType Leaf) -or $main -eq $target){
    throw [Coco.L]::Pick('请从完整的 COCOWORK 目录安装，命令目录与源码目录应分开。','Install from the full COCOWORK folder. Choose a separate command directory.')
}
if(!$custom){
    $conflict=Get-Command coco -ErrorAction SilentlyContinue
    if($conflict -and $conflict.Source -ne $target){throw [Coco.L]::Pick('系统中已有其他 coco 命令，未改动。','Another coco command is installed. No changes made.')}
}

# Only the installation path is embedded. The caller's current directory is inherited.
$launcher=@'
@echo off
rem Managed by COCOWORK installer v1
setlocal EnableExtensions DisableDelayedExpansion
set "cocoPage="
for /f "tokens=2 delims=:" %%C in ('chcp') do for %%D in (%%C) do set "cocoPage=%%D"
if not defined cocoPage exit /b 1
chcp 65001 >nul || exit /b 1
set "cocoEntry=@@ENTRY@@"
chcp %cocoPage% >nul
if not exist "%cocoEntry%" (
    echo COCO moved. Run Install.ps1 in its new folder. 1>&2
    exit /b 1
)
"%cocoEntry%" --here %*
'@
$launcher=$launcher.Replace('@@ENTRY@@',$main.Replace('%','%%')).Replace([string][char]13,'')
$launcher=$launcher.Replace([string][char]10,[Environment]::NewLine)+[Environment]::NewLine
$encoding=[Text.UTF8Encoding]::new($false)
[void][IO.Directory]::CreateDirectory($bin)
if(Test-Path -LiteralPath $target){
    $file=Get-Item -LiteralPath $target -Force
    if($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        ![IO.File]::ReadAllText($target).StartsWith("@echo off"+[Environment]::NewLine+"rem Managed by COCOWORK installer v1"+[Environment]::NewLine)){
        throw ([Coco.L]::Pick('已存在其他文件，未覆盖 ','Another file already exists. Kept ')+$target)
    }
    if([IO.File]::ReadAllText($target) -cne $launcher){
        $temp=Join-Path $bin ('coco-'+[guid]::NewGuid().ToString('N')+'.tmp')
        try{
            [IO.File]::WriteAllText($temp,$launcher,$encoding)
            # Windows PowerShell converts a plain $null path to an empty string.
            [IO.File]::Replace($temp,$target,[System.Management.Automation.Language.NullString]::Value)
        }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
    }
}else{
    $stream=[IO.File]::Open($target,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try{$bytes=$encoding.GetBytes($launcher);$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
}

function Test-CocoPath([string]$Value){
    if([string]::IsNullOrEmpty($Value)){return $false}
    foreach($entry in $Value.Split(';')){
        if([Environment]::ExpandEnvironmentVariables($entry.Trim().Trim('"')).TrimEnd('\') -eq $bin){return $true}
    }
    return $false
}
if(!$custom){
    $user=[Environment]::GetEnvironmentVariable('Path','User')
    $machine=[Environment]::GetEnvironmentVariable('Path','Machine')
    if(!(Test-CocoPath $user) -and !(Test-CocoPath $machine)){
        $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment')
        try{$raw=$key.GetValue('Path','',[Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)}
        finally{$key.Dispose()}
        $newPath=if($raw){$raw.TrimEnd(';')+';'+$bin}else{$bin}
        [Environment]::SetEnvironmentVariable('Path',$newPath,'User')
    }
    if(!(Test-CocoPath $env:Path)){
        $env:Path=$env:Path.TrimEnd(';')+';'+$bin
        Write-Host ([Coco.L]::Pick('用户 PATH 已就绪。旧终端如未识别命令，请重新打开终端。','User PATH is ready. Reopen older terminals if they cannot find coco.'))
    }
}
Write-Host "COCO  $target"
Write-Host ([Coco.L]::Pick('在目标文件夹运行 coco 打开项目，或用 coco init 只初始化。','Run coco in a project folder to open it, or coco init to initialize only.'))

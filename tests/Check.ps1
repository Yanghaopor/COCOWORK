param([switch]$English)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$sources=@('office','company') | ForEach-Object { [IO.Directory]::GetFiles((Join-Path $root $_),'*.cs') }
$sources+=Join-Path $PSScriptRoot 'CompanyTests.cs'
$sources+=Join-Path $PSScriptRoot 'TerminalTests.cs'
$sources+=Join-Path $PSScriptRoot 'TavernTests.cs'
$sources+=Join-Path $PSScriptRoot 'ProjectTests.cs'
$sources+=Join-Path $PSScriptRoot 'ResponseTests.cs'
$sources+=Join-Path $PSScriptRoot 'InteractionTests.cs'
$sources+=Join-Path $PSScriptRoot 'ProjectBriefTests.cs'
$sources+=Join-Path $PSScriptRoot 'RunEvidenceTests.cs'
$sources+=Join-Path $PSScriptRoot 'WorkflowTests.cs'
$sources+=Join-Path $PSScriptRoot 'MotionTests.cs'
$sources+=Join-Path $PSScriptRoot 'TourTests.cs'
$sources+=Join-Path $PSScriptRoot 'InboxFlowTests.cs'
Add-Type -LiteralPath $sources -ReferencedAssemblies 'System.Core','System.Web.Extensions','System.Xml','System.Data'
$folder=Join-Path ([IO.Path]::GetTempPath()) ('COCO-check-'+[guid]::NewGuid().ToString('N'))
$scratch=New-Item -ItemType Directory -Path $folder

function Test-CocoLauncher {
    $bin=Join-Path $folder '命令 bin'
    $installer=Join-Path $root 'Install.ps1'
    $command=Join-Path $bin 'coco.cmd'
    $work=Join-Path $folder '文件夹 & test [1]!'
    [void][IO.Directory]::CreateDirectory($work)
    & $installer -BinDirectory $bin 6>$null
    $expected=[IO.File]::ReadAllText($command)
    [IO.File]::AppendAllText($command,"rem old managed launcher")
    & $installer -BinDirectory $bin 6>$null
    if([IO.File]::ReadAllText($command) -cne $expected){throw 'Launcher repair failed'}
    $oldPath=$env:Path
    $oldData=$env:LOCALAPPDATA
    Push-Location -LiteralPath $work
    try {
        $env:Path=$bin+';'+$oldPath
        $env:LOCALAPPDATA=Join-Path $folder '本地帐册'
        if((Get-Command coco).Source -ne $command){throw 'Wrong coco launcher'}
        $preview=(& coco --gallery --print 2) -join [Environment]::NewLine
        if($LASTEXITCODE -ne 0 -or $preview -notmatch 'Codex'){throw 'Gallery failed outside the installation directory'}
        & coco init | Out-Null
        if($LASTEXITCODE -ne 0){throw 'Project initialization failed'}
        $marker=Join-Path $work '.coco\project.json'
        $before=[IO.File]::ReadAllText($marker)
        & $env:ComSpec /d /c 'coco init' | Out-Null
        if($LASTEXITCODE -ne 0 -or [IO.File]::ReadAllText($marker) -cne $before){throw 'Command prompt did not reuse the project'}
        $ledgers=@(Get-ChildItem -LiteralPath $env:LOCALAPPDATA -Recurse -File -Filter 'company.json')
        if($ledgers.Count -ne 1){throw 'Repeated initialization changed the number of projects'}
        $state=[IO.File]::ReadAllText($ledgers[0].FullName) | ConvertFrom-Json
        if($state.Folder -ne $work -or $state.Jobs.Count){throw 'Wrong working directory or unexpected dispatch'}
    } finally {
        Pop-Location
        $env:Path=$oldPath
        $env:LOCALAPPDATA=$oldData
    }
    [IO.File]::WriteAllText($command,'rem unrelated')
    $blocked=$false
    try {& $installer -BinDirectory $bin 6>$null} catch {$blocked=$_.Exception.Message.Contains('未覆盖')}
    if(!$blocked -or [IO.File]::ReadAllText($command) -cne 'rem unrelated'){throw 'Unrelated launcher was not protected'}
    Write-Output 'PASS: command install, repair, conflict, PowerShell, CMD, Unicode working directory and idempotency'
}

$originalLanguage=$env:COCO_LANG
try {
    if($English){
        $env:COCO_LANG='en'
        [Coco.InteractionTests]::English($root,$scratch.FullName)
        [Coco.MotionTests]::Run($root,$scratch.FullName)
        [Coco.TourTests]::Run($root,$scratch.FullName)
        [Coco.InboxFlowTests]::Run($root,$scratch.FullName)
        return
    }
    $env:COCO_LANG='zh'
    [Coco.CompanyTests]::Run($root,$scratch.FullName)
    [Coco.TerminalTests]::Run($root,$scratch.FullName)
    [Coco.TerminalTests]::Audio($root)
    [Coco.TavernTests]::Run($root,$scratch.FullName)
    [Coco.ProjectTests]::Run($root,$scratch.FullName)
    [Coco.ResponseTests]::Run($root,$scratch.FullName)
    [Coco.ProjectBriefTests]::Run($root,$scratch.FullName)
    [Coco.RunEvidenceTests]::Run($scratch.FullName)
    [Coco.WorkflowTests]::Run($root,$scratch.FullName)
    [Coco.MotionTests]::Run($root,$scratch.FullName)
    [Coco.TourTests]::Run($root,$scratch.FullName)
    [Coco.InboxFlowTests]::Run($root,$scratch.FullName)
    $adapter=Join-Path $scratch.FullName 'example harness.exe'
    Add-Type -LiteralPath (Join-Path $PSScriptRoot 'HarnessFixture.cs') -OutputAssembly $adapter -OutputType ConsoleApplication
    [Coco.InteractionTests]::Run($root,$scratch.FullName,$adapter)
    & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File $PSCommandPath -English
    if($LASTEXITCODE -ne 0){throw 'English terminal tests failed'}
    Test-CocoLauncher
    if(Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue){
        [Coco.CompanyTests]::VerifyPr($root,$scratch.FullName)
        [Coco.WorkflowTests]::VerifyDeliveries($root,$scratch.FullName)
    }else{Write-Warning 'Git is not installed. PR flow not tested.'}
} finally {
    $env:COCO_LANG=$originalLanguage
    $resolved=(Resolve-Path -LiteralPath $scratch.FullName).ProviderPath
    if($resolved -eq [IO.Path]::GetFullPath($folder) -and $scratch.Name -match '^COCO-check-[0-9a-f]{32}$'){
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}

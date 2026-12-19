param(
    [ValidateSet('Company','RP','Project','Init','Print','Gallery','Photos','Live','Help')][string]$Mode='Company',
    [switch]$Inside
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$data=Join-Path $env:LOCALAPPDATA 'COCO'
$previous=[Console]::OutputEncoding
try {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    if($Mode -eq 'Help'){
        . (Join-Path $PSScriptRoot 'Locale.ps1')
        if([Coco.L]::English){
            Write-Output 'COCO   /   Run in a project folder',
                '  coco             Create or open this project in the terminal',
                '  coco init        Initialize only, without starting workers',
                '  coco --boss      Open the default company',
                '  coco --rp        Open the RP tavern',
                '  coco --gallery   Browse the character gallery',
                '  coco --check     Check CLI versions without installing',
                '  coco --print [1-9/A-G]  Print the gallery or one profile'
        }else{
            Write-Output 'COCO   /   在项目文件夹里运行',
                '  coco             创建或打开当前项目，进入终端工作台',
                '  coco init        只初始化，不启动员工',
                '  coco --boss      默认公司',
                '  coco --rp        默认 RP 酒馆',
                '  coco --gallery   原型图鉴',
                '  coco --check     只检查 CLI 版本',
                '  coco --print [1-9/A-G]  输出图鉴或单人档案'
        }
        return
    }
    $sources='office','company' | ForEach-Object { [IO.Directory]::GetFiles((Join-Path $root $_),'*.cs') }
    Add-Type -LiteralPath $sources -ReferencedAssemblies 'System.Core','System.Web.Extensions','System.Xml','System.Data'
    if($Mode -in 'Gallery','Print'){
        [Coco.Boss]::GalleryView($root,$data,$env:COCO_GALLERY_ENTRY,($Mode -eq 'Print'))
    }elseif($Mode -in 'Live','Photos'){
        [Coco.Office]::Run($root,(Join-Path $data 'employees'),$env:COCO_OFFICE_ENTRY,($Mode -eq 'Photos'))
    }elseif($Mode -in 'Project','Init'){
        [Coco.Boss]::OpenProject($root,$data,[Environment]::CurrentDirectory,($Mode -eq 'Init'))
    }else{
        [Coco.Boss]::Run($root,$data,$Inside.IsPresent,($Mode -eq 'RP'))
    }
} catch {
    $why=$_.Exception
    if($why -is [Management.Automation.MethodInvocationException] -and $why.InnerException){$why=$why.InnerException}
    [Console]::Error.WriteLine("COCO   "+($why.Message -replace '[\x00-\x1F\x7F-\x9F]',' '))
    exit 1
} finally {
    [Console]::OutputEncoding=$previous
}

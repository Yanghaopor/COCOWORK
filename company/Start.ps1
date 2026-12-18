param(
    [ValidateSet('Company','RP','Project','Init')][string]$Mode='Company',
    [switch]$Inside
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$data=Join-Path $env:LOCALAPPDATA 'COCO'
$previous=[Console]::OutputEncoding
try {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    $sources='office','company' | ForEach-Object { [IO.Directory]::GetFiles((Join-Path $root $_),'*.cs') }
    Add-Type -LiteralPath $sources -ReferencedAssemblies 'System.Core','System.Web.Extensions','System.Xml','System.Data'
    if($Mode -in 'Project','Init'){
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

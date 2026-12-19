param([ValidateSet('Startup','Review','Check','Inventory')] [string]$Mode='Check')

$ErrorActionPreference='Stop'
if($Mode -ne 'Inventory'){. (Join-Path $PSScriptRoot 'company\Locale.ps1')}
if([Console]::IsOutputRedirected){[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)}
Add-Type -AssemblyName System.Net.Http
$stable='^\d{1,8}\.\d{1,8}\.\d{1,8}$'
$kimiBase='https://code.kimi.com/kimi-code'
$arm=$env:PROCESSOR_ARCHITECTURE -eq 'ARM64' -or $env:PROCESSOR_ARCHITEW6432 -eq 'ARM64'
$kimiPlatform=if($arm){'win32-arm64'}else{'win32-x64'}
$agyPlatform=if($arm){'windows_arm64'}else{'windows_amd64'}
$packages=@{
    '1'='@anthropic-ai/claude-code'
    '2'='@openai/codex'
    '3'=@('@opencode/cli','opencode-ai')
    '4'='@deepseek-ai/dsh'
    '6'='@qwen-code/qwen-code'
    '7'='@github/copilot'
    '8'='@google/gemini-cli'
    'A'='cline'
    'D'='openclaw'
    'F'=@('@earendil-works/pi-coding-agent','@mariozechner/pi-coding-agent')
}
$feeds=@{
    '5'="$kimiBase/latest"
    '9'='https://cursor.com/install'
    'B'='https://api.github.com/repos/aaif-goose/goose/releases/latest'
    'C'="https://antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/$agyPlatform.json"
    'E'='https://api.github.com/repos/NousResearch/hermes-agent/releases/latest'
    'G'='https://pypi.org/pypi/aider-chat/json'
}

# No shell expansion. Only fixed options, validated versions and known package names reach installers.
function Invoke-CliProcess([string]$File,[string]$Arguments,[int]$Seconds=6) {
    $p=New-Object Diagnostics.Process
    $p.StartInfo.FileName=$File
    $p.StartInfo.Arguments=$Arguments
    $p.StartInfo.UseShellExecute=$false
    $p.StartInfo.CreateNoWindow=$true
    $p.StartInfo.WorkingDirectory=$env:USERPROFILE
    $p.StartInfo.RedirectStandardInput=$true
    $p.StartInfo.RedirectStandardOutput=$true
    $p.StartInfo.RedirectStandardError=$true
    $p.StartInfo.StandardOutputEncoding=[Text.Encoding]::UTF8
    $p.StartInfo.EnvironmentVariables['NO_COLOR']='1'
    $p.StartInfo.EnvironmentVariables['npm_config_update_notifier']='false'
    try {
        [void]$p.Start()
        $p.StandardInput.Close()
        $stdout=$p.StandardOutput.ReadToEndAsync()
        $stderr=$p.StandardError.ReadToEndAsync()
        if(!$p.WaitForExit(1000*$Seconds)) {
            & "$env:SystemRoot\System32\taskkill.exe" /PID $p.Id /T /F *> $null
            throw '操作超时'
        }
        if($p.ExitCode -ne 0){throw "命令失败 ($($p.ExitCode))"}
        if(!$stdout.Wait(1000) -or !$stderr.Wait(1000)){throw '读取结果超时'}
        return $stdout.Result.Trim()
    } finally { $p.Dispose() }
}

function Find-CliPath([string]$Name) {
    (Get-Command $Name -CommandType Application -All -ErrorAction SilentlyContinue |
        Where-Object {$_.Extension -in '.exe','.cmd','.bat'} | Select-Object -First 1).Source
}

function Get-NpmRoot {
    if(!$node -or !(Test-Path -LiteralPath $npmCli -PathType Leaf)){return}
    Invoke-CliProcess $node ('"'+$npmCli+'" root --global')
}

function Get-NpmInstall($Row) {
    if(!$npmRoot -or $Row.Path -ne (Join-Path (Split-Path $npmRoot) ($Row.Command+'.cmd'))){return}
    $shim=[IO.File]::ReadAllText($Row.Path)
    foreach($id in $packages[$Row.Key]){
        $dir=Join-Path $npmRoot $id
        $json=Join-Path $dir 'package.json'
        if(!(Test-Path -LiteralPath $json -PathType Leaf)){continue}
        if((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint){continue}
        $meta=[IO.File]::ReadAllText($json) | ConvertFrom-Json
        if($meta.name -cne $id){continue}
        $bin=if($meta.bin -is [string]){$meta.bin}else{$meta.bin.($Row.Command)}
        if(!$bin -or $bin -notmatch '^[\w./-]+$' -or $bin.Contains('..')){continue}
        $entry=[IO.Path]::GetFullPath((Join-Path $dir $bin))
        if(!(Test-Path -LiteralPath $entry -PathType Leaf)){continue}
        $relative=$entry.Substring((Split-Path $npmRoot).Length)
        if(!$shim.Replace('/','\').Contains('%dp0%'+$relative)){continue}
        $Row.Source='npm'
        $Row.Package=$id
        $Row.Current=$meta.version
        $Row.Method='npm'
        return
    }
}

function Get-UvInstall($Row) {
    if(!$uv){return}
    $list=Invoke-CliProcess $uv 'tool list --show-paths'
    $path=[regex]::Escape($Row.Path)
    if($list -match "(?m)^aider-chat v([^\s]+) [^\r\n]*\r?\n(?:- [^\r\n]*\r?\n)*?- aider \($path\)\r?$"){
        $Row.Current=$Matches[1]
        $Row.Source='uv'
        $Row.Method='uv'
    }
}

function Get-LocalInstall($Row) {
    if($packages.ContainsKey($Row.Key)){
        Get-NpmInstall $Row
        if($Row.Method){return}
    }
    $dir=Split-Path $Row.Path
    $file=Get-Item -LiteralPath $Row.Path
    if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){return}
    $version=$file.VersionInfo
    switch($Row.Key){
        '5' {
            if($Row.Path -eq "$env:USERPROFILE\.kimi-code\bin\kimi.exe" -and $version.FileDescription -match 'Node\.js|Kimi'){
                $Row.Source='Kimi'
                $Row.Current=(Invoke-CliProcess $Row.Path '--version') -replace '^v(?=\d)',''
                $Row.Method='kimi'
            }
        }
        '9' {
            if($dir -in "$env:LOCALAPPDATA\cursor-agent","$env:USERPROFILE\.local\bin" -and $Row.Path.EndsWith('.cmd')){
                $shim=[IO.File]::ReadAllText($Row.Path)
                if($shim -match 'cursor-agent[\\/]versions[\\/](\d{4}\.\d{2}\.\d{2}-[a-f0-9]{7,40})'){
                    $Row.Current=$Matches[1]
                    $Row.Source='Cursor'
                }
            }
        }
        'B' {
            if($Row.Path -eq "$env:USERPROFILE\.local\bin\goose.exe"){
                $v=Invoke-CliProcess $Row.Path '--version'
                if($v -match '^goose\s+v?([0-9.]+)$'){
                    $Row.Source='Goose'
                    $Row.Current=$Matches[1]
                    $Row.Method='goose'
                }
            }
        }
        'C' {
            if($Row.Path -eq "$env:LOCALAPPDATA\agy\bin\agy.exe"){
                $Row.Source='Google'
                $Row.Current=(Invoke-CliProcess $Row.Path '--version') -replace '^(agy\s+)?v?(?=\d)',''
                $Row.Method='agy'
            }
        }
        'E' {
            $stamp=Join-Path (Split-Path $dir) 'hermes-agent\install-stamp.json'
            if(Test-Path -LiteralPath $stamp -PathType Leaf){
                $info=[IO.File]::ReadAllText($stamp) | ConvertFrom-Json
                $Row.Source='Hermes'
                $Row.Current=$info.displayVersion
                if(!$Row.Current){$Row.Current=$info.baseVersion}
                if($info.branch -or $info.dirty -or $Row.Current -like 'git.*'){$Row.Source='Git'}
            }
        }
        'G' {Get-UvInstall $Row}
    }
    if(!$Row.Current -and $version.ProductVersion -and $version.ProductName -match [regex]::Escape($Row.Command)){
        $Row.Current=$version.ProductVersion
        $Row.Source='EXE'
    }
}

function Get-KimiArtifact([string]$Version) {
    if($Version -notmatch $stable){throw '版本无效'}
    $json=$client.GetStringAsync("$kimiBase/binaries/$Version/manifest.json").GetAwaiter().GetResult() | ConvertFrom-Json
    $item=$json.platforms.$kimiPlatform
    if($json.version -ne $Version -or $item.filename -ne "kimi-code-$kimiPlatform.exe" -or $item.checksum -notmatch '^[a-f0-9]{64}$'){
        throw '清单无效'
    }
    return @{Url="$kimiBase/binaries/$Version/$($item.filename)";Hash=$item.checksum;Algorithm='SHA256'}
}

function Get-RemoteVersion($Row,[string]$Body) {
    if($Row.Key -eq '5'){return $Body.Trim()}
    if($Row.Key -eq '9'){
        if($Body -match 'https://downloads\.cursor\.com/lab/(\d{4}\.\d{2}\.\d{2}-[a-f0-9]{7,40})/'){return $Matches[1]}
        throw '发布信息无效'
    }
    $data=$Body | ConvertFrom-Json
    if($Row.Package){
        if($data.name -cne $Row.Package -or $data.deprecated){throw '发布包无效'}
        return $data.version
    }
    switch($Row.Key){
        'G' {if($data.info.name -eq 'aider-chat' -and !$data.info.yanked){return $data.info.version}}
        'C' {
            if($data.url -match '^https://storage\.googleapis\.com/antigravity-public/antigravity-cli/[\w./-]+$' -and $data.sha512 -match '^[a-f0-9]{128}$'){
                $Row.Artifact=@{Url=$data.url;Hash=$data.sha512;Algorithm='SHA512'}
                return $data.version
            }
        }
        default {if(!$data.prerelease -and !$data.draft){return $data.tag_name -replace '^v',''}}
    }
    throw '发布信息无效'
}

function Get-CliInventory {
    $rows=foreach($line in [IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'staff.txt'))){
        if(!$line.StartsWith('@|')){continue}
        $fields=$line.Split('|')
        $key=$fields[1]
        $row=[pscustomobject]@{
            Key=$key; Name=$fields[2]; Command=''; Path=''; Current=''; Latest=''; Source='-'
            Package=''; Method=''; State='未安装'; Ready=$false; Request=$null; Artifact=$null
        }
        foreach($cmd in $fields[4].Split(' ')){
            if($cmd -notmatch '^[a-z][a-z0-9-]*$'){continue}
            $path=Find-CliPath $cmd
            if($path){$row.Command=$cmd; $row.Path=$path; break}
        }
        if($row.Path){
            try {
                Get-LocalInstall $row
                if($row.Current -notmatch '^[a-z0-9._+-]{1,48}$'){$row.Current=''}
                $row.Current=$row.Current -replace '^v(?=\d)',''
                $row.State='来源待核实'
            } catch {
                $row.Method=''
                $row.State='本机检查失败'
            }
            $url=$feeds[$key]
            if($packages.ContainsKey($key)){
                if(!$row.Package){$row.Package=@($packages[$key])[0]}
                $url='https://registry.npmjs.org/'+$row.Package.Replace('/','%2f')+'/latest'
            }
            if($url){$row.Request=$client.GetStringAsync($url)}
        }
        $row
    }

    # Start lookups together. A single unavailable feed must not hide other results.
    foreach($row in $rows){
        if(!$row.Request){continue}
        try {
            $latest=Get-RemoteVersion $row $row.Request.GetAwaiter().GetResult()
            if($row.Key -eq '9'){
                $row.Latest=$latest
                if($row.Current){$row.State=if($latest -eq $row.Current){'已是最新'}else{'手动核对'}}
                continue
            }
            if($latest -is [string] -and $latest -match '^\d+\.\d+\.\d+-[a-z0-9.-]{1,24}$'){
                $row.Latest=$latest
                $row.State='预览版，跳过'
                continue
            }
            if($latest -isnot [string] -or $latest -notmatch $stable){throw '版本无效'}
            $row.Latest=$latest
            if($row.Source -eq 'Git'){$row.State='开发分支'; continue}
            if(!$row.Current){continue}
            if($row.Current -notmatch $stable){$row.State='手动核对';continue}
            $order=([version]$row.Current).CompareTo([version]$latest)
            if($order -eq 0){$row.State='已是最新';continue}
            if($order -gt 0){$row.State='本机较新';continue}
            if(!$row.Method){$row.State='手动更新';continue}
            if($row.Method -eq 'kimi'){
                $old=Get-KimiArtifact $row.Current
                if((Get-FileHash -LiteralPath $row.Path).Hash -ne $old.Hash){$row.State='文件不匹配';continue}
                $row.Artifact=Get-KimiArtifact $row.Latest
            }
            if($row.Artifact){$row.Artifact.Original=(Get-FileHash -LiteralPath $row.Path).Hash}
            $row.Ready=$true
            $row.State='可更新'
        } catch {
            $row.State=if($row.Latest){'校验失败'}else{'查询失败'}
        }
    }
    return $rows
}

function Install-VerifiedBinary($Row) {
    $asset=$Row.Artifact
    $temp=$Row.Path+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
    $backup=$Row.Path+'.'+$Row.Current+'.bak'
    if(Test-Path -LiteralPath $backup){throw '备份已存在'}
    $download=New-Object Net.Http.HttpClient
    $download.Timeout=[TimeSpan]::FromSeconds(120)
    $download.MaxResponseContentBufferSize=256MB
    try {
        $stream=[IO.File]::Open($temp,'CreateNew','Write','None')
        try {
            $reply=$download.GetAsync($asset.Url).GetAwaiter().GetResult()
            try {
                [void]$reply.EnsureSuccessStatusCode()
                [void]$reply.Content.CopyToAsync($stream).GetAwaiter().GetResult()
            } finally {$reply.Dispose()}
        } finally {$stream.Dispose()}
        if((Get-FileHash -LiteralPath $temp -Algorithm $asset.Algorithm).Hash -ne $asset.Hash){throw '校验失败'}
        if((Get-FileHash -LiteralPath $Row.Path).Hash -ne $asset.Original){throw '本机文件已变更'}
        [IO.File]::Replace($temp,$Row.Path,$backup)
    } finally {
        $download.Dispose()
        if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}
    }
}

function Install-CliUpdate($Row) {
    if(!$Row.Ready -or $Row.Latest -notmatch $stable -or [version]$Row.Latest -le [version]$Row.Current){throw '不符合更新条件'}
    if((Find-CliPath $Row.Command) -ne $Row.Path){throw '入口已变更'}
    $probe=$Row.PSObject.Copy()
    $probe.Current=$probe.Method=$probe.Package=''
    Get-LocalInstall $probe
    if($probe.Current -ne $Row.Current -or $probe.Method -ne $Row.Method -or $probe.Package -ne $Row.Package){throw '安装信息已变更'}
    switch($Row.Method){
        'npm' {
            if((Get-NpmRoot) -ne $npmRoot){throw '安装目录已变更'}
            $argsLine='"'+$npmCli+'" install --global '+$Row.Package+'@'+$Row.Latest+' --no-audit --no-fund --fetch-retries=0 --fetch-timeout=30000'
            [void](Invoke-CliProcess $node $argsLine 180)
        }
        'uv' {[void](Invoke-CliProcess $uv ('tool upgrade aider-chat=='+$Row.Latest) 180)}
        'goose' {[void](Invoke-CliProcess $Row.Path 'update' 180)}
        'kimi' {Install-VerifiedBinary $Row}
        'agy' {Install-VerifiedBinary $Row}
        default {throw '不支持的渠道'}
    }
    $probe.Current=''
    Get-LocalInstall $probe
    if($probe.Current -ne $Row.Latest){throw '更新后版本不符'}
}

function Write-CliReport($Rows) {
    $wide=[Console]::IsOutputRedirected -or [Console]::WindowWidth -ge 78
    $installed=@($Rows | Where-Object Path)
    $pending=@($Rows | Where-Object Ready)
    Write-Host ([Coco.L]::Pick(' COCO   CLI 版本检查    已发现 {0}/{1}   可更新 {2}',' COCO   CLI versions    Found {0}/{1}   Updates {2}') -f $installed.Count,$Rows.Count,$pending.Count)
    if($wide){Write-Host ([Coco.L]::Pick('    工具                本机版本             最新发布             来源      状态','    Tool                Installed            Latest               Source    Status')) -ForegroundColor DarkGray}
    foreach($r in $installed){
        $local=if($r.Current){$r.Current}else{'?'}
        $remote=if($r.Latest){$r.Latest}else{'?'}
        $color=if($r.Ready){'Yellow'}elseif($r.State -eq '已是最新'){'Gray'}else{'Cyan'}
        if($wide){
            Write-Host (' {0}  {1,-18}  {2,-19}  {3,-19}  {4,-8}  {5}' -f $r.Key,$r.Name,$local,$remote,$r.Source,([Coco.L]::T($r.State))) -ForegroundColor $color
        } else {
            Write-Host (" $($r.Name)  $($r.Source)  $([Coco.L]::T($r.State))"+[Environment]::NewLine+" $local -> $remote") -ForegroundColor $color
        }
    }
    if($installed.Count -lt $Rows.Count){
        $missing=@($Rows | Where-Object {!$_.Path} | ForEach-Object {$_.Name})
        if($Mode -eq 'Check'){Write-Host ([Coco.L]::Pick(' 未发现，跳过  ',' Skipped (missing)  ')+($missing -join ' / ')) -ForegroundColor DarkGray}
        else {Write-Host ([Coco.L]::Pick(' 已跳过 {0} 个未发现的工具',' Skipped {0} missing tools') -f $missing.Count) -ForegroundColor DarkGray}
    }
}

function Show-CliUpdates {
    if($Mode -in 'Startup','Review'){Write-Host ([Coco.L]::Pick(' COCO   正在检查已安装的 CLI…',' COCO   Checking installed tools…')) -ForegroundColor Gray}
    $rows=Get-CliInventory
    if($Mode -eq 'Inventory'){
        $view=@($rows | Select-Object Key,Name,Current,Latest,Source,State,Ready)
        [Console]::WriteLine((ConvertTo-Json -InputObject $view -Compress))
        return
    }
    $pending=@($rows | Where-Object Ready)
    if($Mode -eq 'Check' -or [Console]::IsInputRedirected){Write-CliReport $rows;return}
    if($Mode -eq 'Startup' -and !$pending.Count -and !($rows | Where-Object {$_.Path -and $_.State -ne '已是最新'})){return}
    [Console]::Clear()
    Write-CliReport $rows
    if($pending.Count){
        if($Mode -eq 'Startup'){
            Write-Host ([Coco.L]::Pick(' U 批量更新    其他键进入图鉴',' U Review updates    Any other key opens the gallery'))
            if([Console]::ReadKey($true).Key -ne 'U'){return}
        }
        Write-Host ([Coco.L]::Pick(' 将更新  ',' Pending updates  ')+(($pending | ForEach-Object {$_.Name+' '+$_.Latest}) -join ' / ')) -ForegroundColor Yellow
        Write-Host ([Coco.L]::Pick(' 请先退出相关工具。按 Y 确认更新，其他键取消。',' Close the tools first. Press Y to install. Any other key cancels.'))
        if([Console]::ReadKey($true).Key -ne 'Y'){return}
        $lock=New-Object Threading.Mutex($false,'Local\COCO.CliUpdates')
        try {
            try {$held=$lock.WaitOne(0)} catch [Threading.AbandonedMutexException] {$held=$true}
            if(!$held){Write-Host ([Coco.L]::Pick(' 已有更新正在进行。',' Another update is running.'))}
            else {
                foreach($row in $pending){
                    Write-Host (" $($row.Name)  $($row.Current) -> $($row.Latest)  ") -NoNewline
                    try {Install-CliUpdate $row;Write-Host ([Coco.L]::Pick('完成，已核对版本','Updated and verified')) -ForegroundColor Green}
                    catch {
                        $reason=if($_.Exception -is [System.Management.Automation.RuntimeException]){[Coco.L]::T($_.Exception.Message)}else{[Coco.L]::Pick('请检查网络、文件占用和安装权限','Check network access, file locks and install permissions.')}
                        Write-Host ([Coco.L]::T('失败')+'  '+$reason) -ForegroundColor Red
                    }
                }
            }
        } finally {
            if($held){$lock.ReleaseMutex()}
            $lock.Dispose()
        }
    }
    Write-Host ([Coco.L]::Pick(' 按任意键返回 COCO',' Press any key to return to COCO'))
    [void][Console]::ReadKey($true)
}

$node=Find-CliPath 'node.exe'
$uv=Find-CliPath 'uv.exe'
$npmCli=if($node){Join-Path (Split-Path $node) 'node_modules\npm\bin\npm-cli.js'}
try {$npmRoot=Get-NpmRoot} catch {$npmRoot=$null; if($Mode -ne 'Inventory'){Write-Warning ([Coco.L]::Pick('无法核对 npm 全局目录，跳过 npm 更新。','Could not verify the global npm folder. Skipping npm updates.'))}}
$client=New-Object Net.Http.HttpClient
$client.DefaultRequestHeaders.UserAgent.ParseAdd('COCO-CLI/1.0')
$client.Timeout=[TimeSpan]::FromSeconds(8)
$client.MaxResponseContentBufferSize=4MB
try {Show-CliUpdates} finally {$client.Dispose()}

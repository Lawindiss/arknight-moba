@echo off
setlocal
chcp 65001 >nul
title AM-Unity - SakuraFrp
set "AM_ROOM_SCRIPT=%~f0"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -Command "$s=[IO.File]::ReadAllText($env:AM_ROOM_SCRIPT); & ([ScriptBlock]::Create($s.Substring($s.IndexOf('# BEGIN AM-ROOM' + ' SCRIPT'))))"
set "result=%errorlevel%"
if not "%result%"=="0" pause
exit /b %result%
# BEGIN AM-ROOM SCRIPT
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$root=Join-Path $env:LOCALAPPDATA 'AMUnity\RoomRelay'
$launcher=Join-Path $env:ProgramData 'SakuraFrpService\config.json'
$official='https://nya.globalslb.net/natfrp/client/frpc/0.51.0-sakura-15.1/frpc_windows_amd64.exe'
$digest='64234A5178AF28DF1A91D416D5CD26012447EB74D0856D06FEBFB1C8606B0B5F'

function Stop-RoomScript([string]$reason) {
    $script:roomFailure=$reason
    throw [InvalidOperationException]::new($reason)
}
function Request-Sakura([string]$path,$fields=$null) {
    $params=@{Uri="https://api.natfrp.com/v4/$path"; Headers=@{Authorization="Bearer $token"}
              MaximumRedirection=0;TimeoutSec=12;UseBasicParsing=$true}
    if($null -ne $fields){$params.Method='Post';$params.Body=$fields}
    try { Invoke-RestMethod @params }
    catch {
        $status=[int]$_.Exception.Response.StatusCode
        Stop-RoomScript "樱花接口 $path 请求失败 ($status)。请检查网络、登录、实名、可用名额和隧道锁定状态。"
    }
}
function Get-RoomTunnels {
    $rows=Request-Sakura 'tunnels'
    foreach($item in $rows){if($null -ne $item.id){$item}}
}
function Get-RoomClient {
    $exe=Join-Path $root 'frpc.exe'
    if(!(Test-Path -LiteralPath $exe)){
        [void][IO.Directory]::CreateDirectory($root)
        $tmp=Join-Path $root ([IO.Path]::GetRandomFileName())
        Write-Host '首次使用，正在下载并校验樱花官方客户端…'
        try {
            Invoke-WebRequest -UseBasicParsing -Uri $official -TimeoutSec 90 -OutFile $tmp
            if((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $digest){
                Stop-RoomScript '客户端下载校验失败，已取消启动。'
            }
            [IO.File]::Move($tmp,$exe)
        } finally { if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp -Force} }
    }
    if((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $digest){
        Stop-RoomScript '本地 frpc 校验失败。请检查 AMUnity 的 RoomRelay 目录。'
    }
    return $exe
}
function Get-RoomListener {
    # Only LAN rooms bind TCP on all IPv4 interfaces. Public rooms use loopback.
    $games=@(Get-Process -Name AshLAN -ErrorAction SilentlyContinue)
    if(!$games.Count){return}
    $found=@(foreach($line in (& "$env:SystemRoot\System32\netstat.exe" -ano -p TCP)){
        if($line -match '^\s*TCP\s+0\.0\.0\.0:(\d+)\s+0\.0\.0\.0:0\s+\S+\s+(\d+)\s*$'){
            $port=[int]$Matches[1]
            $ownerId=[int]$Matches[2]
            if($port -ne 48787 -and $port -lt 49152){continue}
            foreach($game in $games){
                if($ownerId -eq $game.Id -and $game.Path -and
                   (Test-Path -LiteralPath (Join-Path (Split-Path -Parent $game.Path) 'AshLAN_Data\globalgamemanagers'))){
                    [pscustomobject]@{Port=$port;Owner=$ownerId}
                }
            }
        }
    })
    if($found.Count -gt 1){Stop-RoomScript '检测到多个游戏监听端口，请只保留一个局域网房间。'}
    if($found.Count -eq 1){return $found[0]}
}
function Assert-RoomOpen {
    $now=Get-RoomListener
    if(!$now -or $now.Owner -ne $room.Owner -or $now.Port -ne $room.Port){
        Stop-RoomScript '游戏房间已关闭或切换，穿透已取消。'
    }
}
function Get-GameTunnel {
    $list=@(Get-RoomTunnels)
    $match=@($list | Where-Object {$_.name -eq 'AshLAN'})
    if($match.Count -gt 1){Stop-RoomScript '有多条 AshLAN 隧道，无法安全选择，请只保留一条使用此名称。'}
    $nodes=Request-Sakura 'nodes'
    if(!$match.Count){
        $choice=$nodes.PSObject.Properties | Where-Object {
            $_.Name -match '^\d+$' -and $_.Value.vip -eq 0 -and
            ($_.Value.flag -band 2060) -eq 2060 -and ($_.Value.flag -band 1856) -eq 0
        } | Select-Object -First 1
        if(!$choice){Stop-RoomScript '当前没有可新建的国内免费游戏节点，请稍后再试。'}
        Write-Host "账号没有 AshLAN 隧道。可在 $($choice.Value.name) 新建一条免费 TCP 隧道，占用 1 个名额。"
        if((Read-Host '输入 Y 同意新建，其他键取消') -ne 'Y'){return}
        Assert-RoomOpen
        $created=Request-Sakura 'tunnels' @{name='AshLAN';type='tcp';node=$choice.Name;local_ip='127.0.0.1';local_port=$room.Port}
        if(!$created.id){Stop-RoomScript '未获得新隧道编号，请检查樱花面板。'}
        $match=@(Get-RoomTunnels | Where-Object {$_.id -eq $created.id})
    }
    $t=$match[0]
    if(!$t -or $t.name -ne 'AshLAN' -or $t.type -ne 'tcp' -or $t.status -ne 0){
        Stop-RoomScript '需要一条状态正常、名称为 AshLAN 的 TCP 隧道。'
    }
    if($t.online){Stop-RoomScript 'AshLAN 已在线。请先在樱花启动器停止它，尤其不要转发 System 的 139、445 端口。'}
    if(![string]::IsNullOrWhiteSpace($t.extra)){Stop-RoomScript 'AshLAN 有自定义参数，请确认是专用的普通 TCP 隧道并清空额外参数。'}
    $node=$nodes.([string]$t.node)
    if(!$node -or $node.vip -ne 0 -or ($node.flag -band 512) -or ($node.flag -band 256)){
        Stop-RoomScript '请选用在线、无需额外访问认证的免费节点。'
    }
    if(!($node.flag -band 2048)){Write-Host '此节点仅用于熟人联机，请勿公开招募或发布地址。' -ForegroundColor Yellow}
    if($t.local_ip -ne '127.0.0.1' -or [int]$t.local_port -ne $room.Port){
        Write-Host "现有 AshLAN 目标端口 $($t.local_port) 与本局不匹配。只修改这条离线隧道的本地目标为 127.0.0.1:$($room.Port)，设置会保留。"
        if((Read-Host '输入 Y 确认修改，其他键取消') -ne 'Y'){return}
        Assert-RoomOpen
        $null=Request-Sakura 'tunnel/edit' @{id=$t.id;local_ip='127.0.0.1';local_port=$room.Port}
    }
    $confirmed=Get-RoomTunnels | Where-Object {$_.id -eq $t.id}
    if(!$confirmed -or $confirmed.name -ne 'AshLAN' -or $confirmed.type -ne 'tcp' -or
       $confirmed.status -ne 0 -or $confirmed.online -or $confirmed.node -ne $t.node -or
       $confirmed.local_ip -ne '127.0.0.1' -or [int]$confirmed.local_port -ne $room.Port -or
       ![string]::IsNullOrWhiteSpace($confirmed.extra) -or $node.host -notmatch '^[a-z0-9.-]+$' -or
       $confirmed.remote -notmatch '^\d{1,5}$' -or [int]$confirmed.remote -lt 1 -or [int]$confirmed.remote -gt 65535){
        Stop-RoomScript '隧道目标未通过核对，未启动。请确认隧道已离线且本地目标是本局游戏端口。'
    }
    [pscustomobject]@{Id=[int]$confirmed.id;Address="$($node.host):$($confirmed.remote)"}
}
function Start-GuestAddressMode {
    $running=Get-RoomTunnels | Where-Object {$_.name -eq 'AshLAN' -and $_.online}
    if($running){
        Stop-RoomScript 'AshLAN 已在线。请先在樱花中停止该隧道并关闭它的自启动，再运行脚本。不要把 System 的 139 或 445 端口开放到公网。'
    }
    Write-Host '【异地房主】请在游戏里选「联机大厅 → 局域网 → 创建房间」。' -ForegroundColor Cyan
    Write-Host '如果已在公网房间，请先退房。脚本会把局域网房间转到公网，好友可以用不同网络。'
    Write-Host '地址相当于邀请凭证，仅分享给信任的朋友。请保持本窗口开启。'
    $timer=[Diagnostics.Stopwatch]::StartNew()
    do {
        $room=Get-RoomListener
        if($room){break}
        if($timer.Elapsed.TotalMinutes -ge 10){Stop-RoomScript '没有检测到 AshLAN 局域网房间，请先建房再运行。'}
        Start-Sleep -Seconds 1
    } while($true)
    Write-Host "已识别 AshLAN 游戏端口 $($room.Port)。"
    $exe=Get-RoomClient
    $route=Get-GameTunnel
    if(!$route){return}
    Assert-RoomOpen
    $info=[Diagnostics.ProcessStartInfo]::new($exe,"-n --disable_log_color --natfrp_tls --watch $PID")
    $info.WorkingDirectory=$root
    $info.UseShellExecute=$false
    $info.CreateNoWindow=$true
    $info.RedirectStandardInput=$true
    $info.RedirectStandardOutput=$true
    $info.RedirectStandardError=$true
    $info.EnvironmentVariables['NATFRP_TARGET']=[string]$route.Id
    $info.EnvironmentVariables['NATFRP_TOKEN']=$token
    $client=[Diagnostics.Process]::Start($info)
    try {
        $client.BeginOutputReadLine()
        $client.BeginErrorReadLine()
        Write-Host '正在等待樱花确认隧道在线…'
        $ready=$false
        for($i=0;$i -lt 10;$i++){
            if($client.WaitForExit(1600)){break}
            Assert-RoomOpen
            $current=Get-RoomTunnels | Where-Object {$_.id -eq $route.Id}
            if($current.online -and !$client.HasExited){
                if($current.local_ip -ne '127.0.0.1' -or $current.local_port -ne $room.Port){break}
                $ready=$true
                break
            }
        }
        if(!$ready){Stop-RoomScript '未确认隧道上线，已停止。请检查樱花登录、流量、节点和隧道占用情况。'}
        Write-Host '樱花已显示在线。好友用同版游戏进入「局域网」，粘贴下方完整地址加入。' -ForegroundColor Green
        Write-Host $route.Address -ForegroundColor Cyan
        try { Set-Clipboard -Value $route.Address; Write-Host '地址已复制到剪贴板。' } catch { Write-Host '请手动复制上方地址。' }
        Write-Host '关房后自动停止穿透。对局期间请勿关闭此窗口。'
        while(!$client.WaitForExit(1500)){
            $live=Get-RoomListener
            if(!$live -or $live.Owner -ne $room.Owner -or $live.Port -ne $room.Port){return}
        }
        Stop-RoomScript '穿透客户端已退出，请核对樱花流量和节点状态。'
    } finally {
        if(!$client.HasExited){$client.Kill();[void]$client.WaitForExit(2000)}
        $client.Dispose()
    }
}
function Start-RoomScript {
    Write-Host '灰烬交汇 | 房主一键穿透（只需房主运行）' -ForegroundColor Cyan
    $beside=Join-Path (Split-Path -Parent $env:AM_ROOM_SCRIPT) 'AshLAN.exe'
    if(!(Get-Process -Name AshLAN -ErrorAction SilentlyContinue) -and (Test-Path -LiteralPath $beside) -and
       (Test-Path -LiteralPath (Join-Path (Split-Path -Parent $beside) 'AshLAN_Data\globalgamemanagers'))){
        Start-Process -FilePath $beside -WorkingDirectory (Split-Path -Parent $beside)
    }
    $token=$null
    if(Test-Path -LiteralPath $launcher){
        try {$token=([IO.File]::ReadAllText($launcher) | ConvertFrom-Json).token} catch {}
    }
    if([string]::IsNullOrWhiteSpace($token)){
        Write-Host '未找到本机樱花登录。请先安装樱花启动器并登录自己的账号，再双击此脚本。' -ForegroundColor Yellow
        Write-Host '不用樱花也可直接在游戏内选「公网房间」，关闭「国内中继」后创建普通房间。'
        [void](Read-Host '按回车关闭')
        return
    }
    $helper=Join-Path $root 'SakuraRoomHost.exe'
    $idPath=Join-Path $root 'am-tunnel.id'
    if((Test-Path -LiteralPath $helper) -and (Test-Path -LiteralPath $idPath)){
        $id=[IO.File]::ReadAllText($idPath).Trim()
        $homeRoute=Get-RoomTunnels | Where-Object { $_.id -eq $id -and $_.name -eq 'AMUnityRoom' }
        if($homeRoute){
            $portPath=Join-Path $root 'am-relay.port'
            $port=if(Test-Path -LiteralPath $portPath){[int][IO.File]::ReadAllText($portPath)}else{48838}
            if($homeRoute.type -ne 'tcp' -or $homeRoute.local_ip -ne '127.0.0.1' -or $homeRoute.local_port -ne $port -or $port -lt 1024){
                Stop-RoomScript '原房主专用隧道与本机配置不一致，请检查 AMUnityRoom 的本地端口。'
            }
            if($homeRoute.online){Stop-RoomScript 'AMUnityRoom 已在线，请勿重复启动。如果是樱花启动器手动开的，请先在那里停止。'}
            Write-Host '【原房主】使用原有国内房号模式，若已在普通房间请先退出。'
            & $helper --standby
            if($LASTEXITCODE -ne 0){Stop-RoomScript '国内房间未开启，请查看上方提示。'}
            return
        }
    }
    Start-GuestAddressMode
}
$gate=[Threading.Mutex]::new($false,'Local\AMUnity.RoomScript')
$locked=$false
$code=0
try {
    try {$locked=$gate.WaitOne(0)} catch [Threading.AbandonedMutexException] {$locked=$true}
    if(!$locked){Stop-RoomScript '已有一键穿透窗口在运行，请回到原窗口。'}
    Start-RoomScript
} catch {
    if($script:roomFailure){
        Write-Host $script:roomFailure -ForegroundColor Yellow
    } else {
        Write-Host "未能启动。请检查网络、樱花启动器和游戏目录。位置 $($_.InvocationInfo.ScriptLineNumber)，类型 $($_.Exception.GetType().Name)。" -ForegroundColor Yellow
    }
    $code=1
} finally {
    if($locked){$gate.ReleaseMutex()}
    $gate.Dispose()
}
exit $code

# Run on the Windows host only. This installer never requests a login token.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidateRange(1,2147483647)][int]$TunnelId,
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-z0-9.-]+$')][string]$NodeHost,
    [Parameter(Mandatory=$true)][ValidateRange(1024,65535)][int]$RemotePort,
    [ValidateRange(1024,65535)][int]$LocalPort=8838
)
$ErrorActionPreference='Stop'
if([Uri]::CheckHostName($NodeHost) -ne 'Dns'){throw 'Use the hostname assigned to the game node.'}
if(Get-Process -Name SakuraRoomHost -ErrorAction SilentlyContinue){throw 'Close your domestic room first.'}
$probe=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,$LocalPort)
try {
    $probe.Server.ExclusiveAddressUse=$true
    $probe.Start(1)
} catch {
    throw "Cannot listen on 127.0.0.1:$LocalPort. Check Windows excluded TCP ports or another running room."
} finally { $probe.Stop() }
$base=Join-Path $env:LOCALAPPDATA 'AMUnity\RoomRelay'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$exe=Join-Path $base 'frpc.exe'
$expected='64234A5178AF28DF1A91D416D5CD26012447EB74D0856D06FEBFB1C8606B0B5F'
New-Item -ItemType Directory -Force -Path $base | Out-Null
if(!(Test-Path -LiteralPath $exe) -or (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $expected) {
    $download=Join-Path $base 'frpc.download'
    Invoke-WebRequest -UseBasicParsing -Uri 'https://nya.globalslb.net/natfrp/client/frpc/0.51.0-sakura-15.1/frpc_windows_amd64.exe' -OutFile $download
    if((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $expected){throw 'Wrong client hash.'}
    Move-Item -LiteralPath $download -Destination $exe -Force
}
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /codepage:65001 /target:exe /r:System.Web.Extensions.dll "/out:$base\SakuraRoomHost.exe" (Join-Path $PSScriptRoot 'SakuraRoomHost.cs')
if($LASTEXITCODE -ne 0){throw 'Could not compile relay helper.'}
[IO.File]::WriteAllText((Join-Path $base 'am-tunnel.id'),$TunnelId.ToString())
[IO.File]::WriteAllText((Join-Path $base 'am-relay.port'),$LocalPort.ToString(),[Text.Encoding]::ASCII)
[IO.File]::WriteAllText((Join-Path $root 'unity\Assets\Resources\AMRelay.txt'),$NodeHost+':'+$RemotePort.ToString()+[Environment]::NewLine,[Text.Encoding]::ASCII)
Write-Output 'Host configured. Rebuild both players if the relay endpoint changed.'

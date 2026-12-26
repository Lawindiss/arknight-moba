# 国内房间的电脑端配置

本机已完成配置。确认电脑和安卓都使用同一批打包的客户端。登录后选择「公网联机」，在房主电脑勾选「国内建房」，点击「创建国内房间」。看到以 9 开头的 8 位号码才表示经节点回连校验通过。客机直接输入该号码加入。

双方仍可独立决定是否启用 UDP 直连。若网络延迟已经很低，可以只走国内中继。双方开启后，中继仍负责可靠兜底，会继续产生流量。游戏状态栏显示实测延迟较低的通道。请只向好友发放号码，游戏流量没有端到端加密。

## 运行方式

- 使用 [SakuraFrp](https://www.natfrp.com/) 已有账号名下的一条免费 TCP 游戏隧道，名称为 `AMUnityRoom`。本地目标是 `127.0.0.1` 的 TCP 48838 端口。公网地址不包含账号密钥。
- 仅房主使用本机的 `%LOCALAPPDATA%\AMUnity\RoomRelay\SakuraRoomHost.exe`。房间打开时该程序读取本机官方启动器配置，把访问密钥和专用隧道 ID 通过[官方客户端的环境变量](https://doc.natfrp.com/frpc/manual)传给校验过的 frpc。启动器不打印密钥，不写出登录配置。游戏进程不读取访问密钥。
- 同一条隧道只能由一个 frpc 进程使用。不要在官方启动器中再为这条隧道打开自启动。房间关闭或游戏进程退出后，辅助程序会结束自己启动的 frpc。此时面板显示离线正常，隧道仍然占一个免费名额。
- 免费账户的实际剩余流量、实名和节点限制以[管理面板](https://www.natfrp.com/)为准。用完后可取消「国内建房」改用普通公网房。无需删除隧道。若主动删除或更换节点，旧包使用的地址可能失效，请更新配置并重新打包。

## 更换房主电脑或重新构建

仅房主需要安装 Windows x64 辅助程序及同一账号的 SakuraFrp 官方启动器。首次配置后检查官方启动器能正常登录。账号须有可用的游戏 TCP 隧道，并已完成节点要求的认证。不要把密钥发给好友或作为参数传入。

在仓库根目录执行以下 PowerShell 命令，输入管理面板显示的隧道数字 ID、节点域名和分配的外部端口。

```powershell
$roomId = [int](Read-Host '隧道 ID')
$serverName = Read-Host '节点域名'
$serverPort = [int](Read-Host '远程端口')
.\tools\room-relay\Install-Relay.ps1 -TunnelId $roomId -NodeHost $serverName -RemotePort $serverPort
```

脚本固定官方 Windows 客户端版本和哈希，并通过本机 .NET Framework 编译房主辅助程序。隧道 ID 只存放在房主本机。`unity/Assets/Resources/AMRelay.txt` 仅包含公开的节点域名和端口，不提交 Git。通过 `BuildLanClient.FiveWindows` 和 `BuildLanClient.FiveAndroid` 分别重建 5v5 测试包。没有该文件的检出仍可用普通公网房间。

可选验收方法 `UnityRoomSmoke.VerifyDomestic` 会打开该专用隧道并走真实节点测试。另一个方法 `UnityRoomSmoke.VerifyRouteRecovery` 用同一隧道配合本机回环 UDP，连续模拟客机和房主端的直连失效。请勿在房主使用该隧道对战时运行。

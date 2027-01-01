# 公网房间

## 国内直连版房号

房主和队员请使用同一版客户端。Windows 玩家完整解压游戏包，直接运行 `AshLAN.exe`，进入「联机组队 → 公网房间」。不需要运行穿透脚本。PC 和安卓队员只需在「公网房间」粘贴完整房号，不需要安装樱花。

- **个人中继**。其他 Windows 房主先在自己的电脑登录樱花启动器，保持游戏隧道离线。开启「个人中继 · 樱花」并建房，游戏会尝试复用本人账号中的专用 TCP 隧道，必要时新建一条名为 `AMUnity5v5` 的免费隧道，占用一个名额并使用房主流量。退出房间会停止转发，名额保留给下次使用。助手不会修改、删除或停止已有隧道。个人房号以 8 开头，共 14 位。旧版 8 开头的 8 位房号无法用于新版，请房主和队员一起更新并重建房间。
- **原房主**。已按下文安装固定端点的 Windows 房主继续使用「国内中继 · 免费额度」，房号以 9 开头，仍为 8 位。保留 `AMRelay.txt` 以兼容旧的固定节点房间。
- **普通公网房间**。没有樱花账号时可直接建普通房，或手动关闭中继开关，房号以 1 至 7 开头，仍为 8 位。实际人数上限由普通中继分配。安卓可以建普通公网房间，个人樱花中继建房仅适用于 Windows。

个人房号包含固定前缀 8、1 位游戏节点编号、5 位公网端口和 7 位随机数。房主用自己的樱花隧道完成回连验证后才能复制房号。PC 和安卓队员只连接内置列表里的国内节点，首次加入和重连均无需向普通中继查询地址。双方通过房号验证后才会发送游戏数据。无需打开「尝试 UDP 直连」。房号会透露该游戏隧道的公网端点，只发给信任的队友。

## 开房助手

[RoomRelay](RoomRelay/) 提供 2.5.12 Windows x64 包中的两个文件。若同版本客户端缺失助手，先退出游戏，将整个 RoomRelay 文件夹复制到 AshLAN.exe 旁。通过游戏的「个人中继 · 樱花」启动助手。安卓无需这些程序。

- AshRoomHost.exe 由 AshRoomHost.cs 与 SakuraRoomHost.cs 编译，入口为 AshRoomHost。修改源码后须同步刷新预编译文件。
- frpc.exe 为 SakuraFrp 官方 Windows x64 客户端 0.51.0-sakura-15.1。来源地址和 SHA-256 见 [Install-Relay.ps1](Install-Relay.ps1)。更新依赖时一起核对构建器、运行时和[仓库校验清单](../../../tools/room-relay-sha256.json)里的哈希。
- 固定端点使用安装脚本在房主电脑生成的 SakuraRoomHost.exe，与随包分发的个人开房助手分开管理。

打包 Windows 时执行 BuildLanClient.TenWindows，使用本机 .NET Framework 从源码重新编译助手。优先使用仓库 RoomRelay 中的 frpc.exe，仅在文件缺失时回退到本机已安装版本。任一来源校验失败都会中止构建。请保留输出目录中的 `RoomRelay/AshRoomHost.exe` 和 `RoomRelay/frpc.exe`。不要把启动器账号配置、访问密钥或本机隧道 ID 放进安装包。安卓对应 `BuildLanClient.TenAndroid`。若官方调整免费游戏节点，同时更新 `AshRoomHost.cs` 和 [RoomPersonal.cs](../../unity/Assets/Scripts/Networking/Transport/RoomPersonal.cs) 的节点列表。

## 旧版地址邀请脚本（新版不需要）

将单文件 `Start-Relay.cmd` 放在可信的 Windows 游戏包 `AshLAN.exe` 旁双击，或先开游戏再双击脚本。只需房主运行。先用自己的账号登录樱花启动器，关闭游戏隧道的自启动，保留脚本窗口。不要转发 Windows 系统服务端口。

- 原房主已安装支持 `--standby` 的辅助程序，且账号有匹配的 `AMUnityRoom` 隧道时，5 分钟内从「公网房间」打开「国内中继」建房，发以 9 开头的 8 位房号。
- 其他电脑使用地址邀请。房主选「局域网」创建房间，脚本按 AshLAN 进程识别游戏 TCP 端口。脚本只在房主输入 Y 后新建免费 `AshLAN` 隧道或修改同名离线隧道的本地目标。改动会保留。确认上线后复制公网地址，好友在同版 PC 或安卓游戏的「局域网」中粘贴地址加入，无需同一网络。地址模式没有房号验证，请只邀请信任的人。此模式走 TCP，不提供公网房间的 UDP 直连。
- 退出房间后脚本会停止自己启动的穿透进程。无需樱花的玩法是在「公网房间」关闭「国内中继」使用普通中继。

## 原房主的房号模式

- 使用 [SakuraFrp](https://www.natfrp.com/) 已有账号名下的一条免费 TCP 游戏隧道，名称为 `AMUnityRoom`。本地目标是 `127.0.0.1` 的 TCP 8838 端口。公网地址不包含账号密钥。
- 仅房主使用本机的 `%LOCALAPPDATA%\AMUnity\RoomRelay\SakuraRoomHost.exe`。房间打开时该程序读取本机官方启动器配置，把访问密钥和专用隧道 ID 通过[官方客户端的环境变量](https://doc.natfrp.com/frpc/manual)传给校验过的 frpc。启动器不打印密钥，不写出登录配置。游戏进程不读取访问密钥。
- 同一条隧道只能由一个 frpc 进程使用。不要在官方启动器中再为这条隧道打开自启动。房间关闭或游戏进程退出后，辅助程序会结束自己启动的 frpc。此时面板显示离线正常，隧道仍然占一个免费名额。
- 免费账户的实际剩余流量、实名和节点限制以[管理面板](https://www.natfrp.com/)为准。用完后可取消「国内建房」改用普通公网房。无需删除隧道。若主动删除或更换节点，旧包使用的地址可能失效，请更新配置并重新打包。

## 更换房主电脑或重新构建

仅房主需要安装 Windows x64 辅助程序及同一账号的 SakuraFrp 官方启动器。首次配置后检查官方启动器能正常登录。账号须有可用的游戏 TCP 隧道，并已完成节点要求的认证。不要把密钥发给好友或作为参数传入。

新版房主从 `%LOCALAPPDATA%\AMUnity\RoomRelay\am-relay.port` 读取本机端口。旧安装没有此文件时沿用 48838。若端口被占用或被系统保留，使用 `netsh interface ipv4 show excludedportrange protocol=tcp` 检查保留范围，选择可用端口，同时修改专用隧道的本地端口和该文件，重新建房即可。只改本地端口无需重打客户端包。只允许转发到 127.0.0.1。

在仓库的 AM-Unity 目录执行以下 PowerShell 命令，输入管理面板显示的隧道数字 ID、节点域名和分配的外部端口。

```powershell
$roomId = [int](Read-Host '隧道 ID')
$serverName = Read-Host '节点域名'
$serverPort = [int](Read-Host '远程端口')
.\tools\room-relay\Install-Relay.ps1 -TunnelId $roomId -NodeHost $serverName -RemotePort $serverPort -LocalPort 8838
```

脚本固定官方 Windows 客户端版本和哈希，并通过本机 .NET Framework 编译房主辅助程序。隧道 ID 只存放在房主本机。`unity/Assets/Resources/AMRelay.txt` 仅包含公开的节点域名和端口，不提交 Git。通过 BuildLanClient.TenWindows 和 BuildLanClient.TenAndroid 分别重建十人联机包。没有该文件的检出仍可用普通公网房间。

可选验收方法 `UnityRoomSmoke.VerifyDomestic` 会打开该专用隧道并走真实节点测试。另一个方法 `UnityRoomSmoke.VerifyRouteRecovery` 用同一隧道配合本机回环 UDP，连续模拟客机和房主端的直连失效。请勿在房主使用该隧道对战时运行。

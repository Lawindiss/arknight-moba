---
name: ashlan-package
description: 打包或复核 AshLAN 十人联机版 Unity 客户端。适用于 Windows x64 ZIP、Android ARM64 APK、双端版本核对、签名检查及原位替换旧包。
---

# AshLAN 十人版打包

## 确定源码和版本

从目标仓库根目录运行。核实当前分支、跟踪远端、提交和未提交差异。用户要最新分支时先核对远端，不把别的副本或 stash 混入构建。记录实际源码和工作区改动。

- 以 AM-Unity/unity/ProjectSettings/ProjectVersion.txt 选择 Unity，按目标平台安装模块。安卓使用配套 SDK、NDK 和 OpenJDK。
- 从 ProjectSettings.asset 读取 bundleVersion 和 AndroidBundleVersionCode。核对 Assets/Scripts/Frontend/Notices/BalanceArchive.cs 的公告版本与 Assets/Scripts/Battle/Match/LocalPlay.cs 的兼容提示。用户要求改版本时同步相关值，安卓升级需保持包名与签名并提高版本码。文件名不能证明包内版本。
- 阅读 Assets/Editor/Build/BuildLanClient.cs。正式十人版省略 -ashRevision，该参数会写入开发版号并改变安卓签名设置。TenAndroid 当前将版本码下限设为 9。

## 准备构建目录

从相同源码复制 AM-Unity 到独立的空目录，保留 tools/room-relay，排除旧 Builds、Library、Logs、Temp、obj 和 UserSettings。双端并行时各用一份工程。检查工程盘、输出盘和系统缓存盘空间。增量重建只复用来源明确的同平台缓存，输出和日志要能区分本次构建。

- 两端按 AM-Unity/tools/room-relay/README.md 准备被忽略的 unity/Assets/Resources/AMRelay.txt，只包含同一公开节点。缺少配置时从可信的本机配置补齐。不要携带个人隧道配置、令牌或私钥。
- Windows 核实 Assets/Plugins/x86_64 下 ashmatch、PapiV8、PuertsCore 三个 DLL。仓库可能只有 .meta，按项目说明构建或从匹配的可信产物补齐。确认本机 .NET Framework 编译器和 %LOCALAPPDATA%/AMUnity/RoomRelay/frpc.exe 可用，保留构建器的哈希校验。
- 安卓核对 Assets/Plugins/Android/arm64-v8a 的对应三个 lib*.so。区分调试签名与正式签名，更新包与已发布证书比对。

## 调用 Unity

在 Windows PowerShell 中把 $editor 设为 Unity.exe 的完整路径，$project 设为该副本的 unity 目录，$log 设为新的绝对日志路径。按请求选择一行参数。

| 平台 | $target | $method | 工程内产物 |
| --- | --- | --- | --- |
| PC | Win64 | BuildLanClient.TenWindows | Builds/Windows-5v5 |
| 安卓 | Android | BuildLanClient.TenAndroid | Builds/Android-5v5/AshLAN.apk |

~~~powershell
$arguments = "-batchmode -nographics -quit -projectPath `"$project`" -buildTarget $target -executeMethod $method -logFile `"$log`""
$job = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($job.ExitCode -ne 0) { throw "Unity failed, see $log" }
$platform = if ($target -eq 'Win64') { 'StandaloneWindows64' } else { 'Android' }
$markers = @('ASH_DOMESTIC_RELAY_CONFIGURED', "ASH_BUILD_PASS target=$platform")
if ($target -eq 'Win64') { $markers += 'ASH_ROOM_HOST_PACKAGED' }
foreach ($marker in $markers) {
    if (!(Select-String -LiteralPath $log -SimpleMatch $marker -Quiet)) { throw "Missing $marker" }
}
~~~

房主助手在 Windows 构建成功标记之后才打包，须等进程退出。若失败，检查本轮日志的首个编译、依赖或 Gradle 错误，不沿用残留产物。

## 暂存和验收

在独立暂存目录中将 Windows-5v5 整个目录复制为 AshLAN，压缩时包含 AshLAN 根目录。APK 保持签名后字节不变。默认按实际版本命名为 AshLAN-Windows<版本>.zip 和 AshLAN-Android<版本>.apk，按用户要求保留指定路径。

从仓库根目录用 Python 3.9+ 运行只读校验，省略未构建平台的参数。$androidPlayer 指向 Unity 编辑器的 Data/PlaybackEngines/AndroidPlayer，$tools 指向其 SDK/build-tools 下安装的具体版本目录。更新安卓时给出 --previous-apk，比较签名证书。

~~~powershell
$check = '.agents/skills/ashlan-package/scripts/verify.py'
python $check --windows $zip --pc-dir $windowsBuild
if ($LASTEXITCODE) { throw 'Windows validation failed' }
python $check --apk $apk --tools $tools --java "$androidPlayer/OpenJDK/bin/java.exe" --previous-apk $oldApk
if ($LASTEXITCODE) { throw 'APK validation failed' }
~~~

- 从已解压的客户端运行 -lobbySmoke <截图目录> -lobbyOnly 和独立的 -simulationSmoke，分别使用 -logFile 记录 ASH_CLIENT、LOBBY_PLAYER_PASS、SIMULATION_PASS 和失败信息。隐藏窗口可能导致 ReadPixels 失败，可用屏幕外渲染复测。单独记录 -deploymentSmoke 的结果。
- 安卓可进一步逐项比对 Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets 与 APK 的 assets/。说明是否做过真机测试。
- 仅在用户要求替换时核实旧路径、占用与额外文件，保留可回退副本直到复核完成。只替换指定产物，解压目录与 ZIP 保持一致。根据最终文件名和 SHA-256 更新 SHA256SUMS.txt，重新核验。报告版本、路径、验证结果与未验证项。构建缓存、安装包和本机配置不随技能提交。

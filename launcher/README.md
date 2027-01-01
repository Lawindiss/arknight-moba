# 灰烬交汇游戏启动器

Avalonia 启动器用于安装和运行 Windows x64 版 Unity 客户端。它从 [仓库的 GitHub Releases](https://github.com/dni225588-sketch/arknight-moba/releases) 查询最新正式发行版。已安装的游戏可以离线启动。点击「下载完整新版」会下载完整 ZIP，安装成功后切换到新版。本阶段没有增量下载、热更新或启动器自更新。

## 同目录离线启动

将自包含的 `AshLauncher.exe` 与完整 Windows 客户端的 `AshLAN.exe` 放在一起。启动游戏的路径以启动器自身目录为准。启动时优先使用同目录的游戏，无需安装记录、登录或联网。手动点「检查发行版」才查询更新。也可直接打开 `AshLAN.exe`。请整包解压，保留 `UnityPlayer.dll` 及 `AshLAN_Data/`。下载到托管安装位置不会覆盖解压目录。

打包单文件启动器时，使用已验收的游戏版本号和同一构建的程序集摘要。运行以下命令前设置 `$player`（包含游戏可执行文件的目录）和 `$version`（数字版本号）。

```powershell
$assembly = Get-FileHash -LiteralPath (Join-Path $player 'AshLAN_Data/Managed/Assembly-CSharp.dll') -Algorithm SHA256
dotnet publish launcher/AshLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false "-p:BundledGameVersion=$version" "-p:BundledAssemblyHash=$($assembly.Hash)" -o launcher/dist/portable
```

仅当程序集摘要匹配时显示随包版本并读取同目录的 `灰烬交汇_v<版本号>_更新说明.txt`，否则显示「本地版」。独立使用启动器时，下方的 GitHub 安装流程仍可用。

## 本机运行

开发环境使用 .NET 8 SDK。从仓库根目录执行：

```powershell
dotnet run --project launcher/AshLauncher.csproj
```

Windows 发布目录的生成命令：

```powershell
dotnet publish launcher/AshLauncher.csproj -c Release -r win-x64 --self-contained true -o launcher/dist/win-x64
```

分发时保留整个 `win-x64` 目录，用户运行其中的 `AshLauncher.exe`。

## 私有仓库访问

Git 仓库的 `origin` 使用 `git@github.com:dni225588-sketch/arknight-moba.git`。本机 Git 可以通过 SSH 查询分支和标签，Releases 附件使用 GitHub 的 HTTPS API。

1. 打开启动器内的「私有仓库访问」，点击「使用本机 Git 登录」。启动器可以复用 Git Credential Manager 中唯一一个已有的 GitHub HTTPS 登录。账号需要有仓库读取权限。
2. 也可在同一区域填写细粒度 GitHub 访问令牌。令牌需要授权给该仓库，并拥有 `Contents: Read-only` 权限。也可由启动器进程继承环境变量 `ARK_LAUNCHER_GITHUB_TOKEN`。启动器仅在当前会话中使用令牌。
3. 看到版本号后点击「下载游戏」。启动器校验附件大小和 GitHub 提供的 SHA-256，再解压并确认 Unity 客户端完整。

## 安装位置

在窗口底部点击「更改位置…」，选择后续下载和安装使用的文件夹。启动器会记住选择，并把游戏文件放在所选文件夹的 `.ashlauncher` 子目录。默认位置是 `%LOCALAPPDATA%\AshLauncher`，可通过「恢复默认」切回。

更改位置后，之前安装的游戏仍可启动。要在新位置安装同一版本，点「下载到此位置」。每次安装完整新版时，之前的游戏目录会保留。

## 准备发行附件

用 Unity 的「LAN → Build Windows client」生成完整客户端，或指定已验收的 Windows 构建目录。从仓库根目录运行：

```powershell
.\launcher\Pack-WindowsGame.ps1 -PlayerDirectory .\AM-Unity\unity\Builds\Windows
```

脚本生成 `launcher/dist/ashlan-windows-x64.zip` 并输出 SHA-256。将该 ZIP 上传到对应标签的正式 GitHub Release。脚本打包整套 Unity 客户端，包内需要同目录的 `AshLAN.exe`、`UnityPlayer.dll` 和 `AshLAN_Data/`，允许外面再套一层文件夹。

启动器优先使用标准附件名 `ashlan-windows-x64.zip`，也兼容一个能唯一识别的 Windows 游戏 ZIP，例如已发布的 `_v2.5.8_Unity_PC_Windows_x64.zip`。同一发行版如果有多个 Windows 游戏包，用标准名指定默认下载包。

## 验证

```powershell
dotnet run --project launcher/tests/AshLauncher.Checks.csproj
```

检查覆盖 Release 附件选择、下载鉴权、ZIP 和 SHA-256 校验、取消安装、完整换版、自定义路径记忆及旧安装兼容。

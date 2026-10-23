# 灰烬交汇 MOBA

用于当前游戏版本开发与联机调试的私有协作仓库。运行所需的网页、Node.js 服务端和资源放在 `game/`，不依赖作者电脑上的绝对路径。

## 启动

准备 Node.js 22 或更高版本以及 Git。在仓库目录执行：

```sh
npm start
```

无需安装第三方 npm 包。浏览器打开 <http://localhost:8787/?lan=1>；同一局域网的协作者使用服务端打印的“好友连接”地址。房主需要允许该端口通过本机防火墙，并保持服务端运行。

指定其他端口：

```sh
npm start -- --port 8788
```

按 `Ctrl+C` 停止。此启动方式把日志、地图工作室数据、平衡设置、界面设置和录像写入 `.local/`；它们不进入 Git。已有的 `ARK_*` 环境变量可覆盖对应位置。

正式 PC 包含有可选的 Radmin 联机工具，位于 `Radmin` 文件夹。开发仓库排除了该第三方 EXE 及其资源清单项，因此开发服不提供这个工具的下载；游戏界面中仍保留正式包的下载入口，需要该工具时请从正式 PC 包取得。普通局域网联机无需下载它。

## 目录与修改

| 路径 | 用途 |
| --- | --- |
| `game/moba_single.html` | 浏览器游戏入口 |
| `game/lan-server.cjs` | HTTP 与局域网房间服务 |
| `game/lan-core.cjs` | 服务端对局逻辑 |
| `game/lan-config.json` | 地图、干员与平衡配置 |
| `game/PRTS地图编辑器.html` | 地图编辑器 |
| `game/editor-map.js` | 地图编辑器数据入口 |
| `game/assets/` | 当前运行包的脚本、图像、动画和音频 |
| `game/assets-manifest.json` | 资源文件名、类型与字节数 |
| `tools/` | 可跨平台使用的导入、校验、启动和构建脚本 |

这个基线来自当前运行包，含构建后的 `runtime-*.js`。原始素材工程、旧桌面源码、安装包及 Android/Windows 签名和打包工程不在此仓库。修改游戏规则时，需要同时检查客户端与服务端表现；客户端、服务端和配置应来自同一版本。

提交前执行：

```sh
npm run check
```

校验会检查必需文件、资源清单与字节数、服务端与工具脚本语法、超过 100 MiB 的文件、禁入文件类型，以及常见凭据特征；发现凭据特征时只打印文件路径。校验通过后，启动游戏并实际验证本次修改涉及的功能。

替换资源时同时更新资源清单；已按内容命名的资源修改后应使用新的文件名，并更新引用。请勿把 `node_modules`、本地日志、录像、报告、EXE/APK 或签名材料加入提交。

## 持续集成（CI）

GitHub Actions 配置位于 `.github/workflows/ci.yml`。每次推送分支或创建、更新 PR 时，会在 Linux 和 Windows 的 Node.js 22 环境中自动执行：

1. `npm run check`：校验资源清单、文件大小、引用、服务端及工具脚本语法和常见凭据特征。
2. `npm run build`：生成便携运行目录。
3. `node tools/ci-smoke.cjs`：检查构建后的客户端 JavaScript 语法，启动构建产物，验证状态接口、游戏入口及静态资源。

项目没有第三方 npm 依赖，因此 CI 无需运行 `npm install` 或 `npm ci`。启动测试使用临时端口和临时数据目录，结束后会关闭测试服务并清理数据。

在 GitHub 仓库的 **Actions → CI** 查看检查结果；PR 中也会展示检查状态。工作流合并到 `main` 后，还可以通过 **Run workflow** 手动触发。自动检查不代替浏览器内的移动、攻击与联机体验验证。

本地复现 CI（需要全新的 `dist/` 输出目录）：

```sh
npm run check
npm run build
node tools/ci-smoke.cjs
```

工作流采用只读仓库权限，并固定官方 Action 的提交版本；语法说明见 [GitHub Actions 官方文档](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax)。

## 生成便携运行目录

```sh
npm run build
```

生成的 `dist/` 包含游戏、启动脚本和说明，在安装了 Node.js 的另一台电脑上进入 `dist/` 后也可执行 `npm start`。构建输出被 Git 忽略，构建过程不会生成安装程序。

## 更新运行基线

维护者可从已经验证的完整 `game` 目录导入；目标 `game/` 必须尚不存在，脚本不会覆盖现有源码：

```sh
npm run import -- "path/to/verified-release/game"
npm run check
```

导入仅接受约定的游戏入口和资源清单列出的资源，会排除 EXE/APK、签名及凭据文件，并同步删除资源清单中的禁入项。后续版本更新应先在独立分支或独立工作目录核对差异，再合并。

## 离线共享

维护者可以把已提交的仓库制作为 Git bundle，协作者可离线克隆并继续保留版本历史：

```sh
git clone path/to/ark-moba.bundle ark-moba
cd ark-moba
npm start
```

Git bundle 不包含尚未提交的修改，也不会自动建立 GitHub 远程仓库。远程仓库建立后，由维护者提供私有仓库地址并授予协作者访问权限。

## 素材与授权

仓库包含《明日方舟》相关及其他第三方素材，相关名称、角色、美术、动画和音频的权利归各自权利人所有。本仓库没有为这些素材授予开源许可，也不代表已获得公开分发或商业使用授权。项目代码的授权方式尚未指定；需要公开、转载或改变分发范围时，应先确认相应权利与授权。

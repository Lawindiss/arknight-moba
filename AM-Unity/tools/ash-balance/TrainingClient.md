# 独立训练版 Windows 客户端交接

## 打包机先读

只需拉取 Lawindiss 的 `feat/ash-balance-training`。这条分支已含基础属性、瞄准同步、干员制作与文案 Skill、全员动态说明和网页。无需另合文案分支。不要合入团队 main。**仅使用 Unity 2022.3.62f3c1（1623fc0bbb97）**。不要用 Unity 6 打开、转换或导入工程。

在仓库根目录用 PowerShell 执行。先核对 `origin` 指向 `Lawindiss/arknight-moba`，工作区有改动时先保留，另建干净工作树。下列切换命令适用于干净工作区。已有本地分支若出现分叉，停在快进失败处，保留两边历史。

```powershell
git remote get-url origin
git status --short --branch
git fetch origin feat/ash-balance-training
git switch feat/ash-balance-training
git merge --ff-only origin/feat/ash-balance-training
git rev-parse HEAD
Set-Location AM-Unity
node --version
.\BuildTraining.cmd --check
```

- 构建机需要 Node.js 22 或更新版本、指定的 Windows 编辑器和可用的 Windows x64 构建环境。预检只读，不启动 Unity。已有编辑器打开此项目时先保存并关闭，或直接在正确的编辑器里使用下文菜单。
- 默认找不到编辑器时，设置 `$env:ASH_UNITY_EDITOR` 指向该版本的完整 `Unity.exe` 路径，也可给 `--check` 和构建命令分别加 `--unity "完整路径\Unity.exe"`。仅有数值版本而无法静态确认 c1 时，先在已确认版本的编辑器里用菜单构建。不要改 `ProjectVersion.txt`。
- 缺插件时检查 `unity/Assets/Plugins/x86_64/` 中的 `PapiV8.dll`、`PuertsCore.dll`、`ashmatch.dll`。只有同名的 `.meta` 文件无法运行。优先复用现有插件。必要时在 `AM-Unity` 使用项目自带的恢复脚本，需要 Python 和 Windows x64 MinGW GCC。恢复命令会读取缓存、按需下载依赖并构建插件。
- 若提示资源不同步，先运行 `node tools/build-skills.cjs --check` 并核对当前提交。避免把错误版本 Unity 写出的文件混进提交。

```powershell
# 仅检查插件，不下载
python -B native/unity-match/restore.py --platform windows --verify-only
# 只在缺失或校验失败时恢复
python -B native/unity-match/restore.py --platform windows
```

## 一键打包

在 `AM-Unity` 双击 `BuildTraining.cmd`，或在 PowerShell 中运行 `.\BuildTraining.cmd`。已打开正确工程时使用 **LAN → Ash Balance → 构建独立训练版 Windows**。两种入口都调用 `BuildLanClient.TrainingWindows`，只需选一种。

1. 等待输出 `ASH_TRAINING_BUILD_PASS` 和完整目录。批处理日志在 `unity/Library/AshTraining/<标识>.log`。菜单构建查看 Unity Console 或 Editor.log。失败时保留日志中的首个错误。
2. 成品在 `unity/Builds/Windows-Training-<时间>-<标识>/`，每次构建单独输出。批处理会自动校验。菜单打包后或复制成品后可再运行 `.\BuildTraining.cmd --verify "成品目录的完整路径"`。这一步只检查文件与二进制架构，仍需启动游戏实测。
3. 检查 `git status --short`。打包时可能重新导入资源。不要代为提交编辑器自动变化的文件。完整压缩输出文件夹，保留 `AshTraining.exe`、`AshTraining_Data/`、`UnityPlayer.dll`、其他运行时依赖，以及 `Balance/` 内的网页、`Data/AshBalanceData.json` 和 `开始使用.txt`。无需拷贝项目源码、`Library` 或连接目录。

## 策划如何连接

1. 在 Windows 上解压整个文件夹，运行 `AshTraining.exe`，选择干员、地图和阵营，进入训练。策划电脑无需 Unity、Node.js 或仓库。
2. 在局内按 **F9**，或按 Esc 选择「调参网页 · F9」。客户端复制连接目录并用默认浏览器打开 `Balance/Ash-Balance-V2-Training.html`。如默认浏览器不支持文件夹授权，改用本机桌面 Edge 或 Chrome 打开同一文件。**Shift+F9** 只复制目录。
3. 网页点击「连接训练 → 选择连接目录」，把路径粘贴到地址栏并回车，选中该文件夹，允许读写。显示训练中的干员名称和实测值后再应用。无需绑定工程。顶部「绑定工程」是单独的只读功能，可选择 `Balance/Data` 或开发机仓库。
4. 勾选「仅看可联调」，修改当前干员后，在两次施放之间点「应用到训练」。用「看训练值」核对回执和局内说明。「恢复本局默认」保留网页草稿。仅关闭网页不会撤销已生效的数值。需要留存时导出方案。每局重新连接，每次重开客户端重新复制目录。

## 实机验收清单

记录提交号、Unity 版本、地图、干员及改前、改后和恢复结果。优先核对以下场景。

- [ ] 启动后直接选人，单挑训练与团队训练、两边阵营都能进。可选试炼干员。结束训练返回选人，第二局也能连接。普通发行版没有 F9 联调入口。
- [ ] 局内 F9、Shift+F9、Esc 按钮和切换窗口均可用。旧目录、旧回执、过期方案、错误版本和上一局命令不会修改当前对局。
- [ ] 乌尔比安 Q 射程从 18 调到 24，配置宽度从 3.6 调到 6。黄字与网页判定全宽从 5.4 变为 7.8。核对地面指示、计数、伤害和独立标记距离，恢复后重测。
- [ ] 陈的「赤霄·绝影」从 10 段调到 6 段，再恢复 10 段。末段仍为源石技艺伤害。技能卡、天赋、连段时间轴和实际命中同步。
- [ ] 艾雅法拉大招冲刺首级基础伤害从 120 改为 188，训练说明显示骑乘版。临光耀阳减伤从 10% 调到 16%，非标准模式落地护盾从 25% 调到 37%。核对阿米娅医疗形态施法距离和莱伊弹药条。
- [ ] 关闭训练自动回复以便观察。当前 500/1000 提高上限后为 500/2000，降低后为 300/300，恢复后为 300/1000。检查法力同理、无蓝角色不显示法力、血魔大君的血液回复和凯尔希在场召唤物。
- [ ] 保持技能卡打开时应用、恢复和切换形态。长文可滚动，增益提示、档案摘要、额外技能和文字中的数值同步。退出后重新开局应使用默认值。

## 定位问题

- 构建入口、版本与插件检查见 [client.cjs](client.cjs) 和 [TrainingClientBuild.cs](../../unity/Assets/Editor/Build/TrainingClientBuild.cs)。构建只给该次 Windows Player 添加 `ASH_BALANCE_TRAINING`。构建场景中的 [TrainingKit.cs](../../unity/Assets/Scripts/Battle/Training/TrainingKit.cs) 保存当前编译器、联调脚本和干员定义。改动网页数据不会替换游戏内置代码。
- 连接失败时重新复制连接目录。独立客户端使用 `Application.persistentDataPath/AshBalance/Client-<进程标识>`，编辑器使用 `unity/Library/AshBalance`。先看 `Session.json` 的时间、当前干员与错误信息。网页只发送 `Command.json`。参见 [TrainingBalance.cs](../../unity/Assets/Scripts/Battle/Training/TrainingBalance.cs)、[session.js](session.js) 和 [bridge.js](bridge.js)。
- 模式或技能说明异常时，记录稳定 ID、路径、等级、形态、训练回执和截图。先用[制作 Skill](../../../.agents/skills/ashlan-operator/SKILL.md)查字段，再用[文案 Skill](../../../.agents/skills/ashlan-operator-text/SKILL.md)查模板与实际结算。更多示例见[网页使用说明](README.md)。

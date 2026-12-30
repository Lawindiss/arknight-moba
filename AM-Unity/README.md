# 灰烬交汇 · Unity 独立工程

**Unity Hub 打开 `AM-Unity/unity`。** 本目录自带 Unity 客户端所需的对局输入、地图素材和构建脚本。编辑器只读取 `AM-Unity` 下的数据。修改仓库顶层的网页版不会自动更新客户端。

## 2.5.10 · Windows 单机平衡修订

以 2.5.9 为基础，使用 Unity 2022.3.62f3c1。标准构建入口为 `BuildLanClient.OfflineWindows`，输出目录为 `unity/Builds/Windows-Offline-2.5.10`。

| 项目 | 2.5.9 | 2.5.10 |
| --- | --- | --- |
| 左乐 Q 高 / 中 / 低血量总倍率 | 140 / 220 / 300% | 130 / 200 / 260% |
| 左乐 E 额外攻击力 | +140% | +120% |
| 左乐 R 满级扇形与额外伤害全中 | 504% + 144% | 532.8% + 151.2% |
| 5V5 防御塔生命 / 射程 | 3750 / 20 | 5625 / 21 |
| 1V1 和双试炼防御塔生命 / 射程 | 6000 / 17 | 9000 / 18 |
| 防御塔和水晶无兵线时的额外减伤 | 0% | 85% |
| 近战兵、远程兵初始生命 / 攻击 | 320 / 32 | 288 / 28 |
| 攻城兵初始生命 / 攻击 | 672 / 48 | 604.8 / 42 |
| 钵海收割者基础生命 / 攻击 | 2600 / 180 | 2340 / 158 |

- 左乐命中时恰好半血按中档计算。以开 E 前的攻击力为基准，低血量 E 接 Q 从 720% 降到 572%，E 接满级 R 全中从 1555.2% 降到 1504.8%。
- 四档费用兵线以及血魔大君试炼的专属兵同样降低基础生命、攻击。每 90 秒成长一次，第 20 档封顶。原始数值仅作为计算成长增量的基准，保留旧版每一档的取整差，后期仍有固定绝对差值。
- 建筑在伤害结算时检查自身攻击范围。进攻方的普通兵、费用兵、钵海收割者和试炼专属兵可解除保护。最后一名兵死亡或离开时立即恢复。干员、召唤物和野怪不能解除保护。前置塔规则和技能建筑伤害系数照常生效。
- [查看全部 25 行前后对照](tools/balance/2.5.10.json)。首进公告和编成页回看共用同一份版本记录。
- 从本目录运行 `node tools/tests/unity-balance-2510.cjs`，再运行 `node tools/tests/crystal-wave.cjs`、`node tools/tests/unity-balance-r1.cjs` 和 `node tools/tests/unity-balance-r2.cjs`。这些规则测试不包含 Windows 图形和键鼠验收。

## 2.5.9 · Windows 单机

本版使用 Unity 2022.3.62f3c1。调用 `BuildLanClient.OfflineWindows` 后，在 `unity/Builds/Windows-Offline-2.5.9` 查看 Windows 成品。正式打包和上版对比从主仓库的 Windows 流程执行。

- 首次进入会显示这一版的平衡调整，可在编成页的「版本公告」回看自 2.5.6 起的记录。修改说明要先同步 `unity/balance` 的版本清单，再冻结源码。
- 小兵从己方水晶出发。更新了大小龙的招式、精简击杀播报、耀骑士临光满层效果和玛恩纳特效。两名可选首领与试炼对手使用各自的基础属性。
- 常规对局结束后可查看评分及数据对比，试炼保留专属战报与保存。调整适用范围详见本版平衡榜。
- 规则回归可运行 `node tools/tests/crystal-wave.cjs`、`node tools/tests/unity-balance-r1.cjs` 和 `node tools/tests/unity-balance-r2.cjs`。

## 2.5.8 · Windows 单机

在出战页进入特雷西斯或血魔大君的试炼，调整合约或粘贴对应行动码。0 分保留原难度。结算可以切换详细战绩，并将横版、竖版或 4K 战报保存到系统图片目录下的「灰烬交汇/危机合约」。提丰同一施法者对同一目标的连续眩晕增加 1.5 秒保护间隔。

正式构建使用 Unity 2022.3.62f3c1，入口为 BuildLanClient.OfflineWindows，输出在 Builds/Windows-Offline-2.5.8。合约仅在 Windows 单机客户端启用。

## Unity 移植预览 02

独立分支 `codex/unity-port254` 从 PR #12 的 `2ee32bea` 接入 2.5.4 维护源。当前工作树以 Unity **2022.3.62f3c1** 验收，原始导入版本为 2022.3.57f1c2。Windows 预览使用独立的产品名和存档目录。常规对局仍通过 PuerTS 与内嵌 JS 规则运行，C# 训练是另一条路径。

重岳、塔露拉、弑君者的第四技能按 **C**，随等级自动提升。T 回城，空格跟随镜头。触控布局使用独立的第四按钮。试炼选择在编成界面底部。血魔大君的血液储量与双充能由对局快照驱动，Q 已适配训练假人。

从 `AM-Unity` 目录运行快速检查。Node 24.18.0 在试炼测试中出现过一次 V8 进程异常，复测时仅为测试命令关闭 Maglev。Unity 客户端保持默认设置。

```powershell
node --no-maglev tools/tests/unity-trial-gates.cjs
node tools/tests/unity-port254.cjs
node tools/tests/unity-fourth-skill.cjs
```

Windows 预览使用 `-executeMethod BuildLanClient.VerifiedWindows -isolatedPlaytest`，导出到 `unity/Builds/Windows-Playtest`。实机渲染检查需启用图形设备。编辑器测试 `-executeMethod LanSmokeEntry.Play -port254Smoke` 自行退出，无需 `-quit`。独立客户端的 `-frontEndSmoke <输出目录> -migrationSmoke` 需要可绘制的窗口，覆盖选人、部署、第四技能与试炼。

本轮导入了七种召唤师技能图标、45 张部署立绘与正式技能名。编成支持职业、搜索、收藏与装备查阅。血魔大君试炼单独加载王庭、血池塔与专属兵线，其他单挑地图保留。选人页可进入重岳训练核对第四栏位。

以下检查使用本机已有的 2.5.4 维护源与素材。图标同步器默认只读，使用 `--write` 时才写资源。图集和角色注册表由本地 Chromium 读取，其他平台需另行提供运行环境。

```powershell
node tools/sync-ui-mig02.cjs D:/CodexBuild/ark-moba-sync197
node tools/sync-court-sfx254.cjs --check
node tools/sync-summons254.cjs --check
node tools/bake-trial254.cjs --check
node --no-maglev tools/tests/duke-trial-art254.cjs
node --no-maglev tools/tests/unity-summons254.cjs
node --no-maglev tools/tests/unity-map-motion254.cjs
```

`-migrationSmoke` 还检查十人部署卡和大君试炼镜头。另加 `-effects254Smoke` 会读取截图目录同级的 `MIG-02/fx-input` 样本并输出 179 张释放截图。样本由 `tools/probe-vfx254.cjs` 生成。32 名干员的普攻仍按武器类型共享形状。释放截图没有覆盖每段命中和结束清理。Android、跨设备房间、长局性能与音效试听待实测。

## 第一次打开

1. 准备 Unity **2022.3.62f3c1**、Python 3.9 或更高版本和 64 位 MinGW-w64 GCC。确保 `gcc -dumpmachine` 显示 `x86_64-w64-mingw32`。
2. 关闭编辑器，从仓库根目录运行下列命令。首次还原会下载指定版本的 PuerTS 3.0.5，校验文件并编译 Windows 桥接库。若 GCC 不在 PATH 中，可在还原命令后追加 `--windows-compiler "路径\gcc.exe"`。

   ```powershell
   Set-Location AM-Unity
   python -B native/unity-match/restore.py --platform windows
   python -B native/unity-match/restore.py --verify-only --platform all
   ```

3. 在 Unity Hub 添加 `AM-Unity/unity`，等待导入完成。首次导入需要 Unity 包源和 OpenUPM，或本机已有对应缓存。打开 [LanArena.unity](unity/Assets/LanArena.unity)，点击 Play。
4. 从编辑器的 LAN 菜单选择 Build Windows client 或 Build Android client。生成物在 `unity/Builds`。Android 构建需要对应平台模块和工具链。

除上面第一条切换目录的命令外，本文的路径和命令均以 `AM-Unity/` 为起点。[客户端操作手册](unity/README.md) 还记录了原开发环境的发布工具和报告，其中部分链接依赖外部文件。

## 工程结构速查

**找角色先看 [Operators](unity/Assets/Resources/Operators) 里的预制体，找动作贴图看 [Actors](unity/Assets/Resources/Actors)。** 在 Unity 的 Project 窗口里从 `Assets` 开始找，在磁盘上则从 [unity/Assets](unity/Assets) 开始。下方链接都相对于本文件所在目录。

[角色与技能](#角色与技能) · [角色名字与编号](#角色名字与编号) · [地图与场景](#地图与场景) · [界面与玩法代码](#界面与玩法代码) · [日常版本管理](#日常版本管理)

### 角色与技能

以 **陈（`chen`）** 为例。在 Project 窗口搜索 `chen t:Prefab` 可找到她的预制体。找其他角色时，把文件名里的 `chen` 换成下表中的 ID。

| 想找什么 | 从哪里开始 | 具体看什么 |
| --- | --- | --- |
| 战场角色与动画 | [Resources/Operators](unity/Assets/Resources/Operators) | [chen.prefab](unity/Assets/Resources/Operators/chen.prefab) 挂载角色组件，[chen.anim](unity/Assets/Resources/Operators/chen.anim) 包含待机、移动、普攻、Q、E、R、倒地和展示八段动作 |
| 动作图集、时长与锚点 | [Resources/Actors](unity/Assets/Resources/Actors) | [chen.png](unity/Assets/Resources/Actors/chen.png) 是分帧图集，[chen.json](unity/Assets/Resources/Actors/chen.json) 记录各段动作的时长、锚点和缩放 |
| 角色头像与装备图标 | [BattleMedia.json](unity/Assets/Resources/BattleMedia.json) → [Icons](unity/Assets/Resources/Icons) | 在 `heroes` 中找 `"id":"chen"`，给对应的 `icon` 路径补上 `.png` 即可定位头像。装备按 `items` 查找 |
| 技能按钮图标 | [Resources/SkillIcons](unity/Assets/Resources/SkillIcons) | 槽位 0、1、2 依次对应 [Q 鞘击](unity/Assets/Resources/SkillIcons/chen_0.png)、[E 赤霄·拔刀](unity/Assets/Resources/SkillIcons/chen_1.png)、[R 赤霄·绝影](unity/Assets/Resources/SkillIcons/chen_2.png) |
| 技能特效 | [Resources/SkillFX](unity/Assets/Resources/SkillFX) | [chen_0_cast.png](unity/Assets/Resources/SkillFX/chen_0_cast.png) 用于施放，[chen_0_hit.png](unity/Assets/Resources/SkillFX/chen_0_hit.png) 用于命中。图集索引见 `index.json`，表现参数见 `styles.json`。薇薇安娜单独使用 [VivianaFX](unity/Assets/Resources/VivianaFX) |
| 动作与特效播放 | [Scripts/Actors](unity/Assets/Scripts/Actors) | `OperatorMotion.cs` 决定动作与时机，`SkillEventRouter.cs` 分发技能事件，`SkillPresentation.cs` 处理画面表现 |
| 战斗音效 | [BattleAudio.json](unity/Assets/Resources/BattleAudio.json) → [Audio](unity/Assets/Resources/Audio) | 按角色 ID 和施放、命中等事件查找音效路径，对应的文件扩展名为 `.wav` |
| 小兵、召唤物与野怪 | [Units](unity/Assets/Resources/Units) · [Neutrals](unity/Assets/Resources/Neutrals) | 前者包含小兵、无人机等，后者包含野怪和首领。单位外观的选择逻辑见 [FieldUnitArt.cs](unity/Assets/Scripts/Battle/FieldUnitArt.cs) |

**改角色数值或技能效果**时，普通对局先查 [game/lan-config.json](game/lan-config.json) 的 `heroes.chen.base`、`heroes.chen.talents` 和 `heroes.chen.skills`。例如初始生命值对应 `heroes.chen.base.hp`。实际技能结算还要看 [game/lan-core.cjs](game/lan-core.cjs)。改完按下文的同步步骤更新战斗数据。C# 训练模式有单独的技能实现，例如 [DuelChen.cs](unity/Assets/AshRules/Sim/DuelChen.cs)。

**修改动作图集后**，可在停止播放时运行 **LAN → Refresh operator sprite tracks from atlases**。该命令会按图集刷新全部角色的精灵轨道，手动改过的精灵帧会被覆盖。先保存改动，再检查 Git 差异。导入逻辑见 [OperatorAuthoring.cs](unity/Assets/Editor/Actors/OperatorAuthoring.cs)。

### 角色名字与编号

45 名干员按 2.5.4 的八职业表筛选。普通选人默认开放 42 名，特雷西斯与血魔大君分别需要通过对应试炼，阿米娅沿用预览限制。血魔大君使用 RedCourt 的网格渲染，其余角色使用下表中的预制体。

| 角色 | ID / 预制体 | 角色 | ID / 预制体 |
| --- | --- | --- | --- |
| 阿米娅 | [`amiya`](unity/Assets/Resources/Operators/amiya.prefab) | 玛恩纳 | [`mlynar`](unity/Assets/Resources/Operators/mlynar.prefab) |
| 阿斯卡伦 | [`ascln`](unity/Assets/Resources/Operators/ascln.prefab) | Mon3tr | [`mon3tr`](unity/Assets/Resources/Operators/mon3tr.prefab) |
| 风笛 | [`bagpipe`](unity/Assets/Resources/Operators/bagpipe.prefab) | 泥岩 | [`mudrock`](unity/Assets/Resources/Operators/mudrock.prefab) |
| 刻俄柏 | [`ceobe`](unity/Assets/Resources/Operators/ceobe.prefab) | 耀骑士临光 | [`nearl2`](unity/Assets/Resources/Operators/nearl2.prefab) |
| 陈 | [`chen`](unity/Assets/Resources/Operators/chen.prefab) | 赛雷娅 | [`saria`](unity/Assets/Resources/Operators/saria.prefab) |
| W | [`cqbw`](unity/Assets/Resources/Operators/cqbw.prefab) | 黑 | [`schwarz`](unity/Assets/Resources/Operators/schwarz.prefab) |
| 酒神 | [`dionysus`](unity/Assets/Resources/Operators/dionysus.prefab) | 淬羽赫默 | [`silence2`](unity/Assets/Resources/Operators/silence2.prefab) |
| 夕 | [`dusk`](unity/Assets/Resources/Operators/dusk.prefab) | 史尔特尔 | [`surtr`](unity/Assets/Resources/Operators/surtr.prefab) |
| 新约能天使 | [`exusiai`](unity/Assets/Resources/Operators/exusiai.prefab) | 琳琅诗怀雅 | [`swire2`](unity/Assets/Resources/Operators/swire2.prefab) |
| 艾雅法拉 | [`eyja`](unity/Assets/Resources/Operators/eyja.prefab) | 缄默德克萨斯 | [`texas2`](unity/Assets/Resources/Operators/texas2.prefab) |
| 澄闪 | [`gdglow`](unity/Assets/Resources/Operators/gdglow.prefab) | 特雷西斯 | [`theresis`](unity/Assets/Resources/Operators/theresis.prefab) |
| 歌蕾蒂娅 | [`gladiia`](unity/Assets/Resources/Operators/gladiia.prefab) | 提丰 | [`typhon`](unity/Assets/Resources/Operators/typhon.prefab) |
| 遥 | [`haruka`](unity/Assets/Resources/Operators/haruka.prefab) | 乌尔比安 | [`ulpian`](unity/Assets/Resources/Operators/ulpian.prefab) |
| 星熊 | [`hsguma`](unity/Assets/Resources/Operators/hsguma.prefab) | 薇薇安娜 | [`viviana`](unity/Assets/Resources/Operators/viviana.prefab) |
| 伊内丝 | [`ines`](unity/Assets/Resources/Operators/ines.prefab) | 望 | [`wang`](unity/Assets/Resources/Operators/wang.prefab) |
| 锏 | [`jian`](unity/Assets/Resources/Operators/jian.prefab) | 维什戴尔 | [`wisdel`](unity/Assets/Resources/Operators/wisdel.prefab) |
| 逻各斯 | [`logos`](unity/Assets/Resources/Operators/logos.prefab) | 左乐 | [`zuole`](unity/Assets/Resources/Operators/zuole.prefab) |
| 重岳 | [`chongyue`](unity/Assets/Resources/Operators/chongyue.prefab) | 弑君者 | [`crownslayer`](unity/Assets/Resources/Operators/crownslayer.prefab) |
| 仇白 | [`qiubai`](unity/Assets/Resources/Operators/qiubai.prefab) | 赫拉格 | [`hellagur`](unity/Assets/Resources/Operators/hellagur.prefab) |
| 塔露拉 | [`talulah`](unity/Assets/Resources/Operators/talulah.prefab) | 斯卡蒂 | [`skadi`](unity/Assets/Resources/Operators/skadi.prefab) |
| 麦哲伦 | [`magallan`](unity/Assets/Resources/Operators/magallan.prefab) | 老鲤 | [`lee`](unity/Assets/Resources/Operators/lee.prefab) |
| 凯尔希 | [`kaltsit`](unity/Assets/Resources/Operators/kaltsit.prefab) | 莱伊 | [`ray`](unity/Assets/Resources/Operators/ray.prefab) |
| 血魔大君 | [`duke234`](unity/Assets/Scripts/Battle/RedCourtBattle.cs) |  |  |

### 地图与场景

主场景是 [LanArena.unity](unity/Assets/LanArena.unity)。三张地图共用这个场景，各自的预制体都在 [Resources/Battlefields](unity/Assets/Resources/Battlefields)。在编辑器中可通过 **LAN → 地图工作台** 定位地图。

| 地图 | 预制体 | 布局与美术素材 |
| --- | --- | --- |
| 机关直道 | [prts-duel149h.prefab](unity/Assets/Resources/Battlefields/prts-duel149h.prefab) | [Arenas](unity/Assets/Resources/Arenas) 内以 `prts-duel149h` 开头的贴图与数据 |
| 卡西米尔竞技场 | [summoners-rift-14-1.prefab](unity/Assets/Resources/Battlefields/summoners-rift-14-1.prefab) | [地表与高度](unity/Assets/Resources/Relief/summoners-rift-14-1) · [布局与蒙版](art-source/terrain5v5/summoners-rift-14-1) |
| 圣堂遗迹 | [sanctuary-forest-185.prefab](unity/Assets/Resources/Battlefields/sanctuary-forest-185.prefab) | [地表与小地图](unity/Assets/Resources/Relief/sanctuary-forest-185) · [布局与蒙版](art-source/terrain5v5/sanctuary-forest-185) |

- **改装饰和地标**可从 [CityLandmarks](unity/Assets/CityLandmarks)、[Blender 源模型](art-source/terrain5v5/blender/models) 和 [地图编辑器脚本](unity/Assets/Editor/Maps) 入手。圣堂手工摆放的装饰放在预制体的 `Relief/Handplaced` 下，避免重建时丢失。
- **改塔位、兵线和碰撞**要同步检查对局数据。圣堂布局见 [TwinMoon.json](unity/Assets/Resources/Match/TwinMoon.json)，其他地图的兵线塔位见 [LaneTowers.json](unity/Assets/Resources/Match/LaneTowers.json)。只移动预制体中的模型不会更新对局判定。

### 界面与玩法代码

| 功能 | 代码或资源入口 |
| --- | --- |
| 登录、编成、操作设置 | [Scripts/Frontend](unity/Assets/Scripts/Frontend) 中的 `FrontEnd.cs`、`RosterBrowser.cs`、`ControlScheme.cs`。编成排序和职业文案在 [FrontEnd/Roster.json](unity/Assets/Resources/FrontEnd/Roster.json) |
| 战场画面、战斗栏、商店 | [Scripts/Battle](unity/Assets/Scripts/Battle) 中的 `Battlefield.cs`、`BattleDock.cs`、`ShopCatalog.cs`。装备配置见 `game/lan-config.json` 的 `items` |
| 镜头、移动、技能瞄准和触屏 | [Scripts/Battle](unity/Assets/Scripts/Battle) 中的 `BattleCamera.cs`、`MovementInput.cs`、`SmartCast.cs`、`MobileBattleInput.cs` 和 `MobileBattleHud.cs` |
| 地形、小地图、地图工作室 | [Scripts/Maps](unity/Assets/Scripts/Maps) 中的 `ArenaRelief.cs`、`TacticalMap.cs` 和 `MapWorkshop.cs` |
| 普通对局与原生桥接 | [EmbeddedMatch.cs](unity/Assets/Scripts/Battle/EmbeddedMatch.cs) 通过 [原生桥](native/unity-match/bridge.c) 调用 [LocalMatch.js.txt](unity/Assets/Resources/LocalMatch.js.txt)。Windows 和 Android 插件在 [Plugins](unity/Assets/Plugins) |
| C# 训练、1v1、三路兵线 | [AshRules/Sim](unity/Assets/AshRules/Sim) 中的 `TrainingMatch.cs`、`DuelMatch.cs` 和 `LaneMatch.cs`。读取规则配置见 [RuleCatalog.cs](unity/Assets/AshRules/Content/RuleCatalog.cs) |
| 大厅、禁选、直连与回放 | [Scripts/Networking](unity/Assets/Scripts/Networking) 中的 `LanClient.cs`、`DraftRoom.cs` 和 `NativeRoom.cs`。录像读写在 [Scripts/Replay](unity/Assets/Scripts/Replay) |
| 数据同步、打包与测试 | [MatchResources.cs](unity/Assets/Editor/Build/MatchResources.cs) 同步对局资源，[BuildLanClient.cs](unity/Assets/Editor/Build/BuildLanClient.cs) 提供构建入口。测试分布在 [Editor/Tests](unity/Assets/Editor/Tests) 和 [Scripts/Tests](unity/Assets/Scripts/Tests) |

## 哪些文件需要一起保存

| 路径 | 用途 |
| --- | --- |
| `unity/Assets`、`unity/Packages`、`unity/ProjectSettings` | 资源、脚本、场景、插件、包版本与工程配置。保留所有 .meta 和 packages-lock.json |
| `game` | 编辑器读取 lan-core.cjs、lan-config.json、lan-server.cjs 来更新战斗数据。这里只保留这三个输入，网页版位于仓库顶层的 [game](../game) 目录 |
| `art-source` | 地图重建用的蒙版、布局、地标以及防御塔和核心素材 |
| `native/unity-match`、`.local/unity-match` | 插件构建工具、桥接源码和 Android 校验记录。Windows 校验记录随本机构建生成 |
| `tools/tests/fixtures` | 旧版回放兼容性测试样例 |

修改对局数据后，用 **LAN → Sync AM-main battle data** 同步，检查并一起提交 `game` 与 `unity/Assets/Resources/Match` 的变化。这里的菜单读取 `AM-Unity/game`。单独编辑生成的 Core、Config、Draft、Studio 四个 .bytes 文件可能会被覆盖。

## 导入验证

保存工作并关闭此工程的编辑器。从 `AM-Unity/` 执行下面的命令，把 `$editor` 替换为本机的 Unity 编辑器路径。测试覆盖对局、回放、输入和本机联机。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
& $editor -batchmode -nographics -quit -projectPath "$PWD\unity" -executeMethod BuildLanClient.VerifyClient -logFile "$PWD\verify.log" | Out-Null
Get-Content .\verify.log | Select-String '_PASS|Exiting batchmode|error CS|Exception:'
```

## 日常版本管理

- 在 Unity 内移动或重命名资源，随资源一起提交对应的 `.meta`。保留 `Packages/packages-lock.json`。
- Windows DLL 及其本机构建记录由还原脚本生成，无需提交。随工程提供 Android ARM64 插件及校验记录。
- 在干净检出且尚未还原 Windows DLL 的工作区运行仓库顶层的 `npm run check`。该检查也会扫描 Git 忽略的 DLL。日常 Unity 开发可单独使用一个 Git 工作树。

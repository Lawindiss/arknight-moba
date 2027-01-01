# 灰烬交汇 · 局外界面 R2 接入记录

基线为本地 `2a9082a`，比交接稿中的 `7c486206` 更新。保留客户端的 `LanClient` 分部类、IMGUI 路由与真实回调。实现集中在大厅到对战的流程，以及干员、备战、采购、联机和禁选。评审编号表示界面和入口状态，多个编号共享同一实现。

本地审阅材料在 `AM-Unity/.local/ui-r2/`。`index.html` 包含 15 组同尺寸前后对照和 7 张补充图，`tests.txt` 保存构建和测试通过标记。`Windows/AshLAN.exe` 是完整的 Windows 测试客户端，需保留同目录文件。手动启动沿用该产品的本机资料。上述文件及 Git 补丁均在忽略目录中。

## 动作与核对结果

下表列出本次涉及的关键动作。脚本路径相对 `unity/Assets/Scripts/`，前端文件位于 `Frontend/`。角色和测试均为 Windows 客户端，触控手势仅以模拟输入覆盖部分路径。

| 评审与角色 | 动作 ID 与实际方法 | 数据、失败和返回 | 实测范围 |
| --- | --- | --- | --- |
| 01–06 本机玩家 | `Login.Enter`、`Home.ChooseOperator`、`Home.Mute`、`Profile.Avatar`。`Startup/TerminalUI.DrawTerminal`、`Hall/HallShowcase.DrawShowcase`、`HallProfile.PersistAlias` | 启动沿用真实加载进度和失败重试。读取目录立绘，切换预览不改出战，头像、代号单独保存。保存失败保留输入。 | 登录、记住代号、立绘、静音、资料通过。未注入启动或磁盘故障。 |
| 03、12–15 本机玩家 | `Home.Quick`、`Terminal.ChooseMode`、`Terminal.OpenFavorites`、`Rules.Back`。`Hall/BattleTerminal.DrawBattleTerminal`、`Hall.BeginRules`、`Hall.FinishRules` | 悬停只预览，确认按选中模式进入。收藏不占席位。地图、阵营、固定阵容、录制等在取消时回退，保存才同步。 | 五项预览、收藏、固定阵容取消、快速开战与退出通过。 |
| 07–09 本机玩家 | `Dossier.Confirm`、`Loadout.ChooseSpell`、`Loadout.SaveLoadout`。`Operators/RosterBrowser.InspectCard`、`Loadout/HallLoadout.DrawLoadout`、`SaveSelection` | 干员可用性来自实际目录。确认出战和保存技能分别写入本机偏好。两槽技能冲突时交换。返回时保留来源页。 | 图鉴、分页、搜索、锁定干员预览、档案和备战通过。 |
| 10–11 本机玩家 | `Plans.Plan`、`Plans.Save`、`Plans.Restore`、`Equipment.Append`。`Loadout/LoadoutPlanPanel.RequestPlanChange`、`FrontPlan86.Place`、`Commit`、`Hall/EquipmentDirectory.DrawEquipment` | 按实际目录查装备和材料。大厅只读，配装上下文可更改当前草稿。保留名称、数量、唯一和互斥校验。切换前确认，恢复推荐保留个人槽。 | 滚动、筛选、材料、空方案、重复鞋、草稿保护、三槽保存重读及训练应用通过。 |
| 16–17 本机玩家 | `Pick.ChooseOperator`、`Pick.Back`、`Pick.Confirm`。`Deployment/PickPanel.DrawPickPage`、`Hall.PreviousPage`、`Deployment/MatchLoading.DrawMatchLoading` | 根据地图规格生成队列，单挑仅两席。取消选人还原进入前的选择，出战交给原部署流程，加载依据客户端状态。 | 单挑取消、5v5 选人、加载、结束及回厅通过。 |
| 18–24 房主与客机 | `Network.Join`、`Create.AI`、`Seat.Submit`、`Ready.Toggle`、`Ready.Start`、`Room.Monitor`。`Rooms/NetworkSetup.ConnectRoom`、`DrawCreatePanel`、`Rooms/LobbyPanel.DrawLobbyActions` | 保留邀请原文。校验失败不发请求。上限由通道能力决定，网页互通才出现 AI 设置。席位编辑和准备等待房间回执。 | 无效邀请拦截、本机回环建房、客机加入、准备及含九名客机的监控流程通过。未接公网服务。 |
| 25–27 房主与队员 | `Draft.Preselect`、`Draft.Ban`、`Draft.Back`、`Leave.Confirm`。`Deployment/DraftPanel.DrawDraft`、`Rooms/LobbyPanel.ShowLeave`、`DrawLeavePrompt` | 按当前席位和阶段读取阵营、身份及权限。取消本轮禁选与自行离开分开，确认时再次检查权限。保留单机分路限制和现有最终确认。 | 本机原生房预选、禁用、取消及回房通过。网页端、完整换位与断线后的确认待复测。 |
| 28–37 本机玩家 | `Practice.Special`、`Trial.Operator`、`Result.Exit`。`Deployment/ModeGallery.DrawPracticeGallery`、`Battle/Match/PostMatch.cs` | 训练和试炼保留已有初始化与返回。赛后使用真实结束事件和战绩数据，沿用现有高级战绩与导出。 | 专项训练、推演进退、试炼入口、基础结算回厅通过。合约战报导出及高级战绩各分支未逐项复测。 |
| 38–42 本机玩家 | `ReplayList.PlayItem`、`ReplayControls.Speed`、`Workshop.Layer`。`Replay/MatchReplay.DrawReplayLibrary`、`Maps/MapWorkshop.DrawWorkshop` | 使用本机录像和实际地图，保留播放工具、分库、图层编辑与离开确认。 | 工坊图层、本机录制及回放视角、速度与退出通过。训练录像兼容与无效地图另验。 |
| 43–48 本机玩家 | `Settings.Category`、`Display.Mute`、`LocalData.Remember`。`Settings/HallPreferences.DrawPreferences`、`Startup/TerminalUI.ReturnToTerminal` | 保留五类设置和平台判断，静音、录像及自动出装复用原状态。触屏编辑器保留原按键和碰撞规则。 | 桌面设置分类、静音和本机登录通过。触屏布局与软键盘待真机验证。 |

49–50 仍属概念。没有新增社交、排位、3v3、交易、奖励或评审直达功能。局内 HUD、技能实现、战斗配置、协议、存档格式、场景、启动器均不在此次修改内。

## 构建与实测

仓库指定 Unity `2022.3.62f3c1`。本机可用的是 `6000.3.19f1`，因此在独立工程副本中构建 Windows x64。仅测试副本调整了编辑器版本，移除编辑器 MCP 包并显式保留其物理和截屏依赖。工作树的版本、包清单和锁文件保持原样。

`BuildLanClient.Windows` 构建通过。按[客户端界面验收](../../unity/README.md#客户端界面验收)使用 `-lobbySmoke <独立截图目录>`，以下 12 次均输出与实际尺寸一致的 `LOBBY_PLAYER_PASS`。

| Windows 窗口尺寸 | 追加参数，每项各运行一次 |
| --- | --- |
| 1600 × 900 | `-terminalSmoke`、`-portSmoke -portPlans`、`-skySmoke`、`-lobbyOnly`、`-hallFlowSmoke`、`-battleExitSmoke` |
| 1280 × 720 | `-menuToolsSmoke`、`-trainingExitSmoke`、`-monitorSmoke` |
| 1024 × 768 | `-skySmoke` |
| 844 × 390 | `-terminalSmoke` |
| 900 × 405 | `-skySmoke` |

此轮覆盖 Windows 功能和布局。离屏运行有 D3D11 时间戳提示，不据此判断帧率或输入延迟。正式版本仍需使用项目锁定的编辑器、Android 真机和实际中继及网页服务复验，重点检查触屏红方末行、软键盘遮挡、弹窗穿透、连接中断和角色权限。

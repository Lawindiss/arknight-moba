---
name: ashlan-operator
description: 在 arknight-moba 的 AM-Unity 新增或修改干员时，按属性含义、字段路径、干员或技能 ID 查找基础数值、成长、资源、射程、技能与天赋参数的定义和投影。用于选用已有模块、接入特殊机制、同步 Unity 资源、改参和回归。
---

# AshLAN 干员制作

从仓库根目录运行下列命令。先读根目录 `AGENTS.md` 和相关目录说明。遵守用户的分支、提交、PR 和验收分工，保留工作区已有修改。以团队最新 main 为起点，遇到同一干员的上游修改先核对差异。重构保持数值和触发时序，平衡调整另行确认。

## 先定位参数

在可信工作副本的仓库根目录运行。新干员还没注册时，省略最后的 ID，从全库查同类示例。第二个参数可用已有的 `ownerId`、`skillId` 或 `talentId`。仅查一个干员全部基础字段时用 `base`，查一条技能所有字段用 `'*'`。

```powershell
$lookup = '.agents/skills/ashlan-operator/scripts/lookup.cjs'
node $lookup 普攻射程 mon3tr
node $lookup 施法距离 kaltsit
node $lookup 生命上限 viviana
node $lookup base chen
node $lookup 无蓝条
node $lookup 额外攻击力加成
node $lookup 'mechanics201.pet.deployRange'
node $lookup 段数 chenAbsoluteSlash
node $lookup '*' amiyaGuardNight
node $lookup '*' eyjaVolcano
node $lookup 'shared.modeOverrides.unity.skills[2].springRide.guard.baseDamage'
node $lookup 治疗曲线
```

读取 `file + source` 定位唯一填写处。`targets` 是该干员编译结果内直接投影的路径，`limits` 是基础值合法区间，`behaviors` 是待核查的行为文件。查询工具读取本分支的 `Catalog.cjs` 和源 JSON。未限定 ID 时每个字段最多展示两个例子。中文只覆盖常见含义，查不到先用英文名、模块名或完整路径。`count: 0` 表示已注册但在当前定义中没有样例。最终生效值还需追踪派生、模式覆盖、装备和状态。

`reference` 标识经引用找到的来源，`definedBy` 标识声明它的条目。核对引用在实际结算中的用途，避免在当前天赋重复定义。模式层的技能与天赋按槽位覆盖，普通数值数组整组覆盖。遇到 `note` 或 `effectiveSource` 先核对最终逻辑。例如耀骑士临光在非标准局的落地护盾取 `skills[2].mechanism.values.nonStandardShield`。

| 策划需求 | 优先查找 | 容易误用之处 |
| --- | --- | --- |
| 一级面板、成长、蓝条类型、普攻距离 | `base`、`resourceKind`、`formRanges`、`baseBindings` | 生成的顶层 `range`、当前血蓝、召唤物射程均有独立用途 |
| 技能的目标、代价、数值和时序 | `targeting`、`cost`、`damage`、`timing`、`sequence` 等 | 逐级、逐段和英雄成长数组要按实际索引区分 |
| 天赋、共享资源与跨技能联动 | `talents`、`shared`、`sharedBindings`、`derive` | `modules.references` 只校验依赖，不会替代读取 |
| 仅部分模式不同 | `shared.modeOverrides` 的对应层 | 不将模式特例覆盖到基础表，必须测试默认模式和目标模式 |
| 无法用现有模块实现 | [机制接入](references/mechanisms.md) | 优先组合已有参数。新语义才新增字段，独立状态机单独实现 |

## 1. 建立可验证的规则表

1. 从需求提取触发事件、施法门槛、目标与阵营、消耗、冷却起点、快照时机、伤害与治疗、装备交互、叠层上限、结束与打断、阵亡与复活、AI、表现事件。标出单位、等级来源、默认值、有效零值和模式差异。
2. 运行只读检查。将 `chen` 换成目标 ID。去掉 ID 查看全表字段使用次数及示例。
   ```powershell
   node .agents/skills/ashlan-operator/scripts/inspect.cjs . chen --strict
   node AM-Unity/tools/build-skills.cjs --index
   ```
3. 阅读 [字段选择与单位](references/fields.md) 和 [机制接入与测试](references/mechanisms.md)。先查同语义字段及现有行为模块。核对代码最后一次覆写、模式配置和实际结算。说明文字和旧配置只能作为线索。记录与实测不一致的内容，优先保留既有结算。
4. 需要与原版比较时，先在未改动的可信基线执行 [回归说明](references/mechanisms.md#回归)。对新增玩法先写出预期伤害、时间和目标选择的实例。

## 2. 维护唯一来源

- 每人一份 `AM-Unity/game/skills/operators/<ownerId>.json`。新增干员先在 `game/lan-config.json` 的 `heroes` 注册标识、模型和启用状态。在同名定义的 `base` 写完整基础属性，并注明 `resourceKind`。按[基础属性规范](references/fields.md#基础属性)接通射程、形态和模式差异，再生成运行配置。检查 `unity/Assets/Resources/FrontEnd/Roster.json`、选人、训练、解锁、AI 池、推荐装备、头像、图标、音效以及联机白名单。不要把测试用的解锁写回产品配置。
- 保留 `key` 和天赋 `id`。为每条主技能、额外技能、每个形态的技能和天赋分配全局唯一的 `skillId` 或 `talentId`。使用稳定的英文语义名，例 `chenAbsoluteSlash`。换键、换槽、改名都保留原 ID。使用 `maxRank` 表示可学等级，分开检查英雄等级、被动等级和技能等级。
- 通用数值放 `modules`。同一含义只写一份，用 `derive`、`mechanism.bind`、`mechanism.links` 和 `modules.references` 传递已有值。跨技能资源及模式差异放 `shared`。全库检索同类效果，用现成参数和模块组合。出现无法表达的新语义时加有单位的参数、校验、独立行为模块、实际读取与改参测试。
- 修改 `game/skills/shared/Runtime.js` 或 `game/skills/behaviors/*.js` 中的真实结算。干员的 `behaviors` 列出相关文件。爱国者沿用 `game/patriot/patriot.js` 和 `PatriotRules.cs`。保留无 require 的离线 VM、联机协议、Unity 平台宏与资源 GUID。只改 `lan-core.cjs` 中标记以外的公共逻辑或模块接入点，标记内代码由构建生成。
- 按[干员文案 Skill](../ashlan-operator-text/SKILL.md)编写正文、模式差异和摘要。所有可调数字必须绑定实际结算字段。逐项验证主动、被动、形态、额外动作、增益、黄字和档案。
- 修改事件时一并核对客户端反序列化、瞄准预览、HUD、音画、回放和训练副本。用事件中的末段标记、实际半径和计时驱动表现。对旧回放提供兼容读取。

- 改动射程、宽度、半径、角度、消耗、充能或二段机制时，同步[技能选中时的预览](references/mechanisms.md#技能选中时的预览)。检查本局实际读数、黄字、轮廓、命中数和两种输入方式。覆盖修改与恢复，保留大厅和旧录像的独立状态。

## 3. 构建和验收

```powershell
node AM-Unity/tools/build-skills.cjs
node AM-Unity/tools/build-skills.cjs --check
node .agents/skills/ashlan-operator-text/scripts/check.cjs
node .agents/skills/ashlan-operator/scripts/inspect.cjs . --strict
node --test .agents/skills/ashlan-operator/scripts/lookup.test.cjs AM-Unity/tools/tests/operator-base.test.cjs
node --test --test-concurrency=3 AM-Unity/tools/tests/*.test.cjs
git -c core.whitespace=cr-at-eol diff --check
git status --short
```

只用 Unity 2022.3.62f3c1 做编辑器或实机检查。对改动字段至少验证默认、非默认、边界和非法输入。优先从源 JSON 改值后编译进单个测试对局，断言最终事件、数值、持续时间、资源扣除及恢复。不要只检查字段存在。恢复默认值后跑整套对照。核对 `Match/Config.bytes` 的英雄数据与主机相同，保留两端独立地图。`Match/Core.bytes` 和 `lan-core.cjs` 应逐字节一致。

交付时写清干员与机制范围、复用和新加字段、保留的历史差异、实测证据、未覆盖分支及需要 Unity 实机验收的项目。未经授权不提交、推送或发 PR。

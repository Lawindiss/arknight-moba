---
name: ashlan-operator
description: 在 arknight-moba 的 AM-Unity 中新增或修改干员、技能、天赋、变身、召唤、支配、连段、预览与说明，提取硬编码数值，核对对战服和 Unity 的数值与表现时使用。用于选择可复用字段、接入特殊机制、生成资源、改参验证和回归。
---

# AshLAN 干员制作

从仓库根目录运行下列命令。先读根目录 `AGENTS.md` 和相关目录说明。遵守用户的分支、提交、PR 和验收分工，保留工作区已有修改。以团队最新 main 为起点，遇到同一干员的上游修改先核对差异。重构保持数值和触发时序，平衡调整另行确认。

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
- 用简明中文按触发条件、目标和范围、效果与段数、持续与结束、资源和冷却的顺序写 `desc`。优先引用字段生成数字，明确每段或总量、基础或额外攻击力、物理或源石技艺或真实伤害。把摘要关联到稳定 ID。人工检查手写示例、特殊模式文案及前端覆盖。
- 修改事件时一并核对客户端反序列化、瞄准预览、HUD、音画、回放和训练副本。用事件中的末段标记、实际半径和计时驱动表现。对旧回放提供兼容读取。

- 改动射程、宽度、半径、角度、消耗、充能或二段机制时，同步[技能选中时的预览](references/mechanisms.md#技能选中时的预览)。检查本局实际读数、黄字、轮廓、命中数和两种输入方式。覆盖修改与恢复，保留大厅和旧录像的独立状态。

## 3. 构建和验收

```powershell
node AM-Unity/tools/build-skills.cjs
node AM-Unity/tools/build-skills.cjs --check
node .agents/skills/ashlan-operator/scripts/inspect.cjs . --strict
node --test --test-concurrency=3 AM-Unity/tools/tests/*.test.cjs
git -c core.whitespace=cr-at-eol diff --check
git status --short
```

对改动字段至少验证默认、非默认、边界和非法输入。优先从源 JSON 改值后编译进单个测试对局，断言最终事件、数值、持续时间、资源扣除及恢复。不要只检查字段存在。恢复默认值后跑整套对照。核对 `Match/Config.bytes` 的英雄数据与主机相同，保留两端独立地图。`Match/Core.bytes` 和 `lan-core.cjs` 应逐字节一致。

交付时写清干员与机制范围、复用和新加字段、保留的历史差异、实测证据、未覆盖分支及需要 Unity 实机验收的项目。未经授权不提交、推送或发 PR。

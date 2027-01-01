# 干员技能配置

本目录负责 `AM-Unity` 的对战和 Unity 规则。仓库顶层的旧网页工程独立维护。新增干员请先读[制作 Skill](../../../.agents/skills/ashlan-operator/SKILL.md)、[字段与单位](../../../.agents/skills/ashlan-operator/references/fields.md)和[机制接入示例](../../../.agents/skills/ashlan-operator/references/mechanisms.md)。

## 从哪里改

| 改动 | 入口 |
| --- | --- |
| 调整技能、天赋、模式数值或文案 | [operators](operators) 中对应干员的 JSON |
| 添加通用参数、合法性检查或旧协议投影 | [Catalog.cjs](Catalog.cjs) |
| 等级取值、弹道、冷却、段数与权重、成组落点 | [shared/Runtime.js](shared/Runtime.js) |
| 组合即时效果 | [StandardCasts.js](behaviors/StandardCasts.js) 和 `effects` 数组 |
| 形态、召唤、支配和其他独立状态机 | 定义里的 `behaviors` 对应 [behaviors](behaviors) 文件。爱国者沿用 [独立脚本](../patriot/patriot.js) |
| 模式差异 | `shared.modeOverrides`，并核对 `LocalMatch.js.txt`、`SpringRules.cs`、`BattleBuffs.cs` 和 `TooltipText.cs` |

例如把陈 R 改成四段测试时，在 [chen.json](operators/chen.json) 找到 `chenAbsoluteSlash`，修改 `modules.sequence.tickCount`，核对首段时间、间隔和技能持续时间。陈的前三段按物理包逐段结算，最后一段切换成技艺包。改变段数会改变总量。左乐 R 用 [zuole.json](operators/zuole.json) 中的 `finalWeight` 分配总伤害，改变段数保持该次总量。两个例子的改参测试见 [skill-modules.test.cjs](../../tools/tests/skill-modules.test.cjs)。

## 生成与校验

在仓库根目录执行。构建器会更新主机与 Unity 的英雄数据、爱国者独立定义和两份内核。保留两端各自的地图。不要手工编辑 `lan-core.cjs` 中的 `skill-source` 标记区或直接修改 `.bytes`。

```powershell
node AM-Unity/tools/build-skills.cjs
node AM-Unity/tools/build-skills.cjs --check
node AM-Unity/tools/build-skills.cjs --index
node .agents/skills/ashlan-operator/scripts/inspect.cjs . chen --strict
node --test --test-concurrency=3 AM-Unity/tools/tests/*.test.cjs
```

`--check` 和 `--index` 均为只读。前者校验定义、规则和生成物，后者按全局稳定 ID 列出源路径、组别、旧键、等级与行为模块。编译阶段还检查试炼替换位置和替换后的语法。运行中热改、回滚和导出属于后续工具阶段。

需要比较旧版本时，把 `$baseline` 指向同一团队基线中未改动的 `AM-Unity` 目录。仅对可信代码运行对局脚本。

```powershell
node AM-Unity/tools/build-skills.cjs --baseline $baseline
$record = Join-Path $env:TEMP 'ashlan-skill-baseline.json'
node AM-Unity/tools/skill-sweep.cjs --record $baseline > $record
node AM-Unity/tools/skill-sweep.cjs $record AM-Unity
```

## 迁移范围和复核重点

本轮基于团队 main `2a9082ad`，覆盖 46 名干员的 138 条常规技能、9 条形态技能、4 条额外技能和 68 条天赋。保留旧键和槽位，新增 219 个稳定 ID。优先审核定义、行为模块和测试。内联后的两份单文件脚本包含相同的生成内容，差异行数较多。

- 已有协议字段和实际结算数值分开核对。锏 R 的显示范围保留 21.33，位移和 AI 采用完整精度。耀骑士临光在非标准模式的旧投影为 28%，原结算为 25%，按模式分别保留。阿斯卡纶的 Unity 闪避与回血说明改为读取实际配置。
- 检查模式覆盖后的文本。151 条技能与 67 条带数值的天赋使用模板，逻各斯「咒言相生」只有机制说明。手写例子、部分历史摘要和试炼合约说明仍要人工核对。基础规则、装备、寻路、部分 AI 决策、旧回放兼容值和纯表现时间仍在代码中。
- 对局回归覆盖逐级施放、典型受击与普攻场景。另有专项测试覆盖改参后的零值、低血、切换形态、重构体、召唤、支配、试炼和不同 tick。通用场景不能证明每个参数在全部条件下一定触发。
- 实机验收优先检查 PC 与 Android 的技能按键和瞄准，陈与左乐的末段音画，斯卡蒂连段和旧回放，艾雅法拉骑乘，血魔大君支配后恢复，凯尔希召唤、两项试炼、房间与本地训练的 HUD。使用工程指定的 Unity 版本验收。

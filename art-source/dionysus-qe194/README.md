本适配器按用户最新订正处理：Q／E 恢复 v1.9.3，R 保留 v1.9.4 原始素材并匹配真实范围。Q 不扩大。

- `patch.js` 导出 `patchRuntime(source)`、`assets()`、`BEGIN`、`END`、`block()`；在 Support VFX 之后安装。没有新资源，`assets()` 返回空数组。
- Q／E 使用当前脚本仍保留的 `cullFactory173` 和原 cull 登记；普通攻击、R、其他角色继续原来的 1.9.4 链。`source-proof.json` 记录实际 v1.9.3 文件与保留构造片段的哈希。
- R 仅调整持续 field-loop 的 `phatm2_skill_03_prison_01` 原粒子和 6 个普通网格。范围来自相同 owner、field ID 的权威 `snapshot.fields23.r`，消失、死亡或退局后不沿用其他施法。原 range／music、命中瞬间、材质、UV 和动画保留。
- `compile.cjs` 用原 `ground_ring_01` 的真实几何、Transform、Animator 测量地面圆半径；只扩大 native XY 地面轴，native Z 高度维持原 R 组尺度，避免同时变高。测量原地面圆的 Z 上界保证整个圆不埋入地图。
- CPU 工具 `tools/test-dionysus-qer194.cjs` 支持 `--game`、`--expected-sha`、`--installed`、`--out`。默认仅在内存构建候选；`--installed` 要求输入已含完全相同作者块。真实画面须另跑 PC／手机、双方 Q／E／R，不把 CPU 通过写成视觉验收。

不修改规则、数值、配置、地图、碰撞、音效、版本或生成后的 game 文件。

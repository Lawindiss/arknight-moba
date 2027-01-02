# 乌尔比安骨骼动画试验

在桌面端对局或训练中按 **F6**，可在乌尔比安的骨骼动画和原版显示之间切换。默认使用骨骼动画。开关只在当前战场有效，同时影响己方和敌方乌尔比安。资源不完整、运行库无法读取数据或着色器不可用时，本局回退到原版并输出警告。

## 动作和计时

| 对局动作 | Spine 动作 | 说明 |
| --- | --- | --- |
| 待机、备用姿势 | `Idle` | `Idle2` 首尾脚位不同，暂不循环 |
| 移动 | `1_行走衔接` | 这段包含锚和锁链轨道，`Move` 单独播放时武器分离 |
| 普攻 | `Attack` | 沿用对局前摇、命中及后摇进度 |
| Q、E、R | `Skill_1_Loop`、`Skill_2_Loop`、`Skill_3_Loop` | 保留当前三个槽位的动作映射 |
| 死亡 | `Die` | 复活或回放跳转时清理上一段混合 |

`Battlefield.DrawPose` 继续通过 `OperatorMotion` 和脚步距离计算进度。`UlpianPose` 直接把这份进度映射到时间轴。待机和走路之间混合 100 到 120 毫秒，攻击或施法回到移动、待机时混合 80 毫秒。开始攻击、施法、死亡时立即切换。Spine 事件不触发伤害、投射物或音效。

旧精灵仍为悬停轮廓、镜像和回退提供贴图。骨骼显示期间隐藏旧精灵及旧待机网格。角色根节点继续控制脚底、方向、受击染色、透明度和层序。每个角色独立采样骨骼，同一战场共享纹理、材质、骨骼定义及网格计算缓冲区。

## 资源来源

- `Assets/Resources/UlpianSpine` 下的资源来自 `乌饼干 (1).rar` 根目录的 `char_4145_ulpia` JSON、图集与 PNG。源 JSON 的 SHA-256 为 `85ea29197671cf8995eea97762ef222cee8300d99c0d0e087805eee82940af15`。
- 运行时副本将 `skeleton.spine` 从 `3.8.75` 标记为 `3.8.99`，清空了导出者电脑上的音频路径。这是本次试验的兼容处理，文件仍来自 3.8.75 导出。替换资源时优先从原工程用 3.8.99 重新导出并复测。
- `UlpianTexture.bytes` 是原始预乘 Alpha PNG。`UlpianAtlas.txt` 保留图集的页名、区域和旋转。单页纹理在运行时加载，着色器只对额外染色做预乘。
- 本地 UPM 包 `com.ashcrossroads.spine-csharp-3.8.0.tgz` 包含 [Spine C# 3.8 源码](https://github.com/EsotericSoftware/spine-runtimes/tree/8b4844bd4b193ba9e54487ed397a777993cbad56/spine-csharp/src)、独立程序集定义、Unity 元数据和原许可。随客户端保留 `Assets/StreamingAssets/Spine-Runtimes-LICENSE.txt`。包版本是本项目的标识。请避免重复导入第二份 Spine C# 运行库。

## 验证

1. 用项目指定版本打开 `AM-Unity/unity`，运行菜单 **Ash → Tests → Ulpian Spine**。成功时日志里会出现 `ULPIAN_SPINE_OK`。测试涵盖各槽位、连续采样、脚步移动、暂停、跳转和独立角色状态。
2. 选乌尔比安进入训练，交替走停、转向、攻击，依次测试 Q、E、R、受击、死亡和复活。按 F6 对照原动画，观察脚底位置、锚和锁链、特效时机及旧待机网格是否重复显示。
3. 在 Windows 客户端重复上述操作。用 Profiler 对比相同场景下的 CPU、渲染耗时和 GC。离屏姿势数不能代表整局帧率。

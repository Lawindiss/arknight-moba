# 左乐 E 原版护盾显示

这是只读快照驱动的客户端适配器，不改护盾量、伤害、地图或协议。

- 原 `zuole_s_2[shield_core]` 同时派生 `zuole_shield_front_01` 与 `zuole_shield_02`。`SwitchableBackEffect` 在角色实际使用背面立绘时，以 `zuole_shield_back_01` 替代正面版本；不是叠两套完整护罩。
- 前/背罩从脚点定位，保留原环形 mesh、UV、顶点色、CustomData、材质、排序及 Animator 曲线。`02` 使用选中 default Skin 的 `SPECIAL_0`，由实际显示的 `F_Hip`／`B_Hip` 骨位定位。原 prefab 根的编辑器摆放位置由原 spawn 挂点覆盖；子节点 TRS 不变。
- 尺寸与朝向使用 `displayRawSpineLinear × inverse(nativeRendererFromSkinRoot × SkeletonDataAsset.scale)` 的完整线性基，保留 `.27` 原父级缩放与 `.01` SkeletonDataAsset 比例。位置遵循原 spawn：前/背罩根位置覆盖为实际显示角色脚点，不重复套用 Skin 平移或显示模型的 bottom/centerX；`02` 根位置由实际骨点覆盖。不是按截图移动固定像素。
- `LAN.snapshot.units` 中可见、存活的左乐，且 `buffs.zuole1.t>0 && shield>0` 才持有护罩。金额只驱动透明度乘数 `.55 + .45 × clamp(shield/(maxHp*当前E等级护盾比例))`；不重染原纹理或改原 RGB。破盾时不等攻击强化结束，立即释放。
- 当前 MOBA 的左右镜像不等于原版背面立绘；仅实际显示的 B_Hip rig 选择背面罩。隐藏单位从可见快照消失后立即清理，不查完整服务器单位。
- 原 E 施放、武器和强化光效保留。只包装 `nSignature10` 排除左乐 E 的旧 `char_zuole_03` 横向刀光签名；其他技能及干员不变。没有新造球体、贴图、灯、头顶资源条。

## 生成与核验

显式原资源重提取需要本机原 AB、UnityPy 和既有 manifest schema；普通 CI 只读已经保留的作者源，不要求这些本机原档。

```powershell
python art-source/zuole-shield194/export_native.py
node art-source/zuole-shield194/compile.cjs
node tools/test-zuole-shield194.cjs --game=<实际游戏目录>
```

`patch.js` 导出 `patchRuntime(source)`、`block()`、`BEGIN/END`、`MARK_BEGIN/MARK_END`、`assets()`。首次仅在 `initClient23();` 前插入一个 block；重复应用精确替换该 block。资产以 PNG 内容 SHA256 命名。

`window.__ZUOLE_SHIELD194.status()` 提供实际 owner、互斥 prefab、骨位、原层排序、真实盾量、剩余 E 时间、矩阵、实例几何 bounds 与资源数量，供独立 GPU 探针检查。CPU 不代表最终视觉通过；实际白地、手机、移动与首放仍须硬件截图核对。

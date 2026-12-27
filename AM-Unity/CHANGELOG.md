# 灰烬交汇 · Unity Windows 单机版 2.5.5

2026 年 12 月 27 日。本次提交对应本机已交付的 Windows x64 单机包，基于 PR #12 的 `2ee32bea`。PR #13 的公网与移动端改动在另一条开发线上。请从这个分支的 `AM-Unity/unity` 打开工程。README 中的「移植预览 02」记录早期情况，本版的启动和构建步骤见下文。

## 单机内容

- 干员编成支持 5V5、1V1、海克斯、特雷西斯与血魔大君试炼。新档可选 42 名干员，两名 BOSS 通过试炼解锁。
- 单挑默认使用「拉特兰·天律长廊」。终端设置可切换外观。血魔大君试炼固定使用猩红长廊。
- 「装备 / 配装」支持每名干员三套方案。每套可存 1 至 6 件，支持替换、移除、调整购买顺序和复制旧方案。
- 修正单机普攻恢复时间和 14 名干员的近战群伤判定。补刀及击杀显示个人龙门币收入。
- 补齐耀骑士临光与望的大招预警、落地和取消表现。补回主动装备音效，避免重复播放及静音后补播。
- 默认按 J 切换建筑射程显示。若改键冲突，优先响应技能。

## 从干净检出构建

使用 Unity 2022.3.62f3c1、Python 3.9 或更高版本及 64 位 MinGW-w64 GCC。Windows 本机插件按工程原有规则还原。先关闭编辑器，在仓库根目录运行以下 PowerShell 命令。将 `$editor` 设置为 Unity.exe 的完整路径。

```powershell
Set-Location AM-Unity
python -B native/unity-match/restore.py --platform windows
if ($LASTEXITCODE -ne 0) { throw 'Native restore failed' }
python -B native/unity-match/restore.py --verify-only --platform windows
if ($LASTEXITCODE -ne 0) { throw 'Native verification failed' }
& $editor -batchmode -nographics -quit -projectPath "$PWD/unity" -executeMethod BuildLanClient.OfflineWindows -logFile "$PWD/build-pc.log"
```

构建输出为 `unity/Builds/Windows-Offline-2.5.5`。若目标目录已存在，脚本会停止以保护原有文件。启动时保留整个目录，运行 `AshLAN.exe`。快速检查可在 `AM-Unity` 下运行 `node --no-maglev tools/tests/unity-port254.cjs`。部分对照测试还需要旧版 2.5.4 数据。

## 验证范围

本机发版通过 25 项检查。解压验证覆盖 191 个游戏文件及 1 份更新说明。已确认无参数启动至登录界面。前端、BP、海克斯、部署和团战另由解压客户端完成定向回归。

- 当前 5V5 使用 Unity 现有场地。旧标准圣堂地图还在适配。
- 训练时敌方 AI 可能主动交战。连续受控后若停步，请在控制结束后重新点地。
- 部分持续特效仍有差异。不能从单台设备的测试推断所有配置的性能。
- 安卓、公网联机和重连不在本次单机验收范围。

本机 ZIP 大小为 444,100,421 字节，SHA-256 为 `d075dbd440c96d6a6bc94baef92582ca7ce1d4c768f9baf398c1c50cb17ff691`。此值用于识别已交付文件，重新构建时生成的压缩包可能不同。

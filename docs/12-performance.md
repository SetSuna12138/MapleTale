# 性能预算与遥测

> 新增内容必须对比基线，不能退化超过 10%。性能敏感改动要在提交说明里写清分配情况。

## 1. 帧预算（60 FPS = 16.6 ms）

| 项 | 预算 |
|---|---|
| 主线程逻辑 | ≤ 5 ms |
| 渲染 CPU | ≤ 6 ms |
| GPU | ≤ 12 ms |
| Cell 切换 | 加载工作占用主线程 ≤ 2 ms/帧，切换期间整帧耗时 ≤ 33 ms |
| GC Alloc | 战斗中 0 B/帧 |
| Draw Call | 1500–3000 |
| 同屏敌人 | ≤ 20 |
| 运行时内存 | 6–8 GB |

## 2. 规则

美术资产按[分级预算与 LOD](art/14-performance.md)核算单件和同屏开销，正式验收仍需满足本页整帧与基线要求。

- 热路径禁止 LINQ、字符串拼接、装箱、每帧 `new`。
- 频繁对象必须池化：特效、子弹、掉落物、UI Item。
- `Camera.main` 缓存，不在 `Update` 里找。
- Unity 物理 Fixed Timestep 目标为 1/60 秒。Fusion 模拟单独核对 60 tick/s，玩家在每个网络 tick 只推进一次移动。
- AI 分帧更新，不所有敌人同一帧跑。
- 每两周跑一次完整性能采样，记录基线。
- 新增内容必须对比基线，不能退化超过 10%。

M2 用同一台基线 PC、1080p 和相同画质，在独立 Build 中关闭 Deep Profiling，依次经过 3 个相邻 Cell。从每次开始加载采到激活完成，记录最慢整帧和该段内加载工作占用主线程的最大值，并随结果记录硬件、画质和构建版本。两个指标分别对照上表。

分开记录新进程首次跨界和后续折返。查看主线程 `EarlyUpdate.UpdatePreloading` 下的资源整合，以及触发加载、场景注册和激活的其他调用栈。嵌套采样只计一次，`WaitForTargetFPS` 是限帧等待。单个 marker 用于对比变化，完整预算仍需核对同帧其他加载工作。另记录从请求到可站立的经过时间。GC 采样应区分加载中、已放行和卸载后的稳态。

在 CPU Timeline 中搜索 `Maple.Cells`。`RequestLoad`、`RequestUnload` 可能包含首次 `LoadStep`、`UnloadStep`。后续步骤按实际执行帧记录，排除协程等待。用 `Register`、`Ground`、`Confirm`、`Complete`、`Objects` 分别定位场景注册、地面检测、确认、完成回调和格内对象切换，并核对同帧的 Unity 与 Fusion 调用栈。

## 3. 遥测与崩溃上报

- 开发期记录：帧率、内存、加载耗时、网络 RTT、掉线率。
- 关键事件：开局、死亡、任务完成、退出。
- 崩溃上报用 Unity Cloud Diagnostics 或 Sentry（二选一）。
- 遥测不采集个人隐私数据。
- 发布包可关闭详细日志，但保留崩溃上报。

## 相关文档

- [07-combat.md](07-combat.md)：AI 与同屏敌人
- [08-world.md](08-world.md)：流式加载预算
- [10-art-audio.md](10-art-audio.md)：渲染与美术预算
- [../plan/roadmap.md](../plan/roadmap.md)：性能验收标准

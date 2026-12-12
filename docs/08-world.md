# 世界与流式加载

> 做场景、区域、地形、刷怪与加载逻辑前先读本文。世界观与美术基调见 [01-product.md](01-product.md) 与 [10-art-audio.md](10-art-audio.md)。

## 森林场景制作

三格共用世界坐标，沿 +Z 从出生点向北。可以单开一格，也可以用 Open Scene Additive 同时查看相邻两格。摆放前先把目标场景设为活动场景，新增的地形、碰撞和装饰放在该场景的 `WorldRoot` 下。保持根节点的位置不变，避免接缝错位。

| 场景 | 范围与参照 | 要留出的可行走地面 |
|---|---|---|
| [A · Cell_Forest_01](../Assets/_Project/Scenes/Cells/Cell_Forest_01.unity) | 出生地、隧道，北端 Z=50 | Z=0，X=−3、0、3、6 |
| [B · Cell_Forest_02](../Assets/_Project/Scenes/Cells/Cell_Forest_02.unity) | 拱门，Z=50–95 | Z=54，X=−2、0、2 |
| [C · Cell_Forest_03](../Assets/_Project/Scenes/Cells/Cell_Forest_03.unity) | 双石柱，Z=95–140 | Z=99，X=−2、0、2 |

- 当前地面顶面 Y=0。换地形时，表中各点要有属于本场景的非触发碰撞体，层为 Default 或 World。检测从出生点上方 2 m 或 B、C 的 Y=2 向下 3 m，要求地面法线 Y 分量大于 0.7。主机开房时也会检查 B。
- C 的门板由 [CellStreamingState](../Assets/_Project/Content/Prefabs/CellStreamingState.prefab) 在运行时提供。为中心位于 (0, 2, 115)、宽 6.6 m、高 4 m 的门板留出通道，避免再放静态门板或堵路的碰撞体。
- 保存后可运行 `Tools/Project/Validate Assets` 检查配置。试玩时只打开 [Bootstrap.unity](../Assets/_Project/Scenes/Bootstrap.unity)，进入 Play Mode 后点 Host。沿 +Z 经过两条接缝，开门后折返一次，核对地面、门和返程视野。

## 1. WorldStreaming 模块

**三格灰盒**沿 +Z 延伸。A 为整局的出生与重入点。主机按需求从 A 向前补 B、C，折返时先卸 C 再卸 B。C 有人或未结算活动时也保留返回 A 所需的 B。两条接缝分别放行，加载 C 时仍可在 A 与 B 间往返。队伍距离提示留到探索试玩阶段。

以下是完整区域的设计目标。

- Cell 尺寸 256–512 m（宏观 Cell 以 512 m 为主，密集区可拆 256 m 子块）。
- 长期世界规划为 2–4 km²、8–16 个宏观 Cell。Demo 以完整可玩的区域数验收。
- 常驻 Bootstrap + additive Cell。
- 主机决定激活 Cell，客户端跟随。
- 队伍锚点：玩家之间最大距离 150–250 m，超出提示/传送。
- 连续切换 Cell 时，加载工作占用主线程 ≤ 2 ms/帧，切换期间的整帧耗时 ≤ 33 ms。采样方式见 [性能预算](12-performance.md)。
- 预取：按玩家速度和朝向提前加载 1 个 Cell。
- 滞回：进入/离开使用不同阈值（进入 1.0×，离开 1.3×），避免边界抖动。
- 战斗中的 Cell 不允许卸载。
- 晚加入：同步已加载 Cell + 世界状态快照。

[ForestRoute.asset](../Assets/_Project/Content/Config/ForestRoute.asset) 保存三格路径、两条接缝、四个出生位置及落脚采样。沿 +Z 前进至预取线时加载下一格。未放行时跑动和闪避停在等待线，允许立即折返。落脚点在目标场景内检测，A 检查四个出生点，B、C 分别在 X=−2、0、2 m 取样。地面层允许 Default 与 World，排除触发器和其他场景的碰撞。全部位置单位为米。

| 接缝 | 预取 Z | 等待 Z | 边界 Z | 落脚检测 Z | 全队退到此 Z 以南才可卸载 |
|---|---:|---:|---:|---:|---:|
| A → B | 38 | 49.4 | 50 | 54 | 34.4 |
| B → C | 83 | 94.4 | 95 | 99 | 79.4 |

A 的平面采用顶面为 Y=0 的盒碰撞。B 北墙移到 C 北端，C 覆盖 Z=95–140 m，石门位于 Z=115 m。石门沿用 `NetworkDoor`，状态跟随本局跨格对象。C 未就绪或卸载时门板和碰撞都停用，重载时根据本局开门状态恢复。下一局重新关门。

## 2. 世界规格

| 项 | 值 |
|---|---|
| Demo 区域数 | M3 完成 1 个可玩区域，M4 记录第 2 个区域的制作成本，再决定 M6 是否纳入 |
| 长期总面积 | 2–4 km² |
| 长期区域数 | 1 Hub + 4–6 个区域 |
| Cell 尺寸 | 256–512 m（宏观 512 m，密集区 256 m 子块） |
| 长期 Cell 数量 | 8–16 个宏观 Cell，一个区域可含多个 Cell |
| 单区域内容 | 主路径 + 2–3 支线 POI + 1 奖励点 |
| 单区域制作周期 | 1–2 个月（灰盒 + 基础美术；高密度细节另计） |

### 探索路线与地标

主路径保证玩家能完成区域目标。支线兴趣点可以形成另一条可走通的路线，让队伍在视野、距离和沿途发现之间取舍。两条路在可辨认的地标附近会合，结伴走任一路线也能继续推进。

在分岔前给玩家一次观察机会。远处地标若依赖尚未加载的 Cell，先用当前格可见的地形或路标提供线索。跨界后从返程方向再检查一次，避免队友走散后找不到回路。构图见[美术规范](10-art-audio.md)，体验目标见[项目定位](01-product.md)。

## 3. 加载分层

- 常驻层：Bootstrap、玩家、UI、全局服务。
- 近场层：高模、碰撞、NavMesh、AI、交互物。
- 远场层：低模/合并网格/impostor（后续再做）。
- 异步加载 + 时间片。

## 4. 坐标精度

- 世界半径小于 4 km 时不需要 Floating Origin。
- 所有世界内容统一挂在 `WorldRoot` 下，方便未来整体平移。
- 如果未来扩展超过 4 km，再引入 Floating Origin。

## 5. NavMesh

- 每个 Cell 单独烘焙 `NavMeshSurface`。
- Cell 之间用 `NavMeshLink` 连接。
- 动态障碍用 `NavMeshObstacle`。
- 加载时序：Cell 加载完成后再启用该区域的 AI。

## 6. 光照

- 每个 Cell 独立烘焙，不整图一次烘。
- 使用 Light Probe / APV 做动态物体间接光。
- MVP 固定时间-of-day，不做昼夜循环。
- 远处阴影关闭，近处高质量。

## 7. 世界状态

需要持久化：

- 玩家位置/状态。
- 宝箱、采集物、可破坏物。
- 任务/对话/开关。
- 已击败的 Boss/唯一敌人。
- 时间、天气（如果启用）。

不需要持久化：

- 普通小怪（重新生成）。
- 临时特效、掉落物（可配置是否保留）。

## 相关文档

- [05-network.md](05-network.md)：主机决定 Cell、晚加入同步
- [07-combat.md](07-combat.md)：AI 与刷怪
- [09-save.md](09-save.md)：世界状态存档
- [12-performance.md](12-performance.md)：加载预算

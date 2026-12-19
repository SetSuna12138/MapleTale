# 世界与流式加载

> 做场景、区域、地形、刷怪与加载逻辑前先读本文。世界观与美术基调见 [01-product.md](01-product.md) 与 [10-art-audio.md](10-art-audio.md)。

## 主城周边九宫格

以主城中心为原点，北向为 +Z。每格规划为 512 × 512 米，下表坐标为格子中心的 (X, Z)。七个新场景的 `WorldRoot/CellCenter` 标记该坐标，供编辑器定位。主城与北方森林沿用现有场景。

| Z | 西 · X=-512 | 中 · X=0 | 东 · X=512 |
|---:|---|---|---|
| 512 | `Cell_Northwest_01` | `Cell_Forest_01` | `Cell_Northeast_01` |
| 0 | `Cell_West_01` | `Cell_Hub_01` | `Cell_East_01` |
| -512 | `Cell_Southwest_01` | `Cell_South_01` | `Cell_Southeast_01` |

`Cell_Forest_02` 位于九宫格以北，中心为 (0, 1024)。七个新场景目前仅用于占位，地形、Addressables 和联机接入待对应区域制作时处理。

## 森林场景制作

### 512 米地形拼接

主城中心为世界原点。三块 Terrain 各为 512 × 512 米，左下角的 X 均为 -256。主城 Terrain 的左下角 Z=-256，`Cell_Forest_01` 为 Z=256，`Cell_Forest_02` 为 Z=768。两条地形接缝分别在 Z=256 和 Z=768，北侧 Terrain 的南边沿与南侧 Terrain 的北边沿对齐高度，并向北过渡 32 米。

可在编辑器中叠加打开三格检查地形。`ForestRoute` 已使用这两条接缝。两个森林场景的旧灰盒物件已清理。

### 巨树森林（B）

巨树森林共 32 棵巨树，其中 4 棵承载树屋，另外 28 棵分布在雾谷两岸及北侧纵深，集中在 `LanternGrove/AncientForest` 下。居民生活在巨树的高层树屋里。主城北路翻上山口，从 Z=261 的吊桥跨过毒雾谷，接到首棵树的下层甲板 (0, 31.12, 341)。谷底低约 40 米，毒气和怪物占据林下。入口桥有桥面和护栏碰撞，树间三段桥目前仅供展示。毒雾和五只眼怪为场景表现，伤害和敌人行为待接入。

### 联机路线与落脚点

三格共用世界坐标，沿 +Z 从出生点向北。可以单开一格，也可以用 Open Scene Additive 同时查看相邻两格。摆放前先把目标场景设为活动场景，新增的地形、碰撞和装饰放在该场景的 `WorldRoot` 下。保持根节点的位置不变，避免接缝错位。

| 场景 | 范围与参照 | 要留出的可行走地面 |
|---|---|---|
| [A · Cell_Hub_01](../Assets/_Project/Scenes/Cells/Cell_Hub_01.unity) | 主城，北侧接缝 Z=256 | Z=0，X=−3、0、3、6 |
| [B · Cell_Forest_01](../Assets/_Project/Scenes/Cells/Cell_Forest_01.unity) | 森林入口，Z=256–768 | Z=260，X=−2、0、2 |
| [C · Cell_Forest_02](../Assets/_Project/Scenes/Cells/Cell_Forest_02.unity) | 森林深处，Z=768–1280 | Z=772，X=−2、0、2 |

- 表中各点要求有属于本场景的非触发碰撞体，层为 Default 或 World，地面法线 Y 分量大于 0.7。A 从出生点上方 2 m 向下检查 3 m，B、C 从 Y=36 向下检查到 Y=28。主机开房时也会检查 B。
- 试玩时单独打开 [BootstrapEntry.unity](../Assets/_Project/Scenes/BootstrapEntry.unity)，创建房间后沿 +Z 经过两条接缝，折返检查地面和视野。

### 主城第一版

- A 的 `WorldRoot/Terrain` 使用独立的 [TD_Hub_01](../Assets/_Project/World/Hub/TerrainData/TD_Hub_01.asset)。地形宽、长均为 512 m，高度范围 −32 至 96 m，广场中心位于世界原点。地形使用 World 层的 TerrainCollider，原灰盒地面、隧道和占位块已移除。
- `WorldRoot/Village` 下按街区整理。广场东侧有集市，向北沿主街穿门，向西北沿弯路到风车高地（约 X=−79、Z=75、Y=18），向南经过住宅到码头（X=2、Z=−40 至 −57）。湖面高度为 −1.2 m，水下保留浅水行走碰撞，未接入游泳、乘船、风车转动或室内交互。
- A 的地形在旧灰盒范围 X=−50 至 50、Z=50 至 140 保留约 0.13 m 的压低处理。新版加载接缝位于主城地形北缘 Z=256。

## 1. WorldStreaming 模块

**主城和北方森林三格**沿 +Z 延伸。A 为整局的出生与重入点。主机按需求从 A 向前补 B、C，折返时先卸 C 再卸 B。C 有人或未结算活动时也保留返回 A 所需的 B。两条接缝分别放行，加载 C 时仍可在 A 与 B 间往返。队伍距离提示留到探索试玩阶段。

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
| A → B | 244 | 255.4 | 256 | 260 | 240.4 |
| B → C | 756 | 767.4 | 768 | 772 | 752.4 |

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

## 怪物刷新区域

1. 打开实际参与流式加载的 Cell 场景，选中 Monster Spawn Zone，按 F 聚焦。新建时在目标场景根节点使用 GameObject → MapleTale → Monster Spawn Zone。目标场景应为活动场景。
2. Scene 开启 Gizmos，用 W 移动、E 绕 Y 旋转、R 缩放。Scale X/Z 是宽和深，Y 是竖直射线搜索高度，框要穿过地表。保持根节点无倾斜，使用正缩放。绿色圆圈显示前 32 个地形候选点，过滤第 12 层以外的碰撞面和法线 Y 小于 0.85 的坡面。
3. Inspector 调整 Zone Id。Spawn.xlsx 的同编号多行混合生成。复制区域会独立使用整组配额。修改 Excel 后执行 GameConfig/Export.bat -NoPause，再点“重新读取已导出的配置”。保存场景并重新开房测试。
4. 主机在本 Cell 内筛选出生点，检查第 0 层障碍物、第 9 层怪物、玩家避让半径及与其他出生点的间距。混合物种取两者较大的间距。不足时每秒继续采样，不强行生成。死亡后按 Enemy.xlsx 在原点等待重生，有玩家或障碍物占位则延迟。刷新框不限制追击或巡逻。
5. 现有样例为 Cell_Hub_01 的 101、Cell_Forest_01 的 201 和 Cell_Forest_02 的 301。新地图需先接入房间加载路线。

主城北门起的土路从平原经狭谷通向 Forest_01。沿 +Z 行进，在 Z=113 左右开始爬坡，沿谷底弯道通过 (7, 197)、(-4, 231)，在 (0, 256) 跨区，接到 Z=261 的吊桥。坐标为世界 X、Z。保留桥口两侧净空，布置山体时检查远景模型是否遮挡通路。

## MapPoint 场景标记

在 Cell_Hub_01 的 WorldRoot/MapPoints 下右键选择 MapleTale → Map Point，或给现有场景节点添加 MapPoint。用 Transform 设置位置和朝向，点击“贴合下方地面”后检查落点。开启 Gizmos 可查看名称、ID 和朝向。复制后修改 ID，在 Tools → Project → Validate Map Points 检查已加载场景（含未激活物体）。
ID 使用分区前缀，全局唯一且区分大小写。Target Id 为关联配置编号，0 表示未绑定。Icon Key 留空时采用类型名。村长和商人仅为规划位置，不会生成实体。怪物标记可直接挂到刷新区上，不改变刷新规则。
通过 Services.Get<IMapPointRegistry>() 获取只读接口，首次读取 Points，订阅 Changed 后按 SceneName、ShowOnMiniMap 和 Kind 筛选，关闭时退订。TryGet 可按 ID 查找。仅包含已加载分区内启用的对象，移动不触发集合事件，位置读取当前世界坐标。远处分区入口应放在出发侧。

## 主城小地图

BootstrapEntry 的 04 Minimap/Map Slot 挂载 MinimapView。默认横向显示 100 米，北向上。主城覆盖 X、Z 各 −256 到 256 米，UV 原点是西南角。蓝色箭头跟随本地角色朝向。点位读取 Cell_Hub_01 已启用并勾选 Show On Mini Map 的 MapPoint，暂按类型着色。超出范围保留坐标，隐藏底图。
World/Hub/Map_Hub.png 初版是地形高度、TerrainLayer 权重与场景物体坐标生成的示意图。要改为实景俯视图，编辑模式打开 Cell_Hub_01，选择 Tools → Project → Minimap → Bake Hub。该操作以正交相机覆盖原图，保留 GUID，分辨率 2048²。只移动点位不需要重新烘焙。
验收时在广场绕行、沿山谷前往桥头并返回，检查 X/Z 符号、箭头旋转、边缘裁切和森林入口标记。双端各自跟踪有输入权的角色，退出重进后重新绑定。

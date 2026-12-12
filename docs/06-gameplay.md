# 核心玩法模块

> 会话流程与基础玩法模块。战斗见 [07-combat.md](07-combat.md)，世界流式见 [08-world.md](08-world.md)，存档见 [09-save.md](09-save.md)。

## 1. Bootstrap

[GameBootstrap](../Assets/_Project/Scripts/Bootstrap/GameBootstrap.cs) 保持启动对象常驻，设置 60 FPS 目标，销毁时清理 `Game.Core.Services`。现有灰盒通过场景序列化引用和 `SessionMenu.Awake` 装配路线。服务注册表已提供，但当前会话无需先从注册表取服务。

后续新增共享服务由 Bootstrap 注册，业务代码通过接口读取。只有 Bootstrap 可以使用 `DontDestroyOnLoad`。

## 2. Session

- 主机点 Host 后创建 8 位加入码，客人点 Join 连接相同 Region 和加入码的房间。主机可独自进房。独立的单人模式、准备大厅和自动内容版本校验尚未接入，联机前手动统一包版本。
- 各端先解析三格目录，再创建 Runner。主机加载 A，在显示加入码前加载 B、检查落脚地面并卸载 B，再生成跨格状态、门、靶标和玩家。Join 端跟随房间场景。Runner 启动时未传入初始场景，Fusion 可能记录 `StartGameArgs.Scene` 为空的提示。以随后能否加载 A、生成玩家和清理会话判断启动结果。
- 主机使用 `StartGameArgs.PlayerCount = Route.Capacity` 指定本房间容量。四个出生点决定当前上限。不要通过修改 SDK 全局默认值来调整这条路线。
- 退房后清理本轮场景和连接。主机退出时会话结束，所有客人退回菜单。详见[加载和断线处理](05-network.md#5-场景与流式加载)。

## 3. Player

- 移动由代码驱动，动画只做表现（避免 Root Motion 与网络预测冲突）。
- `NetworkPlayerMotor` 驱动 Fusion 的 `NetworkCharacterController`。Bootstrap 内的旧单机玩家对象、网络玩家预制体上的旧 `PlayerMotor` 都保持停用，防止重复移动。
- `LocalPlayerCamera` 只启用本地玩家的 Cinemachine 相机。`PlayerInputReader` 读取 Player 动作表。网络输入结构见 [PlayerTickInput](../Assets/_Project/Scripts/Gameplay/Player/PlayerTickInput.cs)，预测与纠正见[网络规范](05-network.md#4-预测与手感)。
- 远端玩家通过网络状态呈现。昵称、颜色、外观、队伍信息和角色动画接入属于后续工作。
- 灰盒玩家的 HP 由主机写入并通过 Fusion 同步。HP 归零时，移动模拟阻止主动移动和跳跃，战斗模拟打断当前动作并清空输入缓冲。各端使用同一 HP 判断是否显示倒地姿态。
- `NetworkPlayerMotor` 采集输入并在模拟 tick 驱动移动和战斗。`NetworkPlayerCombat` 推进普攻、主动技能和冷却。`NetworkPlayerHealth` 负责生命和回合行动限制，`NetworkPlayerRevive` 校验救援并同步进度，`PlayerPresentation` 根据同步结果更新姿态与进度条。
- 正式角色动画按状态或参数驱动，禁止每帧 RPC。战斗输入缓冲按[战斗规范](07-combat.md)与动作配置执行。

## 4. Interaction

- 当前开门入口为 `NetworkPlayerInteraction`，救援由 `NetworkPlayerRevive` 处理。接入更多交互对象时再评估通用 `IInteractable` 的距离检查、触发和提示接口。
- 客户端发送交互请求，主机校验距离与当前状态，再写入结果。M0 由主机生成的网络对象保存门的 `[Networked] IsOpen`。场景里的门模型与碰撞体在首次获得状态和后续状态变化时都应用该值。
- 已开门再次收到开门请求时保持打开。晚加入者应能看见已开的门并直接走过。扩展到多 Cell 时用稳定的交互物 ID 恢复该 Cell 的状态。
- 禁止用 `SendMessage`。

### M2–M3 探索与协作目标

- NPC 给出目标和可辨认的环境线索。HUD 保留操作提示和任务进度，玩家根据沿途所见选择路线。
- 分头探索时，一处普通遭遇获胜后，另一条路上的队友仍可行动和交互。共享任务按主机确认的结果推进，全队胜利页留给区域通关。
- M2 默认把 A 靶标视作局部遭遇。全队倒地仍由主机判负并可重试。主机以 `-m1-arena` 启动可单独回归全队胜利及失败流程。加入和离开只改变队伍名单，玩家随自身状态行动。

## 5. 会话流程

三格灰盒的会话流程如下。

```
Bootstrap 菜单 → Host / Join → 进入 A → 全队探索 A、B、C → Leave → 返回菜单
                                      ├─ 局部遭遇获胜 → 继续探索
                                      └─ 全队倒地 → 主机 Retry → 回到起点
```

- 主机上的 `NetworkPlayerMotor` 通过 `ICellActivity` 报告普攻、技能或倒地期间到过的最远格。动作结束或倒地解除后，主机重新判断是否可以卸载。C 的石门由 `NetworkDoor` 管理，开门状态保留到本局结束。
- 结果界面读取主机同步状态，晚加入者也显示当前结果。仅主机能在失败后重试。M1 回归模式额外显示全队胜利。
- 后续流程计划增加 Lobby、玩家列表、准备与开始、设置和正式通关结算。拾取和奖励在主机确认时入账，归属见[存档规范](09-save.md)。
- 联机暂停只打开本地菜单，世界继续推进。语音使用外部工具。

## 相关文档

- [03-architecture.md](03-architecture.md)：模块优先级与程序集
- [05-network.md](05-network.md)：权威划分与同步规则
- [07-combat.md](07-combat.md)：战斗与物理层
- [09-save.md](09-save.md)：存档

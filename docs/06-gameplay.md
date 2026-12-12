# 核心玩法模块

> 会话流程与基础玩法模块。战斗见 [07-combat.md](07-combat.md)，世界流式见 [08-world.md](08-world.md)，存档见 [09-save.md](09-save.md)。

## 1. Bootstrap

- 唯一组合根，负责注册所有服务。
- 服务通过接口注册到 `Game.Core.Services`，禁止业务代码用 `FindObjectOfType` 找服务。
- 启动顺序：配置 → 资源 → 网络 → UI → 进入主菜单。
- `DontDestroyOnLoad` 只允许 Bootstrap 使用。

## 2. Session

- 主菜单：Host / Join / 单人。
- Host 创建 Fusion Session，生成加入码。
- Join 通过加入码连接主机所在的 Region 和房间。M0 双端使用同一固定测试 Region，见 [网络架构](05-network.md)。
- 版本校验：客户端与主机的内容版本/哈希必须一致，不一致拒绝加入。
- 玩家列表、准备状态、开始游戏。
- 断线：客户端断线回主菜单；主机断线结束会话。
- 不做 Host Migration。

## 3. Player

- 移动由代码驱动，动画只做表现（避免 Root Motion 与网络预测冲突）。
- 使用 CharacterController 或自定义运动求解，不用纯 Rigidbody 做角色移动。
- 本地相机和输入只绑定拥有输入权威的玩家。移动预测与主机使用同一套按 tick 执行的逻辑，见 [网络架构第 4 节](05-network.md)。
- 远程玩家：插值 + 动画同步。
- 玩家数据：昵称、颜色、外观 ID、队伍。
- 灰盒玩家的 HP 由主机写入并通过 Fusion 同步。HP 归零时，移动模拟阻止主动移动和跳跃，战斗模拟打断当前动作并清空输入缓冲。各端使用同一 HP 判断是否显示倒地姿态。
- `NetworkPlayerMotor` 采集输入并在模拟 tick 驱动移动和战斗。`NetworkPlayerCombat` 推进普攻、主动技能和冷却。`NetworkPlayerHealth` 负责生命和回合行动限制，`NetworkPlayerRevive` 校验救援并同步进度，`PlayerPresentation` 根据同步结果更新姿态与进度条。
- 动画状态用参数/状态哈希同步，不用每帧 RPC。
- 输入缓冲 100–150 ms，提升联机手感。

## 4. Interaction

- `IInteractable` 接口：`CanInteract`、`Interact`、`GetPrompt`。
- 客户端发送交互请求，主机校验距离与当前状态，再写入结果。M0 由主机生成的网络对象保存门的 `[Networked] IsOpen`。场景里的门模型与碰撞体在首次获得状态和后续状态变化时都应用该值。
- 已开门再次收到开门请求时保持打开。晚加入者应能看见已开的门并直接走过。扩展到多 Cell 时用稳定的交互物 ID 恢复该 Cell 的状态。
- 禁止用 `SendMessage`。

### M2–M3 探索与协作目标

- NPC 给出目标和可辨认的环境线索。HUD 保留操作提示和任务进度，玩家根据沿途所见选择路线。
- 分头探索时，一处普通遭遇获胜后，另一条路上的队友仍可行动和交互。共享任务按主机确认的结果推进，全队胜利页留给区域通关。
- M2 默认把 A 靶标视作局部遭遇。全队倒地仍由主机判负并可重试。主机以 `-m1-arena` 启动可单独回归全队胜利及失败流程。加入和离开只改变队伍名单，玩家随自身状态行动。

## 5. 会话流程

```
MainMenu → Lobby → Loading → Game → Results → Lobby
```

- 主菜单：Host / Join / 单人 / 设置 / 退出。
- Lobby：玩家列表、准备、开始；主机可以踢人。
- Loading：加载 Bootstrap 常驻内容 + 初始 Cell。
- Game：玩家可中途加入。M1 灰盒遭遇以清除目标敌人为胜利条件。一人倒地时队友可救援，所有在场队员倒地时主机判负。
- Results：灰盒界面读取主机同步的本轮状态，按结果显示 `VICTORY` 或 `DEFEAT`，晚加入也显示相同结果。失败界面仅向主机显示 `Retry`，点击后让全队在当前房间回到遭遇起点。正式胜利流程随后返回 Lobby。接入奖励后，结果页展示本轮所得，拾取和通关各自在主机确认时入账一次，规则见 [存档](09-save.md)。
- 联机中“暂停”只打开本地菜单，**不暂停游戏世界**。
- 不做内置语音，语音走 Discord/Steam。

## 相关文档

- [03-architecture.md](03-architecture.md)：模块优先级与程序集
- [05-network.md](05-network.md)：权威划分与同步规则
- [07-combat.md](07-combat.md)：战斗与物理层
- [09-save.md](09-save.md)：存档

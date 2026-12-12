# 架构与目录

> 新增代码、程序集、目录或场景前先读本文。

## 1. 分层

```
┌──────────────────────────────────────────────┐
│ Bootstrap（组合根 / 启动 / 服务装配）          │
├──────────────────────────────────────────────┤
│ UI（菜单 / HUD / Lobby / 设置）               │
├──────────────────────────────────────────────┤
│ Gameplay（玩家 / 战斗 / 交互 / AI / 任务 / 背包）│
├──────────────────────────────────────────────┤
│ World（流式加载 / Cell / 世界状态 / 时间天气）  │
├──────────────────────────────────────────────┤
│ Network（Fusion 封装 / 会话 / 生成 / 预测）     │
├──────────────────────────────────────────────┤
│ Core（游戏循环 / 服务注册 / 场景流程 / 输入抽象）│
├──────────────────────────────────────────────┤
│ Foundation（工具 / 日志 / 事件 / 池 / 配置 / 存档）│
└──────────────────────────────────────────────┘
```

依赖方向：**上层依赖下层，禁止反向依赖**。跨层通信使用接口或事件。

## 2. 设计原则

1. **组合优于继承**：不要写 `BaseCharacter` 这种巨型基类。
2. **数据与表现分离**：战斗数值、任务状态不依赖 Animator/VFX。
3. **显式依赖**：通过 Bootstrap 注册服务，不用全局单例满天飞。
4. **小步迭代**：每个功能可独立运行、可回滚。
5. **能买就买**：行为树、对话、Inspector 增强优先买现成。
6. **不为未来过度设计**：Demo 阶段不写“以后可能用到”的抽象。

## 3. 程序集与依赖规则

### 3.1 asmdef 列表

| 程序集 | 依赖 | 职责 |
|---|---|---|
| `Game.Foundation` | — | 当前提供统一日志，后续承载基础工具和对象池 |
| `Game.Core` | Foundation | 当前提供服务注册表，后续承载通用游戏流程 |
| `Game.Network` | Foundation, Core, Fusion.Unity | Fusion 封装、会话、生成、预测、RPC、按路径加载场景及接缝确认 |
| `Game.World` | Foundation, Core, Network | 当前提供灰盒路线、空间条件和地面检测。后续接入世界状态 |
| `Game.Gameplay` | Foundation, Core, Network, World, Unity.InputSystem, Fusion.Unity | 玩家、战斗、交互。AI、任务、背包按里程碑接入 |
| `Game.UI` | Foundation, Core, Gameplay, Unity.TextMeshPro, UnityEngine.UI | 当前提供灰盒结果界面。HUD、Lobby、设置按阶段接入 |
| `Game.Bootstrap` | 其余六个运行时程序集 | 组合根、启动流程、入房菜单和路线装配 |
| `Game.Editor` | 七个运行时程序集、Unity.Addressables.Editor、Unity.Addressables、Unity.InputSystem | 仅编辑器。路线 Inspector 和启动资源检查，使用工程已有的包 |
| `Game.Tests.EditMode` | Network, World, Gameplay, Editor, Fusion.Runtime, Fusion.Common, Unity Test Framework | 仅编辑器。验证程序集依赖、资源装配、接缝、加载时限、战斗和救援规则 |

### 3.2 硬性规则

- `Gameplay` **禁止**引用 `UI`。
- `World` **禁止**引用 `Gameplay` 具体类，只能通过接口/事件。
- `UI` 可以读 `Gameplay` 的只读模型，但**禁止直接修改**玩法状态；修改走命令/事件。
- `Foundation` 不引用任何其他项目程序集。
- 编辑器代码必须放在 `Game.Editor`，或用 `#if UNITY_EDITOR` 包裹。
- 不允许用 `Assembly-CSharp` 写业务代码。
- 新增程序集必须更新本文档。
- 编辑器测试通过 Unity 编译结果核对运行时程序集依赖方向、业务脚本归属、编辑器隔离与 Fusion 同步代码生成名单。检查入口见[测试说明](14-testing-build.md)。
- 在业务 asmdef 中新增 Fusion 网络属性或 RPC 时，将声明它们的程序集列入 `NetworkProjectConfig.fusion` 的 `AssembliesToWeave`，使 Fusion 为该程序集生成同步代码。联机验收见 [网络测试要求](05-network.md)。

## 4. 目录结构

以下是项目的目录约定。新内容统一放在 `Assets/_Project/`。Hub、配置导出和构建工具等目录随对应功能落地。实际运行入口见第 5 节。

```
D:\Unity\Projects\MapleTale\
  AGENTS.md              # Agent 入口：速览 + 硬约束 + 导航
  docs/                  # 规范文档（入口 docs/README.md）
  plan/                  # 执行计划（入口 plan/README.md）
  Assets/
    _Project/
      Art/
        Characters/
        Environment/
        Materials/
        Shaders/
        VFX/
      Audio/
        Music/
        SFX/
      Content/
        Config/              # ScriptableObject 配置
        Prefabs/
        Data/                # 导出的二进制配置表
      Scenes/
        Bootstrap.unity      # 唯一常驻场景
        Cells/
          Cell_Hub_01.unity  # 规划
          Cell_Forest_01.unity
          Cell_Forest_02.unity
          Cell_Forest_03.unity
      Scripts/
        Foundation/
          Game.Foundation.asmdef
        Core/
          Game.Core.asmdef
        Network/
          Game.Network.asmdef
        World/
          Game.World.asmdef
        Gameplay/
          Game.Gameplay.asmdef
        UI/
          Game.UI.asmdef
        Bootstrap/
          Game.Bootstrap.asmdef
        Editor/
          Game.Editor.asmdef
      Tests/
        EditMode/
          Game.Tests.EditMode.asmdef
      Settings/
        URP/
        Input/
        Addressables/
  Packages/
  ProjectSettings/
  Tools/                     # 规划
    Build/
    ConfigExport/
  .gitignore
```

## 5. 场景组织

- [Bootstrap.unity](../Assets/_Project/Scenes/Bootstrap.unity) 为常驻入口，包含 `GameBootstrap`、`SessionMenu`、`SessionLauncher` 与菜单。启动时没有常驻 Runner。每次入房创建一个 `NetworkRunner`，清理完成后才能再次入房。
- `Cells/`：一个区域由一个或多个 Cell 组成，每个 Cell 对应一个 additive 场景，命名 `Cell_<区域>_<编号>`。
- 不把玩法对象直接放在 Bootstrap 场景里。
- Cell 场景只放静态内容 + 刷怪点，动态对象由主机生成。
- M2 灰盒的接缝需求判断在 `Game.World`，Fusion 场景操作和就绪状态在 `Game.Network`。Bootstrap 负责装配需求判断，Gameplay 移动模拟读取接缝状态。
- Bootstrap 把 World 中的森林路线资产注入 Network 定义的路线接口。场景管理、出生和移动共用同一份配置。玩家生成只通知加入与离开，Gameplay 内的遭遇负责胜负和重试。Gameplay 通过 `ICellActivity` 报告战斗和救援保留需求，通过本地格子就绪事件启停石门的显示和碰撞，Network 不引用玩法实现。

### 5.1 当前三格灰盒的代码入口

| 要改的行为 | 从这里读起 | 关注点 |
|---|---|---|
| 开房、加入和退出 | [SessionMenu](../Assets/_Project/Scripts/Bootstrap/SessionMenu.cs) → [SessionLauncher](../Assets/_Project/Scripts/Network/SessionLauncher.cs) | 注入路线、校验三格目录、创建 Runner、处理关房及清理 |
| 人数与出生 | [ForestRoute](../Assets/_Project/Content/Config/ForestRoute.asset) → [PlayerSpawner](../Assets/_Project/Scripts/Network/PlayerSpawner.cs) | 出生点数量决定房间人数，主机分配空位并发出入队事件 |
| 预取和放行 | [ForestCellSeam](../Assets/_Project/Scripts/World/ForestCellSeam.cs)、[CellStreamingState](../Assets/_Project/Scripts/Network/CellStreamingState.cs)、[CellSceneManager](../Assets/_Project/Scripts/Network/CellSceneManager.cs) | 分别负责空间条件、主机状态与确认、各端场景操作与地面检测 |
| 移动和救援 | [NetworkPlayerMotor](../Assets/_Project/Scripts/Gameplay/Player/NetworkPlayerMotor.cs) → [玩家组件](../Assets/_Project/Scripts/Gameplay/Player/) | 输入与移动按 tick 推进。生命、战斗、救援、表现分别维护 |
| 交互和结算 | [NetworkPlayerInteraction](../Assets/_Project/Scripts/Gameplay/Interaction/NetworkPlayerInteraction.cs)、[GrayboxEncounter](../Assets/_Project/Scripts/Gameplay/Combat/GrayboxEncounter.cs) → [结果界面](../Assets/_Project/Scripts/UI/GrayboxRoundResultView.cs) | 主机校验开门、结算团灭。UI 读取结果并请求重试 |

## 6. 核心模块优先级

下表表示开发优先级。当前实现和规划的区别见[玩法流程](06-gameplay.md)及[当前计划](../plan/README.md)。

| 模块 | 优先级 | 职责 |
|---|---|---|
| Bootstrap | P0 | 启动、服务装配、场景流程 |
| Session | P0 | 创建/加入房间、玩家列表、断线处理 |
| Player | P0 | 移动、跳跃、动画、玩家标识 |
| Camera | P0 | 第三人称跟随、碰撞、震屏 |
| NetworkCore | P0 | Fusion 封装、生成/销毁、RPC 规范 |
| WorldStreaming | P0 | Cell 加载/卸载、队伍锚点 |
| Combat | P0 | 攻击、受击、闪避、伤害结算 |
| Interaction | P0 | 可交互物、提示、请求/校验 |
| UI | P0 | 主菜单、Lobby、HUD、暂停 |
| Save | P0 | 存档/读档、版本迁移 |
| EnemyAI | P1 | 敌人行为、感知、AI LOD |
| Quest | P1 | 任务条件、进度、奖励 |
| Inventory | P1 | 背包、装备、掉落 |
| Audio | P1 | 音乐、音效、混音 |
| Settings | P1 | 画质、按键、音量 |
| Building | P2 | 建造（暂不做） |
| Crafting | P2 | 合成（暂不做） |
| Weather | P2 | 天气（暂不做） |
| DayNight | P2 | 昼夜（MVP 固定时间） |

模块细节：Bootstrap/Session/Player/Interaction 见 [06-gameplay.md](06-gameplay.md)，NetworkCore 见 [05-network.md](05-network.md)，WorldStreaming 见 [08-world.md](08-world.md)，Combat/EnemyAI 见 [07-combat.md](07-combat.md)，Save 见 [09-save.md](09-save.md)，Audio 见 [10-art-audio.md](10-art-audio.md)。

## 相关文档

- [04-adr.md](04-adr.md)：关键决策
- [05-network.md](05-network.md)：网络层规则
- [13-coding-standards.md](13-coding-standards.md)：代码规范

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

客户端音频接口 IAudioService、AudioBus 与播放句柄 AudioHandle 位于 Game.Core。GameBootstrap 注册并驱动 Game.Bootstrap 中的 AudioService，持有本地混音器和声源池。演出与对话只提供已加载的片段并管理播放句柄，资源加载方负责释放 Addressables 句柄。无需新增程序集、包或网络状态。

GameBootstrap 另注册 Game.Gameplay 的 PlayerActionBank，缓存动作音频和已加载地形的图层信息。NetworkPlayerMotor 在表现阶段驱动各角色的 PlayerMotionAudio，使用已有移动、动画和装备状态，不新增网络字段。
4. **小步迭代**：每个功能可独立运行、可回滚。
5. **能买就买**：行为树、对话、Inspector 增强优先买现成。
6. **不为未来过度设计**：Demo 阶段不写“以后可能用到”的抽象。

## 3. 程序集与依赖规则

### 3.1 asmdef 列表

| 程序集 | 依赖 | 职责 |
|---|---|---|
| `Game.Foundation` | — | 当前提供统一日志，后续承载基础工具和对象池 |
| `Game.Core` | Foundation, Luban.Runtime | 服务注册、配置表、输入及音频接口 |
| `Game.Network` | Foundation, Core, Fusion.Unity | Fusion 封装、会话、生成、预测、RPC、按路径加载场景及接缝确认 |
| `Game.World` | Foundation, Core, Network | 提供分区路线、地面检测、INavigationService、寻路请求调度、NavMesh 与局部 A*。Gameplay 的 NavigationService 随 Fusion 场景管理器装配 |
| `Game.Gameplay` | Foundation, Core, Network, World, Unity.InputSystem, Unity.Cinemachine, Fusion.Unity, Unity.Addressables, Unity.ResourceManager | 玩家、镜头输入、战斗、交互。掉落物表现直接通过项目现有 Addressables 加载道具表图标，不依赖 UI。 |
| `Game.UI` | Foundation, Core, Gameplay, Unity.InputSystem, Unity.Addressables, Unity.ResourceManager, Unity.TextMeshPro, UnityEngine.UI | 入口菜单、会话 HUD、灰盒结算、界面栈和 UI 输入路由 |
| `Game.Bootstrap` | 其余六个运行时程序集、Unity.Addressables、Unity.ResourceManager | 组合根、启动流程、入房菜单和路线装配 |
| `Game.Editor` | 七个运行时程序集、Unity.Addressables.Editor、Unity.Addressables、Unity.InputSystem | 仅编辑器。路线 Inspector 和启动资源检查，使用工程已有的包 |
| `Game.Tests.EditMode` | Core, Network, World, Gameplay, Editor, Fusion.Runtime, Fusion.Common, Unity Test Framework | 仅编辑器。验证程序集依赖、资源装配、接缝、加载时限、战斗和救援规则 |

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

以下是项目的目录约定。自制内容和已独立提取的角色、环境资源统一放在 `Assets/_Project/`。第三方美术包的依赖处理见[资源管线](11-content-pipeline.md#3-prefab-规则)。配置导出和构建工具等目录随对应功能落地。实际运行入口见第 5 节。

```
D:\Unity\Projects\MapleTale\
  AGENTS.md              # Agent 入口：速览 + 硬约束 + 导航
  docs/                  # 规范文档（入口 docs/README.md）
    art/                 # 美术制作、导入与验收规范，入口 00-art-bible.md
  plan/                  # 执行计划（入口 plan/README.md）
  Builds/                # 本机构建，Archive/ 保留旧 Build 中的版本
  LocalArtifacts/        # 本地历史资料，Backups/ 与 chat/，不参与构建
  Tools/
    Audio/               # 音频制作脚本和配套来源目录
    UI/                  # 图标母版
    DragonHead/          # 演出模型源文件和导出脚本
    SQLite/              # 本地数据库工具
  GameConfig/            # Luban 表、定义与专用生成工具
  Assets/
    _Project/
      Art/
        Characters/
          Models/            # 模型、骨骼和可替换部件
          Animations/        # 动画、控制器与遮罩
          Materials/
          Textures/
          Documentation/     # 供应商使用说明
        Environment/
          Models/            # 环境模型与合并网格，Original/ 放自制通用模型
          Materials/         # 环境材质，Original/ 放自制通用材质
          Textures/          # 含地表图层使用的贴图，Original/ 放自制通用贴图
          Animations/        # 环境动画与控制器
        Materials/
        Shaders/
          Characters/        # 角色 Shader Graph
          Environment/       # 环境 Shader、Shader Graph 和子图
        UI/                  # 入口背景、图标与界面素材
          Items/             # 道具表 Icon 列对应的 Addressables Sprite
          Icons/             # 历史图标原图，未接入运行时
      Audio/
        Music/
        SFX/
      Content/
        Config/              # ScriptableObject 配置
        Prefabs/             # 项目预制体唯一入口，既有运行时对象保留原路径
          Characters/        # Player、Enemies、Bosses，角色部件跟随外观
          Environments/
            Shared/          # Buildings、Nature、Props、Structures
            Forest/          # 森林专属组合
          UI/                # Common 为通用底板，Combat 为结算等战斗界面
          VFX/Skills/        # 技能特效及其配套模型、材质、动画控制器
        Data/                # 导出的二进制配置表
      World/                 # 地形与区域专属组合，按需创建子目录
        Hub/
          TerrainLayers/
        Forest/
          TerrainData/
          TerrainLayers/
        Shared/
          TerrainLayers/     # 跨区域共用的地表图层
        Grassland/
      Scenes/
        BootstrapEntry.unity # 正式启动与会话常驻场景
        Bootstrap.unity      # 旧灰盒入口，保留供回退
        Cells/
          Cell_Hub_01.unity     # A 主城
          Cell_Forest_01.unity  # B 森林入口
          Cell_Forest_02.unity  # C 森林深处
      Scripts/
        Foundation/
          Game.Foundation.asmdef
        Core/
          Game.Core.asmdef
          Audio/             # 音频接口、总线与句柄
        Network/
          Game.Network.asmdef
        World/
          Game.World.asmdef
          Map/               # 地图点与注册表
          Navigation/        # 路径搜索与请求调度
        Gameplay/
          Game.Gameplay.asmdef
          Accounts/          # 本机账号、角色选择与偏好
          Persistence/       # 角色存档契约、数据和旧版 JSON 读写
            SQLite/          # 连接、数据库迁移和角色记录
          Inventory/         # 物品、货币、商店、快捷栏和背包快照
        UI/
          Game.UI.asmdef
        Bootstrap/
          Game.Bootstrap.asmdef
          Audio/             # 声源池、环境声、音乐与演出音频
          Sequences/         # 桥段与森林演出装配
        Editor/
          Game.Editor.asmdef
          Checks/            # 自动检查与诊断命令
          Windows/           # 调试与测试窗口
          World/             # 地图烘焙、接缝和区域 Inspector
          Dialogue/          # 对话编辑工具
      Tests/
        EditMode/
          Game.Tests.EditMode.asmdef
      Settings/
        URP/
        Input/
        Addressables/
  Packages/
  ProjectSettings/
  .gitignore
```

## 5. 场景组织

- [BootstrapEntry.unity](../Assets/_Project/Scenes/BootstrapEntry.unity) 是构建列表的启动场景，包含 `GameBootstrap`、`SessionMenu`、`SessionLauncher` 与 `Game.UI` 的标题和联机会话界面。旧 [Bootstrap.unity](../Assets/_Project/Scenes/Bootstrap.unity) 保留供编辑器回退。启动时没有常驻 Runner。每次入房创建一个 `NetworkRunner`，清理完成后才能再次入房。
- `Cells/`：一个区域由一个或多个 Cell 组成，每个 Cell 对应一个 additive 场景，命名 `Cell_<区域>_<编号>`。
- 不把玩法对象直接放在 Bootstrap 场景里。
- Cell 场景只放静态内容 + 刷怪点，动态对象由主机生成。
- M2 灰盒的接缝需求判断在 `Game.World`，Fusion 场景操作和就绪状态在 `Game.Network`。Bootstrap 负责装配需求判断，Gameplay 移动模拟读取接缝状态。
- Bootstrap 把 World 中的森林路线资产注入 Network 定义的路线接口。场景管理、出生和移动共用同一份配置。玩家生成只通知加入与离开，Gameplay 内的遭遇负责胜负和重试。Gameplay 通过 `ICellActivity` 报告战斗和救援保留需求，Network 不引用玩法实现。

### 5.1 当前三格灰盒的代码入口

| 要改的行为 | 从这里读起 | 关注点 |
|---|---|---|
| 开房、加入和退出 | [SessionMenu](../Assets/_Project/Scripts/Bootstrap/SessionMenu.cs) → [SessionLauncher](../Assets/_Project/Scripts/Network/Session/SessionLauncher.cs) | 注入路线、校验三格目录、创建 Runner、处理关房及清理 |
| 人数与出生 | [ForestRoute](../Assets/_Project/Content/Config/ForestRoute.asset) → [PlayerSpawner](../Assets/_Project/Scripts/Network/Spawning/PlayerSpawner.cs) | 出生点数量决定房间人数，主机分配空位并发出入队事件 |
| 预取和放行 | [ForestCellSeam](../Assets/_Project/Scripts/World/ForestCellSeam.cs)、[CellStreamingState](../Assets/_Project/Scripts/Network/Streaming/CellStreamingState.cs)、[CellSceneManager](../Assets/_Project/Scripts/Network/Streaming/CellSceneManager.cs) | 分别负责空间条件、主机状态与确认、各端场景操作与地面检测 |
| 移动和救援 | [NetworkPlayerMotor](../Assets/_Project/Scripts/Gameplay/Player/Movement/NetworkPlayerMotor.cs) → [玩家组件](../Assets/_Project/Scripts/Gameplay/Player/) | 输入与移动按 tick 推进。生命、战斗、救援、表现分别维护 |
| 交互和结算 | [NetworkPlayerInteraction](../Assets/_Project/Scripts/Gameplay/Interaction/NetworkPlayerInteraction.cs)、[GrayboxEncounter](../Assets/_Project/Scripts/Gameplay/Encounter/GrayboxEncounter.cs) → [结果界面](../Assets/_Project/Scripts/UI/GrayboxRoundResultView.cs) | 主机校验开门、结算团灭。UI 读取结果并请求重试 |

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
| Weather | P2 | 区域天气表现（已接入） |
| DayNight | P2 | 昼夜（已接入房间模拟时间） |

模块细节：Bootstrap/Session/Player/Interaction 见 [06-gameplay.md](06-gameplay.md)，NetworkCore 见 [05-network.md](05-network.md)，WorldStreaming 见 [08-world.md](08-world.md)，Combat/EnemyAI 见 [07-combat.md](07-combat.md)，Save 见 [09-save.md](09-save.md)，Audio 见 [10-art-audio.md](10-art-audio.md)。

## 相关文档

- [04-adr.md](04-adr.md)：关键决策
- [05-network.md](05-network.md)：网络层规则
- [13-coding-standards.md](13-coding-standards.md)：代码规范

### 本地 UI 与输入（ADR-015）

Bootstrap 注册 Game.Core 的 IInputContextStack 和 Game.UI 的 IUIStack。Core/Input 负责按能力合并权限，UI/Stack 管理显示顺序与遮挡，UI/Input 从现有 Input System 读取取消动作并应用光标策略。Gameplay 仅读取 Core。Scripts/UI/HUD 放 HUD 控件。Game.Editor 提供双栈回归检查。

## 配置生成目录

根目录 GameConfig 保存 Excel、XML 定义和导出工具。Assets/ThirdParty/Luban 下 Luban.Runtime 单独允许 unsafe，Game.Core 引用它并在 Config/Generated 编译生成代码。Content/Data/Binary 存放只读配置，调试 JSON 留在 GameConfig/Output/Json。

Game.Bootstrap 引用 Unity.Addressables 和 Unity.ResourceManager，负责读取 GameConfig 标签的 TextAsset。Game.Core 的 ConfigService 持有解析后的表，业务通过 IConfigService 查询。

背包数据和增删命令位于 Gameplay/Inventory。UI/Backpack 按需加载窗口，Game.UI 引用现有 Unity.Addressables 和 Unity.ResourceManager。NetworkPlayerInventory 负责同步，InventoryService 负责背包快照与恢复，角色档读写由 Gameplay/Persistence 负责。

Gameplay/Character 维护本地 CharacterStats 与既有战斗参数的读取适配。UI/Character 负责角色窗口，UI/HUD/HudWindowLauncher 统一加载和释放会话窗口，UI/Stack/WindowButton 负责绑定按钮。

## 玩法与网络脚本导航

| 要改的内容 | 目录 |
|---|---|
| 属性、成长、伤害与战斗规则 | Gameplay/Character 下的 Attributes、Progression、Combat |
| 玩家输入、移动、状态、战斗、生命、背包同步和表现 | Gameplay/Player 下对应的功能目录 |
| 怪物决策、感知、移动、攻击与表现 | Gameplay/Monster |
| 胜负与重试 | Gameplay/Encounter |
| 背包操作与装备条件、词条转换 | Gameplay/Inventory、Gameplay/Equipment |
| 会话、出生、分区流式加载 | Network 下的 Session、Spawning、Streaming |

保留原程序集。旧技能定义位于 Gameplay/Legacy/Definitions，对应资源位于 Content/Config/Legacy。新数值改 GameConfig 下的 Excel 表。

玩家和怪物通过 ICombatant 提供战斗属性，CombatHit 处理减伤、暴击和扣血。NetworkPlayerInventory 单独同步背包，NetworkPlayerHealth 保留属性、生命、经验与救援状态。

Gameplay/Loot 保存掉落规则和怪物掉落的网络状态，Interaction 负责选取目标，Player/Inventory 在主机执行入包，UI/HUD/LootPrompt 负责拾取提示。

Gameplay/Equipment/EquipmentComparison 按部位对比装备词条，UI/Backpack/EquipmentText 统一格式化。Gameplay/Inventory/QuickSlots 维护本地物品绑定，Gameplay/Accounts/CharacterPreferences 按角色保存偏好，UI/HUD/QuickSlotBar 读取输入并复用背包使用命令。没有新增网络字段。

Gameplay/Character/Buffs/BuffRules 处理计时、周期数值和属性修正，NetworkPlayerHealth.Buffs 管理主机状态与清理。CharacterStats 向角色 HUD 发布本地效果变化。

Character/Combat/SkillRank 解析技能等级。CharacterAttributes 仅在重算属性时查表，FinalStats 中的 ActiveRank 和 SlamRank 供战斗和角色面板共同读取。

Gameplay/Monster/Spawning 负责区域描述、选点和种群。CellSceneManager 提供已就绪的实际场景，Network 不引用 Gameplay。编辑器菜单和预览位于 Game.Editor。

Gameplay/Player/Inventory 下的 PlayerStatisticsService 维护单角色统计，AchievementService 按配置计算达成状态并处理奖励。NetworkPlayerInventory.Achievements 将主机结果同步给玩家，UI/Achievements 通过 IAchievementProgress 读取进度。主机按角色创建独立实例，随玩家离房释放。


GameBootstrap 注册 Game.UI 的 UISounds 并于 LateUpdate 提交当帧界面反馈。该服务只读背包结果并转发原有命令，不新增网络消息。

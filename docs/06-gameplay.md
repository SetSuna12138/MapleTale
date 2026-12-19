# 核心玩法模块

玩家输入从 `Player/Input` 进入 `Player/Movement`，状态裁决见 `Player/State`。生命组件在 `Player/Health`，独立的背包同步组件在 `Player/Inventory/NetworkPlayerInventory.cs`。装备限制与词条转换见 `Equipment/EquipmentRules.cs`。

> 会话流程与基础玩法模块。战斗见 [07-combat.md](07-combat.md)，世界流式见 [08-world.md](08-world.md)，存档见 [09-save.md](09-save.md)。

## 1. Bootstrap

[GameBootstrap](../Assets/_Project/Scripts/Bootstrap/GameBootstrap.cs) 保持启动对象常驻，设置 60 FPS 目标，销毁时清理 `Game.Core.Services`。现有灰盒通过场景序列化引用和 `SessionMenu.Awake` 装配路线。启动时注册独立的 IUIStack 和 IInputContextStack，并装配 UIInputRouter。

后续新增共享服务由 Bootstrap 注册，业务代码通过接口读取。只有 Bootstrap 可以使用 `DontDestroyOnLoad`。

[BootstrapEntry](../Assets/_Project/Scenes/BootstrapEntry.unity) 首屏显示标题和「开始游戏」。点击后显示「创建房间」「加入房间」和加入码输入。连接期间禁用房间操作，失败后可重试。进场后收起标题和背景，右上角保留会话状态与「离开房间」。会话清理结束后回到房间选择。

## 2. Session

- 主机点 Host 后创建 8 位加入码，客人点 Join 连接相同 Region 和加入码的房间。主机可独自进房。独立的单人模式、准备大厅和自动内容版本校验尚未接入，联机前手动统一包版本。
- 各端先解析三格目录，再创建 Runner。主机加载 A，在显示加入码前加载 B、检查落脚地面并卸载 B，再生成跨格状态、门、靶标和玩家。Join 端跟随房间场景。Runner 启动时未传入初始场景，Fusion 可能记录 `StartGameArgs.Scene` 为空的提示。以随后能否加载 A、生成玩家和清理会话判断启动结果。
- 主机使用 `StartGameArgs.PlayerCount = Route.Capacity` 指定本房间容量。四个出生点决定当前上限。不要通过修改 SDK 全局默认值来调整这条路线。
- 退房后清理本轮场景和连接。主机退出时会话结束，所有客人退回菜单。详见[加载和断线处理](05-network.md#5-场景与流式加载)。

## 3. Player

- 移动由代码驱动，动画只做表现（避免 Root Motion 与网络预测冲突）。
- `NetworkPlayerMotor` 驱动 Fusion 的 `NetworkCharacterController`。Bootstrap 内的旧单机玩家对象、网络玩家预制体上的旧 `PlayerMotor` 都保持停用，防止重复移动。
- 普通走跑换向时，水平速度在同一个模拟 tick 对准相机相对输入，并保留速度大小供移动控制器继续加速或限速。松开输入时按原制动减速，角色朝向继续平滑转动。
- `LocalPlayerCamera` 只启用本地玩家的 Cinemachine 相机。`PlayerInputReader` 读取 Player 动作表。网络输入结构见 [PlayerTickInput](../Assets/_Project/Scripts/Gameplay/Player/Input/PlayerTickInput.cs)，预测与纠正见[网络规范](05-network.md#4-预测与手感)。
- 本地相机的默认环绕距离为 4 米。鼠标滚轮向上拉近、向下拉远，可调范围为 2.5–7 米。该范围控制玩家可选的距离，Cinemachine 的避障仍可在贴墙时临时把镜头拉近。
- Bootstrap 的 `SessionLauncher._playerPrefab` 默认生成 [NetworkPlayer_StylizedFemale](../Assets/_Project/Content/Prefabs/NetworkPlayer_StylizedFemale.prefab)。原灰盒 `NetworkPlayer` 保留备用。两个预制体独立保存，复用相同的移动、交互、相机、战斗和救援组件。
- `NetworkPlayerMotor` 采集输入并在模拟 tick 驱动移动和战斗。`NetworkPlayerCombat` 推进普攻、主动技能和冷却。`NetworkPlayerHealth` 负责生命和回合行动限制，`NetworkPlayerRevive` 校验救援并同步进度，`PlayerPresentation` 根据同步结果更新姿态与进度条。

### 玩家状态机

[PlayerStateMachine](../Assets/_Project/Scripts/Gameplay/Player/State/PlayerStateMachine.cs) 根据已有的 Fusion 数据推导只读的 `PlayerState`。生命状态决定行动权限，移动与动作可以同时发生，例如走路时普攻。

| 维度 | 状态和规则 |
|---|---|
| 生命 | 主机同步 HP。大于 0 为 `Alive`，归零为 `Downed`。倒地或回合结束时停止主动移动、跳跃、交互和战斗，清除输入缓冲，保留重力。存活玩家在回合结束时保持站立。 |
| 移动 | 接地时按水平速度判断 `Idle`、`Walk`、`Run`。低于 0.1 m/s 视为静止，走跑分界取普通速度和冲刺速度的中点，当前为 7.5 m/s。离地时上升为 `Jump`，其余为 `Fall`。从空中回到地面时显示一帧 `Land`。 |
| 动作 | `PlayerCombatAction` 含 `None`、`BasicAttack`、`Skill`、`Dodge`、`Slam`。普攻接管水平移动和转向，起手沿当前面向踏步，其余时间保持水平位置。女角色环斩时保持水平位置，砸地和闪避也接管位移。动作优先级见[战斗规范](07-combat.md)。 |

`NetworkPlayerMotor.FixedUpdateNetwork` 在主机与预测端按同一顺序推进每个 tick。

1. `NetworkPlayerCombat` 读取输入序号，主机结算当前动作的命中。`PlayerStateMachine.StepAction` 判断动作结束、缓冲过期与下一次起手，战斗组件写回 Fusion 状态。
2. 移动组件用更新后的动作推导 `PlayerState`，更新跨格保留、跳跃缓冲和离地宽限。`StepMovement` 决定停止、等待输入、闪避、普通移动或冲刺，以及本次能否起跳。闪避起手当 tick 接管位移，缺少新输入时仍沿已记录方向推进。
3. `NetworkCharacterController` 执行移动，`NetworkPlayerMotor` 继续限制未就绪格的边界。移动指令决定速度上限，实际移动状态取决于碰撞和加减速后的速度。

`Render` 在各端更新 `NetworkPlayerMotor.PresentedState`，只用上次渲染的移动状态识别落地。渲染历史不参与跳跃、伤害或冷却计算。普攻动画序号与上次起手 tick 由 [Fusion 同步](05-network.md#4-预测与手感)，不额外发送 RPC。

女角色的 `PlayerAnimation` 优先显示倒地，其次显示当前动作，最后按移动状态切换。落地表现保留约 0.1 秒，起跳和战斗可立即打断。普攻结束后，原地静止时在剩余轮换窗口内显示战斗待机。女角色播放专用倒地片段，原灰盒角色由 `PlayerPresentation` 旋转外观节点。救援条独立显示。详见[角色动画](10-art-audio.md#玩家动画状态)。

## 4. Interaction

- 救援由 `NetworkPlayerRevive` 处理。旧测试门和 C 石门已从会话中移除，开门交互实现留供后续交互物复用。接入更多交互对象时再评估通用 `IInteractable` 的距离检查、触发和提示接口。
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
BootstrapEntry 标题页 → 开始游戏 → 创建房间 / 按码加入 → 进入 A → 全队探索 A、B、C → 离开房间 → 返回房间选择
                                      ├─ 局部遭遇获胜 → 继续探索
                                      └─ 全队倒地 → 主机 Retry → 回到起点
```

- 主机上的 `NetworkPlayerMotor` 通过 `ICellActivity` 报告普攻、技能或倒地期间到过的最远格。动作结束或倒地解除后，主机重新判断是否可以卸载。
- 结果界面读取主机同步状态，晚加入者也显示当前结果。仅主机能在失败后重试。M1 回归模式额外显示全队胜利。
- 后续流程计划增加 Lobby、玩家列表、准备与开始、设置和正式通关结算。拾取和奖励在主机确认时入账，归属见[存档规范](09-save.md)。
- 联机暂停只打开本地菜单，世界继续推进。语音使用外部工具。
- 入房默认锁定并隐藏光标，鼠标转向，滚轮缩放。按 Tab 切换为自由光标，可点击 HUD，保留移动，暂停镜头输入和普攻。再次按 Tab 返回。锁定时切出游戏会释放光标，回来后按 Tab 重新锁定。背包、角色栏及模态窗口暂时接管鼠标，关闭后恢复原模式。离房恢复菜单光标。

## 相关文档

- [03-architecture.md](03-architecture.md)：模块优先级与程序集
- [05-network.md](05-network.md)：权威划分与同步规则
- [07-combat.md](07-combat.md)：战斗与物理层
- [09-save.md](09-save.md)：存档

### 界面与本地输入

在窗口根节点挂 UIPanel，沿用 SetActive 显隐。Layer 决定显示顺序，Covers Below 临时关闭下层面板的交互和射线，Policy 单独选择输入策略。纯提示需将 Graphic 的 Raycast Target 关闭。窗口置顶不改变输入顺序。每个面板禁用时只释放自己的句柄。

- None 不申请输入。会话鼠标模式由 GameplayCursor 独立管理。
- Inventory 继承移动、跳跃和冲刺，禁止镜头、战斗和世界交互。取消键关闭窗口。
- Modal 另外阻止移动、跳跃、冲刺和快捷键。房间页取消时优先退出文本编辑，再返回标题。结算保留 HUD 的离开按钮。
- 无界面时可通过 Services.Get<IInputContextStack>() 独立 Push，持有句柄并在结束时 Remove。空栈允许所有能力，光标恢复启动状态。每项能力以上层显式声明为准，同层禁止优先。变更时重算，平时读取缓存。

PlayerInputReader 过滤本地输入，NetworkPlayerMotor 清理尚未提交的受限按键，LocalPlayerCamera 同步控制 Cinemachine 旋转和缩放。保持 Fusion 协议和主机裁决不变。

### 启动配置

GameBootstrap.Awake 注册 IConfigService 并异步预载表。SessionMenu 创建或加入房间前等待同一次初始化，失败时恢复房间操作并允许重试。业务在主线程使用 Services.Get<IConfigService>()，就绪后通过 TryGetItem 或 Tables 查询。配置为共享只读数据，禁止修改生成对象的引用字段。

### 本地背包原型

SessionMenu 成功进房后创建空的 IInventoryService，退出后注销。容量来自 TbInventory 的方案 1。InventoryModel 对外只读，TryAdd 优先补堆叠，TryRemove 从末尾跨堆叠扣除，数量或空间不足时整笔失败。TryDiscard 按格子和预期 ID 校验。Sort 按类型、品质降序和 ID 整理并合并同类堆叠。每次成功操作通知一次。当前未接入主机权威、掉落发放或存档。

顶部背包入口按需实例化 UI/BackpackWindow，在本次会话内复用。Inventory 输入策略保留移动，禁止镜头、战斗和世界交互。关闭用 Esc、右上角或再次点击入口。分类 1–4 分别为装备、消耗品、材料、任务。所有物品以配置名和品质色占位。丢弃每次一件，需二次点击确认，切换选择或翻页取消。

### 角色栏与本地属性

SessionMenu 在启动 Runner 前注册 CharacterStats。仅本地输入权威角色在首次渲染时绑定，Render 对比同步属性版本、生命与魔力，只有变更才通知 UI。离开会话后注销。HUD 和角色窗口共享这一份数据。生成时按 _profileId 获取角色配置，生命、战斗和移动组件与角色栏共用该记录。

角色栏根据 FinalStats.ProfileId 读取 TbCharacter。绑定前显示等待状态，解绑后清空。基础属性按“初始 / 当前”展示 Excel 原值与包含成长、装备和 Buff 的最终值。战斗栏名称跟随角色的技能引用，SlamId 为 0 时不显示下砸伤害。初始魔力为配置上限，经验为零，暂未接入消耗和经验奖励来源。点击已穿戴的装备可卸下。角色页与背包共用窗口加载器和输入策略，可以保留移动，用 ESC 关闭。

### 角色属性计算

每名玩家的状态权威在 NetworkPlayerHealth 中维护独立的 CharacterAttributes。仅在模拟阶段从权威端调用下列接口。客户端通过 Fusion 读取 FinalStats、Hp 和 Mp，无需计算装备或 Buff 来源。

- SetLevel 接收目标等级和每级增量，按目标等级与表中初始等级之差计算。调用时需提供完整成长项。
- ReplaceModifiers 按来源类型和 ID 整组替换，装备建议用槽位 ID，Buff 用实例 ID。RemoveModifiers 删除指定来源。
- 最终值为（基础值 + 成长固定值 + 装备固定值 + Buff 固定值）乘以（1 + 全部百分比基点之和 / 10000）。1000 基点表示 10%。整数在最后四舍五入。暴击率的固定增量是百分点。
- 生命上限至少为 1，暴击率限制为 0–100%，暴击伤害至少为 100%。提升上限不回复，降低上限只截断超出的当前值。重试保留加成并回满，救援复活恢复当前生命上限的 50%，向上取整。
- Buff 到期机制尚未接入。攻击、技能伤害和下砸伤害独立加成。主机迁移或存档需要另行恢复来源列表。

在 Unity 菜单 Tools/Project/Validate Config Tables 运行配置与属性计算检查。

### 等级与伤害规则

Excel 中的基础生命、魔力、力量、敏捷、智力、防御和基础攻击按 1 级数值填写。初始 Level 指定出生等级。升到第 L 级时先加初值的 5% × (1 + floor((L − 1) / 40))，再在 20 的倍数级把累计值乘 1.05。11 级额外加初值 × (2 / 1.05 − 1.95)，使 20 级精确为两倍。保留小数到最后取整。每级额外成长项和装备、Buff 在曲线之后计算。暴击和暴伤按初始百分点加各自曲线系数 × (L − 1)² 计算。移动速度不随等级成长。

主机 GrantExperience 接收正整数经验，连续升级并保留余量。需求为 4L³ + 10L² + 86，70 级起乘 1 + 0.03 × (L − 70)，100 级以后沿用同一规则，四舍五入为整数。SetLevel 直接设级时清空经验。尚未接入击杀、任务等经验来源。

技能威力为（基础攻击 + 力量或智力 × 主属性系数）× 技能倍率，随后叠加对应技能修正。角色栏显示该威力的整数值。实际命中时乘 K / (防御 + K)，由主机独立判定暴击，最后四舍五入为整数，允许 0 伤害。DamageRules.Expected 仅计算未取整的理论均值。

### 背包操作

输入权威通过 RPC 提交操作、格子、物品编号、实例编号和版本。状态权威分别维护每名玩家的背包，校验存量和角色状态后更新属性、生命和魔力。背包与装备通过 Fusion 网络数组同步，UI 只绑定本地玩家的副本。背包内容会随玩家对象复制给其观察者，不适用于需要私有背包的正式服务器。

换装时原装备回到新装备所在格子。单独卸下必须有空格。满血、满魔、倒地及回合结束时不会扣除无效药水。装备提高上限不会自动回复。重试保留物品和穿戴，离开会话后不存档。

### 装备实例

ItemId 指向 Excel 模板，InstanceId 标识单件装备。由主机在容量检查通过后分配正整数，同一进程内不同玩家不会共用编号。普通物品的 InstanceId 为 0。装备随 ItemStack 整体移动，排序按模板和实例编号稳定区分同款。角色栏和背包详情中的 #数字 为该实例的编号。

背包和装备栏共用 64 位编码。高 32 位为模板 ID，低 32 位为普通物品数量或装备实例编号的相反数。主机和客户端须同步升级。UI 通过 IInventoryService 请求操作，主机校验背包版本、格子、物品 ID 和实例 ID。装备不能通过 TryRemove 按模板批量删除。指定丢弃需传入实例编号。

当前只保证运行期间的身份，退出房间不保存，进程重启或 Unity 域重载后可能重用编号。后续接入存档时应持久化实例和分配器或改用服务端全局 ID。强化、耐久、独立词条尚未接入。

靠近地面掉落物后按 F 或手柄北键拾取最近一组。使用现有 Interact 输入权限，拾取优先于开门。玩家共享掉落，先成功入包者获得。满包可腾出空间重试。

## 装备与消耗品快捷栏

背包选中装备后，括号显示相对同部位已穿装备的词条差值。固定值、百分比和暴击百分点分别显示。这里没有计入角色成长、其他来源或最终取整。角色栏点击已穿装备查看详情，再点卸下装备。

快捷栏按配置表顺序预置初始消耗品。背包在窗口层最前方时，选中消耗品后按 1–9 或点击快捷格进行绑定。同一物品再次绑定同一格会解除，换格会移动并替换目标格。关闭背包后数字键或点击使用。绑定只在本次会话保留。使用前检查 Shortcut 输入权限，实际消耗仍由主机校验。

角色 HUD 在顶部快捷入口下方显示本地状态名称与剩余秒数。绿色表示增益，红色表示减益。节点仅创建一次，效果或倒计时秒数变化时刷新，不拦截输入。

技能随角色等级自动成长。右下 HUD 显示技能等级、按键、耗蓝与剩余冷却，魔力不足标红。角色栏显示技能伤害和倍率。魔力可通过背包或快捷栏的魔法药水恢复。

## 角色贴地与接触阴影

主机在生成前从出生点上方 2 m 向下检测 3 m，使用 Default 和 World 层，忽略触发器。可站立表面上方给胶囊底部保留 5 mm，检测失败沿用配置。复活沿用首次生成位置。
女角色预制体内置一份 VFX_GroundShadow，采用 Unity Quad 和项目自制 URP 渐变材质，随角色复用。角色根节点应位于脚底。阴影贴合地面法线，离地 3 m 时消失。
在 Play Mode 选中站立角色，执行 Tools/Project/Measure Selected Player Ground Gap。对比胶囊与蒙皮最低点的离地值。服饰也参与测量，请配合侧视图检查待机动画。复测出生、复活、斜坡、跳跃和离房重进。

## 主城 NPC

九个点位使用 Codewart 的男女预设，分别覆盖披风、肩甲、护膝、护肘和胡须。NpcActor 只为未配控制器的 Humanoid 设置静态垂臂姿势。NpcHud 在角色 18 米内显示名称和称号，复用屏幕文字，当前不做墙体遮挡检测。
交互复用 Interact（F / 手柄 Y）。地面掉落优先，附近有可救援倒地队友时不发起交谈，否则在各 NPC 的配置距离内选最近者，无目标时沿用开门逻辑。对话使用 Popup 和模态输入，Esc 或按钮关闭。交谈仅显示本地引导，不发放任务、道具或传送。
验收：主城出生后靠近村长、杂货商，检查按键提示、称号与内容；按 Esc 后检查移动、鼠标模式和拾取。双人分别与不同 NPC 对话，检查退房重进、分区卸载和倒地救援。

## 对话推进

F 开始交谈，空格或按钮显示整句。出现选项后按数字 1 至 3 或点击选择。无选项的节点用空格继续或结束。Esc 随时离开。杂货商和仓库管理员可打开背包，铁匠和魔法师可打开角色栏。窗口跳转前释放对话输入。切换节点和关闭窗口时停止播放并释放语音句柄，迟到的加载结果不播放。配置见 GameConfig/README.md 版本 15。

## 任务前往

左侧条目打开详情。前往按可接、执行、提交、领奖阶段解析 NPC，战斗和拾取使用任务区坐标，抵达使用任务半径。到达后手动交谈或战斗。手动移动、跳跃、攻击、交互、技能、闪避、禁止移动、失去行动能力或任务目标变化时结束。活动任务可再次打开并停止导航。

## 地图点选导航

点击小地图展开区域地图。滚轮以鼠标为中心缩放，拖动平移，顶部可切换枫木村和巨树森林、定位自己或停止导航。左键点击地图后关闭并开始移动，橙色标记随实际可达终点更新。地图命令替换正在进行的自动移动，保留任务追踪选择。移动或战斗输入可打断。

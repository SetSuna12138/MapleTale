# MapleTale 配置表

在 Windows 上使用 .NET 10 Runtime、Windows PowerShell 和支持 7z 的 tar.exe。首次运行会校验本地压缩包并解压，无需联网。导表不依赖 Excel 应用或 Unity 编辑器。

## 日常改数值

1. 打开 Datas/Item 下的工作簿，修改第 4 行起的数据。A 列留空，B 列是稳定的整数 Id。已有 Id 不要重用。
2. 保存并关闭工作簿。双击 Export.bat，看到 Export OK 即完成。命令行使用 Export.bat -NoPause，单独校验使用 Export.bat -Check。
3. 检查 Output/Json 下的同名调试数据和 manifest.json。提交工作簿、定义、生成物和 Unity 的 .meta 文件，勿手改生成物。

| 表 | 说明 |
|---|---|
| Item | 物品定义。TypeId、QualityId、EffectId 分别引用下面三张表的 Id。Icon 填写图片完整 Addressables 地址，例如 `Assets/_Project/Art/UI/Items/UI_HealthPotion.png`，与 Unity 中注册的地址一致。 |
| ItemType | 装备、消耗品、材料、任务分类。全部是 UI 筛选条件，不需要独立分类。 |
| ItemQuality | 品质、颜色和排序。颜色以 # 开头。 |
| ItemEffect | 0 为无效果，其他示例为生命和魔力恢复。效果未接入玩法。 |
| Inventory | 方案 1 初始容量 105，上限 210 为示例。分页与格子尺寸由 UI 控制。 |

## 改结构

前 3 行依次为 ##var 字段名、##type 类型、## 中文说明。字段定义以 Defines/Inventory.xml 为准。新增字段需同步 XML 与 Excel，新增表还需在 XML 声明 bean、table 和工作簿路径。变更二进制结构时递增 SchemaVersion.txt，并将生成代码和数据成套更新。版本号与 SHA-256 放在调试清单里，不写入 Luban 数据流。

- Assets/_Project/Content/Data/Binary 存放游戏侧 .bytes。
- Assets/_Project/Scripts/Core/Config/Generated 存放 MapleConfig.Tables 和各表类型。
- Output/Json 仅用于开发比对，不随游戏打包。
- 主键重复、跨表引用无效、超出声明范围、空名称或初始容量超过上限会阻止发布。先在独立临时目录完成生成与校验。仅更新内容变化的文件。删表、改名后需核对并手动移除废弃输出及对应 .meta。
- 新增表需在 Default Local Group 注册对应 .bytes，地址为 Config/文件名.bytes，标签为 GameConfig。修改已有数据无需重建引用，出包前重新构建 Addressables。
- 启动时自动加载。Unity 菜单 Tools/Project/Validate Config Tables 可检查条目、二进制与重试。会话背包使用方案 1，尚未接入玩家存档。

## 来源与授权

- [Luban v5.2.0](https://github.com/focus-creative-games/luban/releases/tag/v5.2.0) 使用 Tools/Luban.7z，MIT 许可见 Tools/LICENSE.txt。升级时同步更新 Export.ps1 的版本和哈希并重新验证。切换工具版本前清理旧的本地解压缓存 Tools/Luban。
- [LubanLib](https://github.com/focus-creative-games/luban_examples/tree/74aa042bf8db5830b87fc2b14038e38bd655e737/Projects/Csharp_DotNet_bin/LubanLib) 的四个运行库源文件保留在 Assets/ThirdParty/Luban，附 MIT 许可。仅 Luban.Runtime 开启 unsafe，Game.Core 引用它。

## 角色与战斗配置（结构版本 8）

- Datas/Character/Character.xlsx 管理生命、魔力、基础属性、移动参数和四个技能 ID。1 对应 NetworkPlayer_StylizedFemale，2 对应 NetworkPlayer。暴击率 5 表示 5%。
- Datas/Combat/Skill.xlsx 管理普攻、主动技能、下砸、闪避和敌人攻击。Tick 为模拟帧，AnimationWindowSeconds 为秒。技能 0 表示未配下砸。
- Datas/Combat/Enemy.xlsx 管理怪物等级、品阶、生命、攻防、暴击、技能引用和AI 参数与预留的击杀经验。攻击间隔使用 CooldownTicks。

保存表格后运行 Export.bat。导出会校验角色和敌人的技能类型。预制体保留配置 ID、表现和碰撞层，导出不会改写预制体。重新构建 Addressables 后，主机和客户端需要使用同版数据。当前生命由 Fusion 同步，数值和成长公式见 docs/06-gameplay.md。

角色与怪物的 BaseAttack 为基础攻击。Skill 的 DamageType 填 Physical 或 Magic，MultiplierPercent 填 200 表示两倍，AttributeScale 为主属性系数，DefenseK 必须大于零。无伤害的技能占位行填 None 和 0。Character 的 CritCurve、CritDamageCurve 为每级平方项系数，单位是百分点。升级经验由等级公式生成，旧的 ExpToNext 列已移除。改表后运行 Export.bat 并重新构建 Addressables，同步更新主机与客户端。

## 物品与装备

- Item.xlsx 保留通用物品信息。StarterCount 为每个新角色的初始数量，TypeId 为 1 的装备必须不可堆叠。药水通过 EffectId 引用 ItemEffect.xlsx。初始容量最多 210 格。
- Equipment.xlsx 的 ItemId 对应物品 ID。Slot 1–6 依次为武器、头部、上衣、手套、鞋子、饰品。MinLevel 是最低穿戴等级。RequiredJob 填“不限”或 Character.xlsx 中的 Job 名称，按文本精确匹配。
- EquipmentBonus.xlsx 每条词条一行，Id 全表唯一，ItemId 可重复。Stat 对应属性枚举，Flat 是固定值，BasisPoints 是百分比基点。1000 表示 10%。所有来源固定值相加后，再乘以 1 加上合计百分比。CritPercent 的 Flat 为百分点。
- 20004 枫纹长剑仅作测试，初始数量为 0。主机可先填包，在 1 级确认穿戴受限，再用 Tools/Project/Level Up Once (Host) 升至 2 级测试换装。该菜单只在编辑器可用。

新建 Host 后通过 Tools/Project/Fill Test Backpack (Host) 补充测试物品。Tools/Project/Validate Inventory 检查药水、换装、卸下和容量边界。装备与背包只在本次玩家对象的生命周期内保留，没有写入存档。

ItemId 对应物品模板。装备的 InstanceId 由主机在运行时分配，无需在 Excel 填写。通过 Tools/Project/Validate Inventory 可检查同款装备交换、整理、丢弃和网络编码往返。

## 怪物配置

在 Datas/Combat/Enemy.xlsx 中每行配置一种怪物。Id 对应 GrayboxTarget 组件的 _enemyId。1 保留给原有训练靶标。Rank 可填训练、普通、精英或首领。训练品阶使用原地定时攻击，其余品阶启用 AI，Level 仅作标识，表中给出对应等级的实际属性，无需套用玩家成长倍率。

SkillId 指向 Skill.xlsx 中 Kind 为 Enemy 的行。物理攻击看力量，魔法攻击看智力。攻击半径、间隔、技能倍率和防御常数均由技能表提供。CritPercent 填 5 表示 5%，CritDamagePercent 填 150 表示暴击造成 1.5 倍伤害。

MoveSpeed 单位为米/秒，AggroRadius 和 LeashRadius 单位为米，脱战半径不能小于警戒半径。PatrolRadius 为出生点周围的巡逻半径，0 关闭巡逻。IdleSeconds 是巡逻前待机时间，RespawnSeconds 是死亡到重新出现的等待时间，0 关闭重生。ExpReward 仍未发放。新增记录不会自动生成场景对象。

## 掉落表

配置版本 9 新增 GameConfig/Datas/Combat/Drop.xlsx。EnemyId、ItemId 引用怪物和物品，Chance 是万分比，MinCount 到 MaxCount 含两端，Lifetime 单位秒。各行独立判定。每只怪物的各行保留秒数除以重生秒数向上取整后求和不得超过 24，不重生时每行按 1 个槽计算。

## 状态效果

版本 10 新增 Datas/Combat/Buff.xlsx。SkillId 关联技能，Active、Slam 起手给自身施加 AttackUp 或 Regen，Enemy 成功造成非致死直接伤害后给玩家施加 Slow 或 Poison。同一技能同一类型只能有一条。DurationTicks 是持续 tick 数，IntervalTicks 对周期效果为正数，其他填写 0。Amount 对攻击和减速为万分比，对回血和中毒为每次固定生命值。

## 主动技能等级

配置版本 11 新增 Datas/Combat/SkillLevel.xlsx。SkillId 关联 Skill.xlsx 的 Active 或 Slam。Rank 从 1 连续递增，RequiredLevel 从 1 严格递增。ManaCost 是实际耗蓝，BonusPercent 是相对基础倍率增加的百分点，ReductionTicks 是相对基础冷却减少的 tick。一级增量均为 0。技能效果仍通过 Buff.xlsx 的 SkillId 关联。普攻、闪避和敌方技能保持基础配置。

## 刷新表

版本 12 增加 Datas/Combat/Spawn.xlsx。Id 为行主键，ZoneId 匹配场景中 MonsterSpawnZone 的编号，Name 为区域说明，EnemyId 关联 Enemy.xlsx，Count 为目标数量，Spacing 为最小出生点间距，SafeRadius 为玩家避让距离，单位米。每个区域实例最多 32 只。重生时间沿用 Enemy.xlsx 的 RespawnSeconds。

## NPC 配置

Datas/Character/Npc.xlsx 从第 4 行录入。Id 全局唯一，Name 为显示名称，Type 为功能键（见下表），ModelId 为 0 时未绑定模型。SceneId 使用 Unity 场景名，不含扩展名。Position 以英文逗号分隔世界坐标 X,Y,Z，Rotation 为绕 Y 轴的角度，MiniMapIcon 为图标键，InteractionRange 为正数，单位米。
主城九个点位见下表。场景中的 MapPoint.TargetId 对应 NPC 编号，MapPoint.Id 保持独立。坐标为录入时的快照，后续移动点位要同步修改表格。保存后执行 Export.bat，再构建 Addressables。通过 IConfigService.Tables.TbNpc.GetOrDefault(id) 查询。

| ID | 区域 | NPC | Type | MapPoint | 规划功能 |
|---|---|---|---|---|---|
|1001|中央广场|村长|Quest|hub.elder|主线任务、新手引导|
|1002|商业街|东市杂货商|Shop|hub.market|药水、消耗品|
|1003|铁匠铺|铁匠|Blacksmith|hub.smith|装备购买、强化（预留）|
|1004|魔法屋|魔法师|SkillTrainer|hub.mage|技能学习|
|1005|公会大厅|公会管理员|Guild|hub.guild|公会管理|
|1006|住宅区|仓库管理员|Storage|hub.storage|物品存储|
|1007|村口|守卫|SideQuest|hub.guard|支线任务|
|1008|北侧山谷入口|森林巡逻员|Guide|hub.patrol|森林区域引导|
|1009|南侧码头|船夫|Transport|hub.boatman|后续地图传送|

配置版本 14 增加 Title（头顶功能称号）和 Greeting（交谈内容）。ModelId 1 至 9 按 NPC 1001 至 1009 顺序记录外观方案。模型为各 MapPoint 的场景预制体实例，部件开关和缩放保存在实例覆盖中，改 ModelId 本身不会替换模型。更换模型时同步维护编号与实例。

## 对话配置（版本 18）

Npc.xlsx 保留 Title，以 DialogueId 取代 Greeting。旧问候已迁入 Datas/Dialogue/Localization.xlsx。所有编号从 1 开始。
1. Localization.xlsx 的 ZhCN 必填。系统语言为英文且 En 不为空时显示英文，其他情况回退中文。NPC 名称、称号与窗口固定按钮仍用中文。
2. Dialogue.xlsx 的 SpeakerId 指向 NPC，TextId 指向本地化行。无可用选项时 NextId 指向下一句，填 0 结束。VoiceId 填 0 表示无语音。
3. DialogueOption.xlsx 按表格顺序显示每个 NodeId 的选项，最多三项。Action 与 Condition 可用组合为 Next / Always、Close / Always、Backpack / HasBackpack、Character / HasCharacter。Next 和任务事件需要填写目标节点 NextId，其余填 0。任务条件见下文。
4. Audio.xlsx 的 Address 填项目中实际 AudioClip 的 Addressables 地址，Volume 取 0 至 1。当前无配音，保留空表。新增录音需自行登记音频地址，不给音频添加 GameConfig 标签。
5. 修改后运行 Export.bat -Check 校验，再执行 Export.bat 导出，打包前重建 Addressables。主城对话仍是客户端本地引导，没有交易或任务结算。

## NPC 对话节点编辑器（Windows）

Unity 菜单 Tools → Project → Dialogue Editor。选择 NPC，点节点卡片编辑中英文、说话人和语音 ID。共享文本只想改一处时先拆成独立文本。点击连线按钮后选目标卡片，或用「＋ 节点」创建并连接，Esc 取消。每个节点最多三个选项。支持跳转、结束、打开背包、打开角色栏和任务事件。

编辑前关闭占用表格的 Excel。退出播放模式后点「校验」和「保存 Excel 并导表」。写回 Dialogue、DialogueOption、Localization，NPC 入口和音频资源仍在 Npc、Audio 表维护。保存会备份到 GameConfig/Backups/Dialogue 并调用 Export.ps1。导表失败会还原工作簿。外部修改后需重新读取，这会丢弃窗口中的未保存改动。脚本重编译前请先保存。

## 对话任务（版本 18）

在 Datas/Dialogue/Quest.xlsx 配置任务。Id 取 1–32，每个任务占用玩家网络状态的两位。Name 为编辑器名称，AcceptNpc、SubmitNpc、RewardNpc 对应接取、提交、领奖的 NPC 编号。ItemId 和 Count 指定一种物品及数量。改表后重新读取编辑器并导表，奖励提示文案需同步调整。

为选项选择事件和关联任务，再连接成功后的节点。事件必须由任务表指定的 NPC 说出并在该 NPC 身边触发。

| Action | Condition | 成功后 |
| --- | --- | --- |
| AcceptQuest | Available | 进行中 |
| SubmitQuest | Active | 已提交 |
| ClaimQuest | Submitted | 发奖并标为已领取 |

普通 Next 可选 Always、Available、Active、Submitted、Rewarded，后四种需填 QuestId。无任务关联时 QuestId 为 0。无可见选项时走节点的 NextId。任务状态保存在 NetworkPlayerInventory 上，随玩家网络对象销毁而清除。主机核对行动状态、交互距离、任务阶段与背包容量。只在选择事件时发请求，不在每帧扫描任务。


任务栏默认按可领奖、进行中、可接取的顺序选择追踪目标。点击未完成任务可指定追踪目标。黄色 ! 表示可接取，? 表示可提交或领奖。远处仅保留追踪目标的边缘标记，坐标取自 Npc.xlsx。收起面板不影响追踪。Tools → Project → Validate Quest Rules 可检查阶段切换、目标与地图边缘投影。

## 任务目标配置

每条任务一个目标。接取后才开始累计，达到 Required 后切回 SubmitNpc。对话节点的 SubmitQuest 选项自动检查完成度。主机复核进度和 NPC 距离，达标与提交是两个独立步骤。

| Objective | TargetId | Required | X、Z、Radius |
| --- | --- | --- | --- |
| Talk | NPC 编号 | 1 | 留 0，按 F 交谈时验证距离 |
| Kill | 怪物编号 | 击杀数 | X、Z 为小地图引导点，击杀归属沿用经验奖励 |
| Collect | 物品编号 | 累计拾取数 | X、Z 为引导点，只计成功拾取的地面掉落，不扣物品 |
| Reach | 0 | 1 | 世界坐标 X、Z 和水平半径（米），进入圆内即完成 |


## 第一章 · 雾起北谷

Quest.xlsx 的 PreviousId 为 0 时可直接接取，其他任务要求前置任务已领取奖励。导出时检查循环和缺失引用。客户端根据进度选择对话入口，主机独立校验前置条件。配置时每条任务各保留一个 AcceptQuest、SubmitQuest、ClaimQuest 选项，所属节点决定开场对白。同一个 NPC 发放的后续任务可以把领奖后的节点连接到下一任务入口。

主线依次为 1 初到枫木村 → 5 铁砧旁的一课 → 6 北门报到 → 2 第一课 → 7 第二课 → 8 断桩的元凶 → 9 无声的森林 → 10 送往森林城的急信。完成后开放公会和船夫支线。接取第 8 号任务后，主机允许在 102 区首次生成裂角兽，后续复活沿用怪物配置。怪物由房间共享，击杀只记给最后一击玩家。任务进度随玩家网络对象销毁清空。

联机验收时分别检查不同玩家的任务解锁、草地战斗、地面拾取、北谷首领刷新以及跨区后森林城联络员的头顶标记和 F 交互。联络员位于 Cell_Forest_01 的巨树平台。毒雾上桥和桥下巨兽是对话线索，未增加动态毒雾伤害或第二场首领战。

## 金币奖励（版本 19）

Combat/Enemy.xlsx 与 Dialogue/Quest.xlsx 末列 GoldReward 为每次击杀掉落或每次领奖的金币数，整数范围 0 至 100000000。填 0 关闭该行的金币奖励。修改后运行 Export.bat。玩家余额与道具数量由运行时 InventoryModel 管理，不写回配置表。

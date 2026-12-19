# MapleTale 配置表

在 Windows 上使用 .NET 10 Runtime、Windows PowerShell 和支持 7z 的 tar.exe。首次运行会校验本地压缩包并解压，无需联网。导表不依赖 Excel 应用或 Unity 编辑器。

## 日常改数值

1. 打开 Datas/Item 下的工作簿，修改第 4 行起的数据。A 列留空，B 列是稳定的整数 Id。已有 Id 不要重用。
2. 保存并关闭工作簿。双击 Export.bat，看到 Export OK 即完成。命令行使用 Export.bat -NoPause，单独校验使用 Export.bat -Check。
3. 检查 Output/Json 下的同名调试数据和 manifest.json。提交工作簿、定义、生成物和 Unity 的 .meta 文件，勿手改生成物。

| 表 | 说明 |
|---|---|
| Item | 物品定义。TypeId、QualityId、EffectId 分别引用下面三张表的 Id。Icon 是占位键，尚未绑定实际资源。 |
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

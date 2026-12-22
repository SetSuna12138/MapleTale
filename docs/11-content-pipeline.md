# 资源与内容管线

> 接资源、做配置表、写导入/校验工具前先读本文。

根目录 `Tools/Audio/` 中的音频制作脚本与各自的 `*Sources/` 共用相对路径，部分脚本还读取现有音效的导入模板。重生成前先核对输出文件，避免覆盖已采用的录音。`GameConfig/Tools/` 专供 Luban 导表。

**2026-12-21 历史图标迁移记录**。Codex 将原有 `Art/Res` 移至 `Art/UI/Icons`。成就.png 与 MapleTale_Bestiary_Icon.png 均为 1254 × 1254 的默认纹理，保留原压缩设置。两图 SHA-256 与 Git LFS 记录一致，目录及图片 GUID 未变。未查到场景、预制体或 Addressables 引用，预计同屏 0 张。仅归档，来源授权待核实，未做实机画面及性能验收。正式接入前按 UI 规范复核授权、Sprite 导入和显示预算。

## 1. Addressables 分组

目前工程有默认本地组和 `Region_Forest`。下表给出扩区时的分组规划。

| 组 | 内容 |
|---|---|
| `Shared` | 通用材质、UI、音效、字体 |
| `Region_Hub` | Hub 区域资源 |
| `Region_Forest` | 森林区域资源 |
| `Region_XXX` | 其他区域 |
| `Characters` | 玩家/敌人 |
| `Audio` | 音乐/音效 |
| `Localization` | 本地化 |

规则：

- 每个区域独立组，避免整包下载。
- 共享资源单独组，避免重复打包。
- 运行时只用 Addressables，禁止 `Resources.Load`。
- 句柄必须释放，泄漏检测纳入周检。
- 构建列表仅保留 BootstrapEntry。A、B、C 均以完整场景路径加入本地 `Region_Forest` 组，附加 `FusionScenes` 标签，随 Player Build 构建。Fusion 负责 Addressables 加载与常规卸载，退房时按 C、B、A 清场。
- 主机发布加入码前在 A 常驻期间加载 B、检查落脚并卸载，随后按需预取。三格共用一个本地场景包，单格卸载时其他格仍会持有依赖，扩区前重新评估分组。
- 保持远程目录关闭。远程目录的构建和加载字段保留 Profile 默认的 `Remote.BuildPath` 与 `Remote.LoadPath` 引用，避免构建报告读取空 ID。

## 2. 配置表

道具图标填在 `GameConfig/Datas/Item/Item.xlsx` 的 `Icon` 列。图片放入 `Assets/_Project/Art/UI/Items/`，导入为单张 Sprite，在 Default Local Group 注册与项目相对路径一致的 Address，例如 `Assets/_Project/Art/UI/Items/UI_HealthPotion.png`。路径区分大小写，带扩展名。改表后执行 Luban 导出。背包、快捷栏、角色装备位、装备详情、图鉴掉落及商店买卖列表与详情共用该路径，换绑或关闭时释放各自的加载句柄。

Default Local Group 下以 GameConfig 标签加载二进制，地址为 Config/<文件名>.bytes。文件名必须和生成的 Tables 构造函数请求的键一致。加载器复制 TextAsset.bytes 后在 finally 释放批量句柄。ConfigService 解析并验证默认容量和物品引用，成功后才发布整套表。运行时不读取调试 JSON。

- 小规模配置：ScriptableObject。
- 大规模表格（物品、任务、刷怪）：Excel/CSV → 二进制。
- 使用 [GameConfig](../GameConfig/README.md) 下的 Luban 导出工具，运行 Export.bat。
- 运行时只读，不直接读 Excel。
- 配置表带版本号，存档引用 ID 而不是索引。

## 3. Prefab 规则

项目内所有预制体统一从 `Content/Prefabs` 进入。根目录保留七个已有运行时预制体，含两种玩家预制体。UI/Common 存放通用窗口，UI/Combat/RoundResult.prefab 为原 Canvas.prefab，沿用原 GUID。角色外观归入 `Characters`，环境按共享与区域分组，技能特效及其专用依赖放在 `VFX/Skills`。不要在 Art 和 World 重复创建 Prefabs 目录。

美术资源按[总纲](art/00-art-bible.md)选读专项，导入及重导执行[制作流程](art/15-production.md)，交付附[验收记录](art/16-validation.md)。本节列出的存量资源保留原有引用。

### 角色美术资源

在 [Content/Prefabs/Characters](../Assets/_Project/Content/Prefabs/Characters/) 选用美术预制体。六个包共提供 24 个完整外观。美术预制体本身不挂玩法或联机组件。

[独立联机女角色](../Assets/_Project/Content/Prefabs/NetworkPlayer_StylizedFemale.prefab) 在 `Visual` 下嵌套 `CHR_StylizedFemale`，仅在这个实例上换用 `AC_Player_StylizedFemale`。控制器内嵌待机、战斗待机、走、跑四个循环片段。更新原包动作后需同步更新循环副本。

三段普攻分别引用 [StylizedFemale](../Assets/_Project/Art/Characters/Animations/StylizedFemale/) 下的 `ANIM_StylizedFemale_Attack_Light_01.fbx` 至 `_03.fbx`。第一段来自原包，后两段取自 `MapleTale_Attacks.blend` 的 `Attack02` 和 `Attack03`。重新导出时以第一段的骨架、单位和轴向为准，保持 Generic 和 Preserve Hierarchy，使用 30 fps、第 0–38 帧，关闭循环。替换方法见[玩家动画状态](10-art-audio.md#玩家动画状态)。

`ANIM_StylizedFemale_Jump`、`Fall`、`Land`、`Downed` 四个 FBX 来自 `MapleTale_Movement_v2.blend` 的同名独立动作，按 60 fps 导出，只有 `Fall` 循环。导出沿用原包骨架、单位和轴向，以及 Generic 和 Preserve Hierarchy 设置。空中高度由角色移动逻辑驱动，`Preview_Movement` 和 `Preview_Knockdown` 留在 Blender 中作预览。

`ANIM_StylizedFemale_Dodge.fbx` 来自 `MapleTale_Dodge_v1.blend` 的 `Dodge` 动作，按 60 fps 导出第 0–20 帧，关闭循环。前冲位移由闪避移动逻辑驱动，`Preview_Dodge` 中的演示位移留在 Blender 中。

`ANIM_StylizedFemale_E_CircularSlash`、`Q_LeapSlam`、`Q_AirSlam` 三个 FBX 来自 `MapleTale_Skills_v1.blend`，按 60 fps 导出，关闭循环。空中砸地从施放时刻起算，跃出和下坠由移动系统驱动。[环斩特效和砸地冲击波](../Assets/_Project/Content/Prefabs/VFX/Skills/) 各自使用独立的预制体、动画和材质。女角色预制体各预建一个特效实例。在命中 tick，环斩从第 5 帧播放，冲击波从第 1 帧播放，以对齐 Blender 的命中画面。更换特效时对齐命中画面和持续时间。

| 目录 | 来源 | 完整外观 |
|---|---|---|
| [Player](../Assets/_Project/Content/Prefabs/Characters/Player/) | RetroStyleGames · Stylized Female Character Free | `CHR_StylizedFemale`，Generic 骨骼，待机、战斗待机、走、跑、轻击共 5 个动作 |
| [Bosses](../Assets/_Project/Content/Prefabs/Characters/Bosses/) | Blink · FREE Stylized Bear | `CHR_Bear`，18 个动作 |
| [Enemies/TinyBird](../Assets/_Project/Content/Prefabs/Characters/Enemies/TinyBird/) | Tiny Bird Duo PBR Polyart | C01–C04 为 PBR，C05–C08 为 Polyart。另有 28 个嵌套部件在 `Parts` |
| [Enemies/MonsterDuo](../Assets/_Project/Content/Prefabs/Characters/Enemies/MonsterDuo/) | RPG Monster Duo PBR Polyart | 史莱姆、龟壳怪，各 2 版 |
| [Enemies/MonsterBuddies](../Assets/_Project/Content/Prefabs/Characters/Enemies/MonsterBuddies/) | RPG Monster Buddy PBR Polyart | 仙人掌、愤怒蘑菇、笑脸蘑菇，各 2 版 |
| [Enemies/MonsterPartners](../Assets/_Project/Content/Prefabs/Characters/Enemies/MonsterPartners/) | RPG Monster Partners PBR Polyart | 眼魔、宝箱怪，各 2 版 |

模型、材质、贴图和动画分别在 `Characters` 下的 `Models`、`Materials`、`Textures` 和 `Animations`，按来源分目录。控制器放在各自动画目录的 `Controllers`。女角色使用 [RSG_Lit](../Assets/_Project/Art/Shaders/Characters/RSG_Lit.shadergraph)，保留[原包说明](../Assets/_Project/Art/Characters/Documentation/Stylized_Female_Character_Free.md)。小鸟保留原 URP 材质，其余三组怪物和熊的 7 个 Standard 材质已转为 URP Lit。

迁移保留资源 GUID。更新前用独立工程对比原包，避免覆盖项目材质和导入设置。示例脚本、演示场景、舞台和其他渲染管线安装包不参与项目。需要接入战斗或网络时，在 `Content/Prefabs` 的玩法对象下引用角色外观。

### 环境美术资源

可复用美术预制体放在 [Content/Prefabs/Environments/Shared](../Assets/_Project/Content/Prefabs/Environments/Shared/)，按物件用途分类。地形数据放在 `World/<区域>/`，区域专属组合放在 `Content/Prefabs/Environments/<区域>/`。接入玩法、UI 或联机逻辑的预制体放在 `Content/Prefabs/`。

| 想找的素材 | 目录和示例 |
|---|---|
| 完整房屋、教堂、水井 | [Buildings](../Assets/_Project/Content/Prefabs/Environments/Shared/Buildings/) 下的 `Houses`、`Landmarks` |
| 集市、路灯、室内、容器、营地 | [Props](../Assets/_Project/Content/Prefabs/Environments/Shared/Props/) 下的 `Market`、`Street`、`Interiors`、`Containers`、`Camps` |
| 树、林下植物、草花、山石、水面 | [Nature](../Assets/_Project/Content/Prefabs/Environments/Shared/Nature/) 下的 `Trees`、`Understory`、`Bushes`、`Grass`、`Flowers`、`Mountains`、`Rocks`、`Water` |
| 桥梁、围栏、楼梯、码头 | [Structures](../Assets/_Project/Content/Prefabs/Environments/Shared/Structures/) 下的 `Bridges`、`Fences`、`Stairs`、`Waterfront` |
| 地表图层 | [主城铺砖](../Assets/_Project/World/Hub/TerrainLayers/) 和 [共用草地、泥土](../Assets/_Project/World/Shared/TerrainLayers/) |

2026-12-12 已将三包精选的 186 个预制体完全解包为独立 Prefab，保留项目预制体的 GUID。11 个地表图层仍在 World 下。所需的 839 个依赖随原 GUID 迁入项目，模型、材质、贴图、着色器等可被多个物件共用。原包目录已经移除。

| 依赖 | 目录 |
|---|---|
| 336 个 FBX 和 64 个合并网格 | [Environment/Models](../Assets/_Project/Art/Environment/Models/) |
| 126 个材质、298 张贴图 | [Environment/Materials](../Assets/_Project/Art/Environment/Materials/)、[Environment/Textures](../Assets/_Project/Art/Environment/Textures/) |
| 8 个 Shader、3 个 Shader Graph、2 个子图 | [Shaders/Environment](../Assets/_Project/Art/Shaders/Environment/) |
| 篝火灯光动画及控制器 | [Environment/Animations](../Assets/_Project/Art/Environment/Animations/) |

各目录用 PT、SLP、ST 标识[来源](10-art-audio.md#6-命名前缀)。PT 模型已切换到 Unity 6 支持的 InPrefab 材质导入位置，保留材质映射。部分 .meta 的 AssetOrigin 仍记录商店原路径，供追溯来源。更新时先在独立工程对比原包，避免直接重导造成 GUID 冲突。更改共用材质前先确认影响范围，单个物件需要独立外观时可另存材质。

`ENV_ST_House_*_Static` 取自 Suntail 合并版房屋，已移除演示交互、音源、刚体与动画控制器，关闭附带灯光。门保持静态。房屋 2、3、7 的奶酪近景复用同物件已有网格，房屋 2、5 和独立置物架的碰撞体采用置物架自身网格。摆放时检查通行空间和碰撞。火堆等自带特效的物件要另查光源开销。

### 自制 Blender 道具

本机默认把 Blender 制作文件和缓存放在 `D:\Unity\ArtCache\MapleTale\Blender\<物件名>\`，如 `ForestPost`。源文件和生成脚本需要保留。预览图、备份、压缩包和中间导出文件也放在对应物件目录。Unity 项目只引用项目内的资源，不依赖此本机路径。

通用道具的 FBX、贴图和材质分别放在 `Art/Environment` 下的 `Models/Original`、`Textures/Original` 和 `Materials/Original`。Prefab 按用途归类。更新时保留原有 `.meta` 和网格名，复核材质映射、轴向和碰撞体。

[林间邮筒](../Assets/_Project/Content/Prefabs/Environments/Shared/Props/Street/PROP_ForestPost.prefab)是静态街道道具。根节点原点位于柱底，正面朝本地 +Z，子节点 `Visual` 负责轴向转换。两个 BoxCollider 分别覆盖立柱和箱体，旗帜不参与碰撞。

#### 灯藤古树

[ENV_LanternOak](../Assets/_Project/Content/Prefabs/Environments/Shared/Nature/Trees/ENV_LanternOak.prefab) 是森林地标候选。使用预制体试摆，根节点放在地面，缩放保持 1。树冠离地约 110 米，板根向下埋约 6.8 米。两层甲板分别位于本地 Y=40、57 米。静态网格碰撞体分别覆盖主干与板根、甲板与屋身。没有可进入的室内、上树路线或桥面碰撞。

美术源文件位于本机 Blender 缓存的 `NorthForestLanternOak_V2` 目录。高模 `LanternOak_Master.blend` 包含林雾、藤桥和远树预览。游戏版 `LanternOak_Game.blend` 分为四档和碰撞代理。Sculta 生成带通孔的铜灯帽，Blender 生成其余几何和贴图。制作脚本、来源记录及检查说明保留在同一目录。

更新 [FBX](../Assets/_Project/Art/Environment/Models/Original/ENV_LanternOak.fbx) 时保留 `Trunk`、`Canopy`、`Lianas`、`Homes` 的 `_L0` 至 `_L3` 后缀以及 `Collision_Bole`、`Collision_Decks`。树皮贴图重复采样，法线按 Normal Map 导入，枝叶双面裁剪阈值 0.38 并保持 Mip 覆盖率。色板使用点采样、关闭 Mipmap，窗灯通过自发光显示。复核四组 LOD、两处甲板高度和材质引用。

#### 灯藤古树

[ENV_LanternOak](../Assets/_Project/Content/Prefabs/Environments/Shared/Nature/Trees/ENV_LanternOak.prefab) 是森林地标候选。使用预制体试摆，根节点放在地面，缩放保持 1。树冠离地约 110 米，板根向下埋约 6.8 米。两层甲板分别位于本地 Y=40、57 米。静态网格碰撞体分别覆盖主干与板根、甲板与屋身。没有可进入的室内、上树路线或桥面碰撞。

美术源文件位于本机 Blender 缓存的 `NorthForestLanternOak_V2` 目录。高模 `LanternOak_Master.blend` 包含林雾、藤桥和远树预览。游戏版 `LanternOak_Game.blend` 分为四档和碰撞代理。Sculta 生成带通孔的铜灯帽，Blender 生成其余几何和贴图。制作脚本、来源记录及检查说明保留在同一目录。

更新 [FBX](../Assets/_Project/Art/Environment/Models/Original/ENV_LanternOak.fbx) 时保留 `Trunk`、`Canopy`、`Lianas`、`Homes` 的 `_L0` 至 `_L3` 后缀以及 `Collision_Bole`、`Collision_Decks`。树皮贴图重复采样，法线按 Normal Map 导入，枝叶双面裁剪阈值 0.38 并保持 Mip 覆盖率。色板使用点采样、关闭 Mipmap，窗灯通过自发光显示。复核四组 LOD、两处甲板高度和材质引用。

### HUD 快捷图标

2026-12-16 · UI_Bundle 和 UI_Witch 为项目 AI 辅助原创图标，取自用户选定的双图稿。源稿留在本机 Codex 生成目录 `01a27876-dc16-7943-b42c-8cbfdb84f485/exec-f7ae42e6-65e2-46e7-9c66-63bee7ff047c.png`。按白色覆盖率导出透明通道，居中等比缩放至 256 × 256。两张独立 Sprite 使用 Bilinear、Clamp、无 Mipmap、无压缩，合计约 512 KiB 像素数据。由 BootstrapEntry 的 HUD Shortcuts 序列化引用，更新保留 GUID。

已在本地播放模式模拟入房、指针操作和退房，检查两处命中、切换与鼠标普攻过滤。未做独立构建性能对比、全分辨率和多人画面验收，保留样件状态。

### 运行时与提交

- 不跨场景直接引用 Prefab 实例。
- 正式动态内容按 Addressables 管理。当前三格原型由 Bootstrap 的 `SessionLauncher` 直接引用玩家、门、靶标和跨格状态四个网络预制体，生成权在主机。三格场景均使用 Addressables。
- 频繁生成物必须走对象池。
- Prefab 上不允许 Missing Script。
- 提交前运行资源校验。

## 4. 版本控制与提交

- `.gitignore` 排除 `Library/`、`Temp/`、`Obj/`、`Build/`、`Logs/`、`UserSettings/`、`.vs/`。
- 二进制资源走 Git LFS：`*.fbx`、`*.png`、`*.psd`、`*.tga`、`*.wav`、`*.mp3`、`*.exr`、`*.hdr`。Unity 的 `.asset`/`.unity`/`.prefab` 默认是文本 YAML，不要放 LFS；TerrainData 等大二进制资产单独评估。
- 场景文件冲突是常态：**一个 Cell 同时只允许一个人编辑**。
- 大改前先拉取，提交前跑一次完整加载。

## 5. 资源校验

在非运行状态使用 `Tools/Project/Validate Assets`。检查器读取已保存的 Bootstrap，在预览场景中核对引用，完成后关闭预览。问题逐项写入 Console，工具不会自动保存或改动资源。

| 当前检查 | 排查入口 |
|---|---|
| 启动顺序、常驻对象、菜单和会话引用、旧移动原型是否误启用 | Build Profiles 的场景列表和 Bootstrap |
| 三格路径、房间和接缝参数、落脚检测参数、重复进入场景列表、分组、标签和随包构建 | 菜单实际引用的路线资产与 Addressables Groups |
| 四个网络生成引用、玩家重复移动、输入表和八个动作 | SessionLauncher、NetworkPlayer、PlayerInputReader |
| 丢失脚本、空材质、无效 Shader | `Assets/_Project/Content/Prefabs` 及其子目录 |

实现见 [ProjectAssetValidator](../Assets/_Project/Scripts/Editor/Checks/ProjectAssetValidator.cs)。命名、纹理尺寸与压缩、碰撞体、LOD 仍需人工检查。跨格地面和碰撞要在运行时验证。

## 6. 本地化

- MVP 至少支持简体中文 + 英文。
- 文本不硬编码，走 ID + 本地化表。
- UI 预留文本长度，避免英文/中文切换溢出。
- TMP 配置 Fallback 字体，覆盖常用符号。

## 相关文档

- [02-tech-stack.md](02-tech-stack.md)：Addressables 与包
- [03-architecture.md](03-architecture.md)：`Assets/_Project` 目录
- [10-art-audio.md](10-art-audio.md)：资产命名前缀
- [12-performance.md](12-performance.md)：Draw Call 与内存预算

背包变体注册在 Default Local Group，地址 UI/BackpackWindow，不加 GameConfig 标签。按需 InstantiateAsync，退房释放实例。

Character、Skill、Enemy 三张表使用 GameConfig 标签，结构版本 3。详见 GameConfig/README.md。UI/CharacterWindow 是 CommonWindow 变体，按需加载，退房时释放。

配置版本 9 新增 GameConfig/Datas/Combat/Drop.xlsx。EnemyId、ItemId 引用怪物和物品，Chance 是万分比，MinCount 到 MaxCount 含两端，Lifetime 单位秒。各行独立判定。每只怪物的各行保留秒数除以重生秒数向上取整后求和不得超过 24，不重生时每行按 1 个槽计算。

版本 10 新增 Datas/Combat/Buff.xlsx。SkillId 关联技能，Active、Slam 起手给自身施加 AttackUp 或 Regen，Enemy 成功造成非致死直接伤害后给玩家施加 Slow 或 Poison。同一技能同一类型只能有一条。DurationTicks 是持续 tick 数，IntervalTicks 对周期效果为正数，其他填写 0。Amount 对攻击和减速为万分比，对回血和中毒为每次固定生命值。

配置版本 11 新增 Datas/Combat/SkillLevel.xlsx。SkillId 关联 Skill.xlsx 的 Active 或 Slam。Rank 从 1 连续递增，RequiredLevel 从 1 严格递增。ManaCost 是实际耗蓝，BonusPercent 是相对基础倍率增加的百分点，ReductionTicks 是相对基础冷却减少的 tick。一级增量均为 0。技能效果仍通过 Buff.xlsx 的 SkillId 关联。普攻、闪避和敌方技能保持基础配置。

版本 12 增加 Datas/Combat/Spawn.xlsx。Id 为行主键，ZoneId 匹配场景中 MonsterSpawnZone 的编号，Name 为区域说明，EnemyId 关联 Enemy.xlsx，Count 为目标数量，Spacing 为最小出生点间距，SafeRadius 为玩家避让距离，单位米。每个区域实例最多 32 只。重生时间沿用 Enemy.xlsx 的 RespawnSeconds。

## 主城 NPC 模块化角色

来源为用户从 Unity Asset Store 导入的 [LOWPOLY - Universal Character (Modular)](https://assetstore.unity.com/packages/slug/199781)，Codewart Game Assets，2.0，产品 ID 199781。原始来源记录见各资源 .meta 的 AssetOrigin。使用范围及署名要求以购买账号对应许可为准。原包说明和 Modules Shaker 指南放在 Art/Characters/Documentation，说明中提及的展厅、演示和非 URP 安装包未保留。
模型、材质、贴图分别位于 Art/Characters 下对应分类的 UniversalCharacter 目录。Content/Prefabs/Characters/NPC 保留六个预设、模块化模板、全模块展示预制体和 Props 装备。ThirdParty/Codewart 保存原工具脚本。两张贴图均为 1024×1024。使用 UniversalCharacter 制作职业变体时先核对启用部件、骨架和渲染批次，勿把全模块展示预制体批量放入主城。现有 NPC_Cube 在正式模型确认后按点位替换。

## 运行时导航的碰撞网格

灯藤古树 `ENV_LanternOak.fbx` 的树干 `Collision_Bole` 和平台 `Collision_Decks` 由同一 Prefab 的两个 MeshCollider 引用。分区加载后运行时导航需要读取这两份网格。重新导入时保留该 FBX 的 Read/Write Enabled 和原 GUID。此选项对整个模型生效。

主城 Stone_1、Stone_2、Stone_3 的 MeshCollider 参与运行时 NavMesh 构建。重新导入这三个 FBX 时保留 Read/Write Enabled 和原 GUID。主城森林巡逻员 1008 使用 hub.patrol，巡防卫兵 1010 使用 hub.patrol_guard。

### 成就配置（结构版本 20）

[Achievement.xlsx](../GameConfig/Datas/Character/Achievement.xlsx) 对应 `TbAchievement`。导出后将 `Config/achievementconfig_tbachievement.bytes` 和其他配置一起按 `GameConfig` 标签打包。每项成就的 Id 在 1 至 30 之间，关联已解锁与已领取记录，上线后保留编号，调整顺序改 Sort。首批 12 条分战斗、冒险、成长和交易四类。Icon 留空时使用现有奖杯，奖励图片取道具表。PreviousId 填 0，Hidden 填 false。

| StatType | TargetId | ConditionType |
|---|---|---|
| Level、Equip | 0 | Max，分别记录最高角色等级和同时穿戴装备的最高件数 |
| Kill、Talk、Quest | 0 表示全部，也可指定非训练怪物、NPC 或任务编号 | Count 累计次数，Flag 首次达成，Distinct 对不同目标去重 |
| Collect | 0 表示全部，也可指定道具编号 | 按成功拾取的非金币道具数量累计，支持 Count、Flag、Distinct |
| Buy、Sell | 0 表示全部，也可指定道具编号 | 同上，Count 按成功交易次数计算 |

Required 为正整数。Flag 要求 Required 为 1，Distinct 要求 TargetId 为 0。GoldReward 为非负整数。纯金币奖励要求金币大于 0，RewardItemId、RewardCount 均填 0。道具奖励引用可堆叠道具，数量为 1 到该道具的 MaxStack，可附带金币。加载配置时校验条件、编号和奖励。

## 区域天空盒

来源为 Free Game 3D Assets，[CC0 1.0 许可](https://3d.freegameui.net/license)。允许修改、商用和随游戏分发，无署名要求。仅引入 PNG，未导入第三方脚本。以下原图保存在 Assets/_Project/Art/Environment/Textures/FreeGameUI，下载版本以 SHA-256 标识。

| 全景 | 文件 | SHA-256 |
|---|---|---|
| [动漫白天积云](https://3d.freegameui.net/skyboxes/anime-day-cumulus) | T_DayCumulus.png | 7B99ECEC35F987F08F65033D07259F0EB736A5D1656CA9895EF70C75857E2C9F |
| [动漫夜间青绿浓雾](https://3d.freegameui.net/skyboxes/anime-night-fog) | T_NightFog.png | 020B7979E649AE676FEA9167D5957DB185DE199C7DC110FAA35C5F6D88A65129 |
| [动漫夜间雨云](https://3d.freegameui.net/skyboxes/anime-night-rain) | T_NightRain.png | FB739CCAD926BD39E1D23A4FF4C25AB96E115B18B10E89AF9CBA3FDE412E1062 |

原图 4096 × 2048，Unity 最大边 2048，sRGB、Mipmaps，横向 Repeat，纵向 Clamp，禁用 CPU 读取。MAT_RegionalSky 通过启动场景引用，运行时使用材质实例。MAT_ForestRain 使用 URP 内置无光照透明粒子着色器。

夜间补充同一来源的 [动漫无月星空](https://3d.freegameui.net/skyboxes/anime-night-starry-moonless)，CC0 1.0。文件 T_NightStars.png，SHA-256 为 EA5BA6785902C9C12492006443325927D8029CBF90D84119130A118E1B6FEA90。沿用 2048 导入设置，绑定 MAT_RegionalSky 的 Stars 贴图。日月由着色器根据主光轨迹绘制。


### 吊桥古龙

用户提供的源 FBX 和四张原图由 model_fbx/dragon-head 移至 Tools/DragonHead。导出脚本见 Tools/DragonHead/Export.py。Unity 用 Assets/_Project/Art/Characters 下的演出网格、三张贴图和材质，场景序列化引用，无运行时文件读取。来源未附许可，公开分发前须补齐凭证。见[记录](art/bridge-dragon.md)。


吊桥第五阶段从 3D Valley 免费库取得四段 CC0 音效，原件位于 Tools/Audio/BridgeSources，使用 Tools/Audio/BridgeThreatAudio.py 离线混合。三段 WAV 由 BootstrapEntry 直接引用。原始链接、授权及重制方式见[音效记录](art/bridge-audio.md)。


BootstrapEntry 的 SessionMenu 直接引用 MAT_ForestWard 和三段 WAV。Tools/Audio/BridgeTreeAudio.py 使用 3D Valley 获取的 Wyzowl CC0 录音制作神光、冲击波。Tools/Audio/BridgeForestKing.py 处理独立合成的中文干声。母版均留在 Tools/Audio/BridgeSources，见[制作记录](art/bridge-audio.md)。


第七阶段新增三个预载 WAV，由 BootstrapEntry 的 SessionMenu 引用。Tools/Audio/BridgeRetreatAudio.py 加工两份 3D Valley CC0 原声，Tools/Audio/BridgeDragonWhisper.py 处理中文合成干声。来源见[退场音效](art/bridge-audio.md)与[古龙低语](art/bridge-dragon-whisper.md)。


界面短音效由 Tools/Audio/UiAudio.py 从 Tools/Audio/UiSources 中的七份 3D Valley CC0 母版加工，路径 Assets/_Project/Audio/SFX/SFX_UI*.wav。保留 .meta 和枚举顺序。每次新增类型需同步两个入口 GameBootstrap 的 _uiSounds 引用，详见[制作单](art/ui-audio.md)。


玩家动作 WAV 位于 Assets/_Project/Audio/SFX，使用 Tools/Audio/PlayerAudio.py 离线重制。两套启动场景的 GameBootstrap._playerSounds 按 StepGrass、StepDirt、StepStone、StepWood、Jump、LandLight、LandHeavy、Dodge、Gear 顺序引用，每组 01–04。保留同名 GUID，见[母版和许可](art/player-audio.md)。


### 战斗音效接入

BootstrapEntry 和 Bootstrap 场景的 GameBootstrap._combatSounds 按 CombatAudio.Cue 顺序直接引用 SFX_Combat 各类 01–03。保留已有 meta，离线制作见 [CombatAudio.py](../Tools/Audio/CombatAudio.py) 与[音源记录](art/combat-audio.md)。


### 环境音效

BootstrapEntry 的 SessionWeather._ambienceClips 按 Birds、Leaves、Stream、Waterfall、Night、Creak01–03 顺序引用 SFX_Ambience 系列，前五项循环，后三项单次播放。见[制作脚本](../Tools/Audio/AmbienceAudio.py)和[来源记录](art/ambience-audio.md)。


### 天气音效

BootstrapEntry 的 SessionWeather._weatherClips 按 LightRain、HeavyRain、Grass、Dirt、Stone、Wood、Thunder01–03、Gust01–02 引用 SFX_Weather 系列。前六条循环，后五条单次播放。材质顺序与 PlayerActionBank.GroundMaterial 保持一致。见[制作脚本](../Tools/Audio/WeatherAudio.py)及[来源记录](art/weather-audio.md)。


### 背景音乐切换

BootstrapEntry 的 SessionWeather._musicClips 按 Hub、Forest、Combat、Boss、Story 引用 Audio/Music 下的 MUS_ 曲目。前四首循环，剧情曲覆盖 40 秒演出。替换时保留 GUID 和数组顺序。来源及许可见[音乐素材记录](art/music.md)。


### 地面掉落图标

地面道具从 TbItem.Icon 取 Addressables Sprite 地址，与背包共用。金币和背包余额通过 DropRules.GoldIcon 共用默认本地组的 UI_MapleCoin.png。掉落物加载期间或缺图时回退到预制体引用的 UI_Bundle 钱袋。

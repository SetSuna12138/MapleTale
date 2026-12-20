# 卡通渲染与美术音频规范

> 美术方向与玩法参考《塞尔达传说 旷野之息》和《塞尔达传说 王国之泪》，见 [ADR-014](04-adr.md#adr-014四人合作探索与美术方向)。做 Shader、资产、特效、UI、音频前先读本文。

## 1. 渲染目标

- URP Forward+。
- SRP Batcher 开启。
- GPU Instancing 用于植被/重复物件。
- 60 FPS @ 1080p（中端 PC），高端可 1440p。

## 2. 美术方向与探索视野

玩家在第三人称镜头里要能看清脚下的路、附近的同伴和远处值得去的地方。角色、建筑、道具、图案和界面采用原创设计。以下做法先在 M2 森林样段试验，再确定具体比例、色板和材质参数。

- **构图**：近处用草木和岩石框住视野，中景留出可通行的地形和队友轮廓，远处用独特的天际线或建筑剪影标出方向。路口要看得出不同路线通往哪里。
- **色彩和光照**：森林先试向阳的黄绿、背阴的蓝绿和低对比度远景。用少量暖色强调地标。走进阴影后，队友和预警圈仍要清楚。
- **角色**：优先试自然、灵活的风格化比例。用轮廓、服装色块和随身物件区分同伴。按实际镜头距离检查跑跳、闪避和倒地动作。
- **材质**：角色试用简洁的分阶明暗和克制的高光。环境用大色块、柔和的光影变化与空气透视表现纵深。描边和边缘光按辨识需要选用。
- **特效和界面**：保留清楚的交互、受击、救援和危险提示。控制特效覆盖范围和 HUD 面积，让玩家在移动时能持续看见地形与地标。

第三人称构图在玩家预制体的 `LocalCamera` 上调整。`Cinemachine Orbital Follow` 的 `Radius` 为 1，`Radial Axis` 的 `Value` 和 `Center` 以米设置默认距离，`Range` 的 X 和 Y 分别是最小、最大距离。滚轮绑定在 `Cinemachine Input Axis Controller` 的 `Orbit Scale` 行。

### 角色美术与玩家外观

独立联机女角色沿用 1.8 米高的玩家碰撞体。外观节点的旋转中心在离地 0.9 米处，模型脚底对齐碰撞体底部。调整身高时检查鞋底、倒地姿态和镜头构图。动作由[玩家表现逻辑](06-gameplay.md#3-player)控制。

在 [Content/Prefabs/Characters](../Assets/_Project/Content/Prefabs/Characters/) 选择角色。对比怪物外观时，`PBR` 和 `Polyart` 是同一套角色的两种材质与模型风格。小鸟还需按装扮选用。目录与动作说明见[角色美术资源](11-content-pipeline.md#角色美术资源)。

角色贴图保留源图，导入上限为主角 2048、敌人和 Boss 1024。女角色全套 45,031 三角面、7 个材质，超出下方预算。正式接入前按实际装扮核算可见网格和材质数，复核四人同屏开销。熊为 11,614 三角面、1 个材质。

### 玩家动画状态

[AC_Player_StylizedFemale](../Assets/_Project/Art/Characters/Animations/StylizedFemale/Controllers/AC_Player_StylizedFemale.controller) 由 `PlayerAnimation` 直接切换 Base Layer 状态。Animator 窗口里只有默认入口连线，状态切换由代码驱动。更换 Blender 导出的 Generic 骨骼动画时，保持骨骼层级和节点名一致，替换状态的 `Motion`，保留状态名、`ActionTime` 绑定和关闭 Root Motion 的设置。

| 状态 | 当前片段与用途 |
|---|---|
| `Idle`、`Walk`、`Run`、`CombatIdle` | 各自使用循环片段 |
| `Jump`、`Fall`、`Land` | 各自引用独立 FBX。起跳和落地播放一次，下落循环。落地片段加速配合约 0.1 秒的既有表现窗口 |
| `Attack01`、`Attack02`、`Attack03` | 依次播放原版右手上挑、左手上挑、双手下劈。各自引用独立的非循环 FBX，轮换规则见[战斗规范](07-combat.md#1-combat-模块) |
| `Skill01`、`Skill02`、`Skill02Air` | 分别播放 E 双刀环斩、Q 地面短跃砸地和 Q 空中下砸。Q 的动画砸地帧对齐实际触地 tick |
| `Dodge` | 播放女角色的冲刺前滚 V1，通过 `ActionTime` 对齐现有闪避窗口 |
| `Downed` | 播放 V2 受击倒地片段一次并保持末帧，直到被救起或回合重试 |

三段普攻、技能和闪避的 `Motion Time` 使用浮点参数 `ActionTime`。脚本根据 Fusion 渲染进度把动作映射到 0 至 1。制作片段时让接触帧对齐游戏命中窗口。保持游戏判定独立于动画事件。

### 主城街区

[主城第一版](08-world.md#主城第一版) 用 15 栋 Suntail 静态房屋围合广场。红枫和地面罗盘标出集合点，三色摊棚标出集市，北门、风车和码头分别引导出城、登高和下湖。房屋实例中关闭室内陈设与室内粒子，保留外墙与炊烟。主城自制网格和材质分别在 [Models/Hub](../Assets/_Project/Art/Environment/Models/Hub/) 与 [Materials/Hub](../Assets/_Project/Art/Environment/Materials/Hub/)，可独立调整。

### 启动界面

[入口素材](../Assets/_Project/Art/UI/) 随 BootstrapEntry 序列化引用。背景左侧保留低对比度的冷色区域供标题和菜单使用，右侧用湖畔主城与红枫作为视觉重点。金色枫叶用于开始按钮。开房、加入、加入码、返回和退房图标各自保持不同轮廓。图标源图在 Unity 中限制为 256 像素，背景保持原始分辨率级别。入口中文使用 Noto Sans SC，授权文件与字体同目录。

### 游戏内快捷按钮

入房后在 Session Panel 右上角显示[布包](../Assets/_Project/Art/UI/UI_Bundle.png)和[女巫](../Assets/_Project/Art/UI/UI_Witch.png)。白色剪影配深色底，帽檐前高后低。以 1920 × 1080 为基准，点击区 64 × 64，图标框 56 × 56，间距 16。悬停提亮并放大至 108%，按下缩至 90%，选中用金色和底部短线标记。

### 森林样段复核

建议在入口、岔路、回望会合点三处各选一个固定机位，便于调整前后对比。先看两名试玩者能否仅凭景物指认同一个地标，再结合正常 HUD 检查队友、敌人预警和脚下落点。对照[性能预算](12-performance.md)复测同一路线。

## 3. 光照

- 主方向光 + 烘焙间接光。
- 阴影风格化，允许硬边。
- 不用重型实时 GI。
- 反射探针按区域放置。
- 固定时间-of-day（MVP）。

## 4. 后处理

- Bloom（克制）。
- Color Grading。
- Vignette。
- 可选：描边后处理、景深（过场）。

## 5. 美术预算

以下为通用目标，低于目标区间无需补面或放大纹理。新制与导入须执行[美术总纲](art/00-art-bible.md)和[分级预算与 LOD](art/14-performance.md)。下文个案记录不构成通用豁免。

| 类型 | 预算 |
|---|---|
| 角色 | 10k–30k 三角面 |
| 环境资产 | 500–5k 三角面 |
| 纹理 | 512–1024（主角可 2048） |
| 材质 | 每个资产 1–2 个 |
| 同屏 draw call | 1500–3000 |
| 同屏角色 | 4 玩家 + 20 敌人 |

## 6. 命名前缀

| 前缀 | 类型 |
|---|---|
| `CHR_` | 角色 |
| `ENV_` | 环境 |
| `PROP_` | 道具 |
| `VFX_` | 特效 |
| `UI_` | 界面 |
| `SFX_` | 音效 |
| `MUS_` | 音乐 |
| `MAT_` | 材质 |
| `ANIM_` | 动画 |

在 [环境预制体目录](../Assets/_Project/Content/Prefabs/Environments/Shared/) 按用途找模型。独立预制体和依赖目录保留来源缩写，`PT`、`SLP`、`ST` 分别对应 Polytope Studio、StylizedLowPolyVillageNature 和 Suntail Village。地表图层以 `TL_` 开头。选用和维护方法见[资源管线](11-content-pipeline.md#环境美术资源)。

自制通用道具沿用 `PROP_` 前缀。例如[林间邮筒](../Assets/_Project/Content/Prefabs/Environments/Shared/Props/Street/PROP_ForestPost.prefab)以青绿色拱顶、红旗和封蜡信封标识用途。模型高 1.94 米，4,248 个三角面，使用一个 URP Lit 材质和一张 512 × 512 色板贴图。

[灯藤古树](11-content-pipeline.md#灯藤古树)是 M2 大型地标样件。树干、枝冠、藤蔓、树屋独立选择 LOD。四组同档时从近到远分别为 101,652、42,520、11,960、1,556 个可见三角面，另有 1,412 个碰撞三角面。共用四个 URP Lit 材质，无实时灯。高模的多树夜景仅供构图参考。样件超出普通环境资产预算，尚需在森林样段实测，未修改通用预算。

[灯藤古树](11-content-pipeline.md#灯藤古树)是 M2 大型地标样件。树干、枝冠、藤蔓、树屋独立选择 LOD。四组同档时从近到远分别为 101,652、42,520、11,960、1,556 个可见三角面，另有 1,412 个碰撞三角面。共用四个 URP Lit 材质，无实时灯。高模的多树夜景仅供构图参考。样件超出普通环境资产预算，尚需在森林样段实测，未修改通用预算。

## 7. 音频

- AudioMixer 分组：Master / Music / SFX / UI / Voice。
- 3D 音效开启 Spatial Blend，设置衰减距离。
- SFX 走对象池，避免频繁创建 AudioSource。
- 音乐用分层/交叉淡入，不做硬切。
- 联机音效由客户端本地播放，不通过网络同步音频。
- 重要事件（Boss 阶段、任务完成）由主机事件触发。

## 相关文档

- [01-product.md](01-product.md)：世界观与主题
- [08-world.md](08-world.md)：Cell 光照与烘焙
- [11-content-pipeline.md](11-content-pipeline.md)：资源命名与导入
- [12-performance.md](12-performance.md)：渲染与内存预算
- [会话 HUD 素材与验收记录](art/12-ui.md)：角色状态、顶部菜单、任务追踪、小地图、聊天、九格快捷栏、可拉伸经验条和战斗按钮。
- [背包窗口](art/12-ui.md#背包窗口) 复用 HUD 的棕底金边和分类高亮，保留道具文字显示。

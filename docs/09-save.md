# 存档

> 主机保存世界与角色进度。客户端可保存设置和本地玩家标识。改动存档格式必须带版本迁移与测试。

## 实现入口

在 Game.Gameplay 内，Accounts 负责本地账号、选角和偏好。Persistence 中的 PlayerData 与 IPlayerSaveStore 定义快照和读写契约，PlayerSaveStore 保留旧 JSON 的导入与恢复能力。Persistence/SQLite 下的 SaveDatabase 统一定位数据库、打开连接并按版本执行 v1 至 v5 迁移，SqlitePlayerSaveStore 处理角色读写。现有命名空间 Game.Gameplay.Inventory 和 SqlitePlayerSaveStore.DatabasePath 入口保留，文件位置和表结构不变。

## 1. 规则

- 已接入角色磁盘存档。世界物件和场景状态暂不落盘。
- 单人模式复用同一套代码。
- 只存差异，不存静态世界。
- SQLite user_version 管理结构版本，单事务保存整份角色。
- SQLite 使用事务，JSON 导出使用临时文件和原子替换。
- 存档 DTO 与 Unity 对象分离，不直接序列化 MonoBehaviour。
- 版本迁移必须写单元测试。
- 存档损坏时回退备份，不直接崩溃。

### 客人离队、再加入与奖励

- 主机按 `worldId` 和稳定的 `playerId` 查找角色。Demo 可在本地玩家配置首次创建时生成并保存 `playerId`，昵称和每次连接分配的 `PlayerRef` 不作为存档键。
- 主机确认拾取时，把物品记入领取者背包并标记本次掉落已领取。客人在 Results 前离队仍保留已领取物品。通关奖励在主机判胜时发给在场玩家，重复请求或再次打开结果页只显示既有结果。
- 重进时从最近一次有效角色档恢复。状态变更时采集快照，同帧合并写入，暂停、离队与退出时补写。
- 在另一主机的世界使用那个世界已有的角色记录，首次进入从初始角色开始。世界进度和个人背包一起归属该世界。

## 2. 格式

- Windows x64 主机使用 SQLite，按角色首次进入时从旧 JSON 迁移。旧 JSON 保留用于导入导出。
- 编辑器与项目目录下的构建使用 LocalData/world_01.sqlite3。外部发行版使用 Application.persistentDataPath/Saves/world_01.sqlite3。
- Player、PlayerCurrency、PlayerInventory、PlayerEquipment、PlayerQuest、PlayerAchievement 在同一事务更新。Recovery 存储上次提交前的角色快照，仅用于单个角色校验失败时恢复，不能用于修复整库损坏。
- 旧 JSON 顶层为 version、timestamp、worldId、data。仅数据库里无此角色时读取旧记录。成功写入数据库后保留原文件。
- 编辑器菜单 Tools → Project → Player Database 可查看数据、改金币、导入导出同角色 JSON。操作前关闭使用同一库的其他进程。

## 3. 角色档 v1

主机默认世界为 world_01，旧 JSON 目录为 Saves/world_01/。房主使用 host.json，访客使用其本机首次生成的 GUID 作为文件名。访客通过 Fusion ConnectionToken 提交标识，仅用于可信好友联机，不提供账号认证。房间码改变不影响存档。

PlayerData 保存玩家键、金币、背包格、装备槽、等级、经验、任务阶段位和 32 个目标计数。格子沿用 ItemStack.Pack。读档时重算装备属性，满血满蓝从出生点开始。图鉴独立于 PlayerData，客户端选项按设备保存。

迁移时旧 JSON 不可用则读取 .bak。两份均不可用或遇到更高版本时保留文件并记录错误，该角色本次以临时数据游玩，禁止写回。不要同时用两个进程在同一存档目录开主机。

## 相关文档

- [05-network.md](05-network.md)：主机权威
- [08-world.md](08-world.md)：需要持久化的世界状态
- [11-content-pipeline.md](11-content-pipeline.md)：配置表 ID 与版本
- [14-testing-build.md](14-testing-build.md)：迁移测试

客户端设备选项使用 PlayerPrefs 的 MapleTale.Settings. 前缀独立保存。启动时只恢复显示器支持的分辨率。房间码不写入存档。

## 钱包

新角色获得 300 金币和配置表中的初始物品。已有角色按档案余额恢复，包括零余额。

## 本地账号与角色（SQLite v2）

首次打开 v1 库时，事务新增 Account 和 Character。用户名去除首尾空格并忽略大小写。每个账号可创建多个角色，角色名在该账号内唯一。密码使用 PBKDF2-HMAC-SHA256、独立 16 字节随机盐和 600000 次迭代，记住账号只保存用户名。

所有新建角色均使用独立 GUID，本机存档键使用 local_ 加角色 GUID，访客使用角色 GUID。既有角色保留原绑定。未绑定的旧 host 档和设备访客标识保留，不自动分配给首个新角色。房主只读取本机世界内的数据。角色选择页等级来自本机主场，访客去另一台房主的世界时使用该世界的记录。图鉴、快捷栏和手动任务追踪跟随本机角色。音量、画面和记住的登录名按设备保存。

## 本机角色偏好（SQLite v5）

升级时新增 CharacterPreferences，以角色 GUID 为主键。选角载入，退出登录时清空缓存。九格快捷栏只保存物品编号，未设置使用默认值，主动清空后保留空栏。手动追踪仅保存任务编号，实际进度和领取状态仍按当前房主的角色档判断。每次更改只写对应偏好，不随房主回档。临时导航、聊天、战斗状态和房间演出触发记录不带入其他房间。旧程序无法打开 v5 库，回退时应使用升级前备份。

## 角色图鉴（SQLite v4）

CharacterBestiary 以本机 Character.id 和怪物编号为联合主键，独立记录发现阶段与已读阶段。选角时载入，退出登录时清空缓存，重新计算红点。访客仍在自己本机保存图鉴，击杀由房主确认。图鉴独立写入，不随房主角色快照回滚。

首次从 v3 升级时，仅从可关联本机角色的成就统计导入明确的单怪击杀，默认未读。旧设备 PlayerPrefs 记录保留但不读取，无法追溯的遇见和已读状态从零开始。旧版程序不支持 v4 数据库，回退前须使用升级前备份。

这是本机档案选择功能，不能验证远程账号所有权。只用于可信好友房间。登录密码、哈希和盐均不通过 Fusion 发送。

## 成就与行为统计（SQLite v3、JSON v2）

首次打开 v2 库时，主机在事务中创建 PlayerAchievement，为旧角色补空统计和两个零掩码，并给 Recovery 增加快照版本。更早的数据库依次升级。旧 JSON 和旧 Recovery 快照读取时补齐同样的字段，原有等级、任务、物品和金币保留。旧档无法追溯的累计行为从升级后开始记录。

- 每个角色独立保存 AchievementStats，按统计代码、目标 ID、数值三个非负整数连续排列。目标 0 表示汇总值，同一统计代码和目标只能出现一次。统计代码固定，禁止重新编号。
- AchievementUnlocked 和 AchievementClaimed 分别保存已解锁与已领取状态。成就 ID 为 1 至 30，使用第 ID − 1 位。已领取必须是已解锁的子集，删除成就后也不得复用 ID。
- 领取结果与金币、背包整笔提交，写入失败整笔回滚。恢复上个快照时同样一起恢复，避免奖励与已领记录错位。

EditMode 的 AchievementSaveTests 覆盖旧 JSON 导入、SQLite v2 升级、旧备份恢复、新格式读写、异常回滚和非法进度拒绝。


### 编辑器游戏测试面板

游戏测试面板首次执行角色操作前先尝试写完原有待存进度。失败则取消操作。进入临时模式后只暂停当前主机角色的角色存档写入，关闭面板不会解除，重新进房重新加载。其他玩家、独立设置和房间状态不在此保护范围内。未变更存档格式。

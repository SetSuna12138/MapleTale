# 存档

> 主机保存世界与角色进度。客户端可保存设置和本地玩家标识。改动存档格式必须带版本迁移与测试。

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
- Player、PlayerCurrency、PlayerInventory、PlayerEquipment、PlayerQuest 在同一事务更新。Recovery 存储上次提交前的角色快照，仅用于单个角色校验失败时恢复，不能用于修复整库损坏。
- 旧 JSON 顶层为 version、timestamp、worldId、data。仅数据库里无此角色时读取旧记录。成功写入数据库后保留原文件。
- 编辑器菜单 Tools → Project → Player Database 可查看数据、改金币、导入导出同角色 JSON。操作前关闭使用同一库的其他进程。

## 3. 角色档 v1

主机默认世界为 world_01，旧 JSON 目录为 Saves/world_01/。房主使用 host.json，访客使用其本机首次生成的 GUID 作为文件名。访客通过 Fusion ConnectionToken 提交标识，仅用于可信好友联机，不提供账号认证。房间码改变不影响存档。

PlayerData 保存玩家键、金币、背包格、装备槽、等级、经验、任务阶段位和 32 个目标计数。格子沿用 ItemStack.Pack。读档时重算装备属性，满血满蓝从出生点开始。图鉴和客户端选项仍按设备保存。首次版本无旧角色文件需要迁移。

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

首个创建的角色接管旧 host 存档，同时沿用已有访客 GUID。后续本机角色使用 local_ 加角色 GUID，访客使用角色 GUID，房主只读取本机世界内的数据。角色选择页等级来自本机主场。访客回到另一台房主的世界时使用该世界的记录。图鉴和设置仍按设备共享。

这是本机档案选择功能，不能验证远程账号所有权。只用于可信好友房间。登录密码、哈希和盐均不通过 Fusion 发送。

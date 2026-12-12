# 存档

> 主机保存世界与角色进度。客户端可保存设置和本地玩家标识。改动存档格式必须带版本迁移与测试。

## 1. 规则

- M5 接入磁盘存档。在此之前，主机仅维护当前会话的玩法状态。
- 单人模式复用同一套代码。
- 只存差异，不存静态世界。
- JSON + 版本号 + 迁移。
- 原子写入：先写临时文件，再替换。
- 存档 DTO 与 Unity 对象分离，不直接序列化 MonoBehaviour。
- 版本迁移必须写单元测试。
- 存档损坏时回退备份，不直接崩溃。

### 客人离队、再加入与奖励

- 主机按 `worldId` 和稳定的 `playerId` 查找角色。Demo 可在本地玩家配置首次创建时生成并保存 `playerId`，昵称和每次连接分配的 `PlayerRef` 不作为存档键。
- 主机确认拾取时，把物品记入领取者背包并标记本次掉落已领取。客人在 Results 前离队仍保留已领取物品。通关奖励在主机判胜时发给在场玩家，重复请求或再次打开结果页只显示既有结果。
- 重新加入仍在运行的同一世界时恢复主机内存中的角色记录。M5 起，客人离队、完成结算或主机正常结束会话时保存世界和角色。主机异常退出后从最近一次成功写入的存档恢复。
- 在另一主机的世界使用那个世界已有的角色记录，首次进入从初始角色开始。世界进度和个人背包一起归属该世界。

## 2. 格式

- JSON（Newtonsoft.Json）。
- 顶层包含 `version`、`timestamp`、`worldId`、`data`。
- 先写完并关闭临时文件，再原子替换正式档，同时保留上一份有效存档作备份。
- 存档目录：`Application.persistentDataPath/Saves/`。

## 3. 内容

```json
{
  "version": 1,
  "timestamp": 0,
  "worldId": "world_01",
  "data": {
    "players": [
      { "playerId": "player_01", "inventory": [] }
    ],
    "worldFlags": {},
    "containers": [],
    "quests": [],
    "timeOfDay": 12.0
  }
}
```

## 相关文档

- [05-network.md](05-network.md)：主机权威
- [08-world.md](08-world.md)：需要持久化的世界状态
- [11-content-pipeline.md](11-content-pipeline.md)：配置表 ID 与版本
- [14-testing-build.md](14-testing-build.md)：迁移测试

# 测试与构建

> 提测、出包、接 CI 与 Steam 前读本文。网络测试清单见 [05-network.md](05-network.md) 第 7 节。

## 1. 测试

- **EditMode**：伤害公式、近战命中窗口的首末 tick、单次挥击去重、背包、存档迁移、配置解析。
- **PlayMode**：Bootstrap 启动、场景加载、对象池。
- **网络**：手动清单（见 [05-network.md](05-network.md) 第 7 节），暂不追求自动化。
- 每个 Bug 修复尽量补一个测试。
- `Assets/_Project/Tests/EditMode` 使用已有 Unity Test Framework，在 Test Runner 中运行 `Game.Tests.EditMode`。覆盖规则边界和实际配置引用。跨进程同步、场景切换和弱网仍按网络清单另测。

| 阶段 | 代表性验收 |
|---|---|
| M0 | 双机按码入房，客户端在弱网下跑跳、撞墙、停步。由客户端请求开门，主机确认后让另一客户端加入，检查门的外观和碰撞。人数和弱网参数见 [网络测试清单](05-network.md)。 |
| M1 | 双人灰盒遭遇分别走通救援后获胜、全队倒地后重试。核对两端结果，改变动画播放速度或触发本地命中停顿后，主机命中窗口和伤害次数保持一致。 |
| M2 | 记录连续 3 个 Cell 切换的最慢整帧和加载主线程耗时，方法见 [性能预算](12-performance.md)。 |
| M5 | 客人拾取后在结算前离队，主机重开同一世界后客人仍能取回物品。重复领取只入账一次，换世界读取各自的背包。另测存档损坏后回退备份。 |

## 2. 构建

- 开发包：Development Build + Deep Profiling（按需）。
- 发布包：IL2CPP + LTO，关闭日志。
- 每次里程碑打 Tag。
- 构建脚本放 `Tools/Build`。
- 构建前必须通过资源校验。

## 3. CI（可选）

- GitHub Actions + GameCI。
- 至少做：编译 + EditMode 测试。
- 不做每日完整打包，节省时间。

## 4. Steam 接入（M6）

- Steamworks.NET 初始化，App ID 区分开发/正式。
- 好友邀请 / Steam Overlay 加入。
- 成就、Rich Presence。
- Steam Cloud 存档（可选，注意与本地存档冲突）。
- 发布前走 Steam depot 上传流程。

## 相关文档

- [02-tech-stack.md](02-tech-stack.md)：测试与 CI 工具
- [05-network.md](05-network.md)：网络测试要求
- [09-save.md](09-save.md)：存档迁移测试
- [../plan/roadmap.md](../plan/roadmap.md)：里程碑验收

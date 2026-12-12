# 测试与构建

> 提测、出包、接 CI 与 Steam 前读本文。网络测试清单见 [05-network.md](05-network.md) 第 7 节。

## 1. 测试

### 当前可执行的检查

1. 在编辑器中运行 [Tools/Project/Validate Assets](11-content-pipeline.md#5-资源校验)，核对已保存的启动与资源配置。
2. 在 Test Runner 的 EditMode 运行 [Game.Tests.EditMode](../Assets/_Project/Tests/EditMode/)。`ProjectSetupTests` 检查运行时依赖方向、业务脚本归属、Fusion 代码生成名单和资源校验时的场景隔离。`ForestRouteTests` 覆盖路线与就绪确认。`CombatRulesTests` 覆盖战斗、救援、胜负和预制体引用。
3. 手动从 Bootstrap 进入 Play Mode，发布加入码时应仅有 Bootstrap 和 A，靠近两条接缝依次加载 B、C，全队退回出生点后先卸载 C 再卸载 B，退出时应清回 Bootstrap。使用独立 Player 复测跨进程和弱网，见[网络清单](05-network.md#7-网络测试要求)。上轮故障注入脚本仅用于临时验证包，当前项目没有常驻的多端自动化驱动。

新增功能和修复缺陷时补充回归用例。对象池、背包、存档迁移与自动 PlayMode 测试随对应功能接入。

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
- 当前通过 Build Profiles 或 Unity CLI 构建，后续自定义构建脚本放 `Tools/Build`。
- 构建前必须通过资源校验。菜单和 EditMode 都能触发校验，目前没有自动拦截构建的钩子。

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

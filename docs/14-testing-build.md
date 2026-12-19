# 测试与构建

女角色技能检查通过预制体的 `_profileId` 读取二进制表，使用 `ConfigServiceChecks.CheckFemaleSkills` 比较环斩和砸地的倍率与半径。特效引用仍从预制体检查。

> 提测、出包、接 CI 与 Steam 前读本文。网络测试清单见 [05-network.md](05-network.md) 第 7 节。

## 1. 测试

### 当前可执行的检查

1. 在编辑器中运行 [Tools/Project/Validate Assets](11-content-pipeline.md#5-资源校验)，核对已保存的启动与资源配置。
2. 在 Test Runner 的 EditMode 运行 [Game.Tests.EditMode](../Assets/_Project/Tests/EditMode/)。`ProjectSetupTests` 检查运行时依赖方向、业务脚本归属、Fusion 代码生成名单和资源校验时的场景隔离。`ForestRouteTests` 覆盖路线与就绪确认。`CombatRulesTests` 覆盖战斗、救援、胜负和预制体引用。[PlayerStateMachineTests](../Assets/_Project/Tests/EditMode/PlayerStateMachineTests.cs) 覆盖普攻和闪避接管位移、落地、跳跃条件、倒地与回合限制、动作优先级与互斥、连续普攻和缓冲过期。
3. 从 BootstrapEntry 进入 Play Mode，检查首屏只显示标题和「开始游戏」。点开后检查创建、加入、空码提示和返回。发布加入码时应仅有 BootstrapEntry 和 A，画面右上角显示会话状态和离开按钮。靠近两条接缝依次加载 B、C，全队退回出生点后先卸载 C 再卸载 B。离开房间时应清回 BootstrapEntry 的房间选择。使用独立 Player 复测跨进程和弱网，见[网络清单](05-network.md#7-网络测试要求)。上轮故障注入脚本仅用于临时验证包，当前项目没有常驻的多端自动化驱动。

4. 女角色技能联调时，把多个靶标放在角色前后及两个技能半径之间。确认 E 和 Q 在各自命中时刻对范围内目标只扣一次血，范围外目标无伤害。覆盖地面有输入和无输入、向下台阶、空中下砸、冷却互不阻塞，以及 F 救援。用主机加两个远端客户端复核命中与落点，覆盖 100 / 200 ms RTT 和 2% 丢包。
5. 普攻联调覆盖按住侧移或后退起手、贴墙起手和连续三段攻击。两端应看到起手按角色面向短推，位移受碰撞截短，攻击结束后恢复方向输入。使用同一组弱网参数复核预测纠正和一次命中。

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

### UI 与输入栈回归

1. 运行 Tools/Project/Validate UI and Input Stacks。覆盖跨层排序、指定关闭、遮挡还原、独立权限、商店上打开背包和取消消费。
2. 从 BootstrapEntry 进入房间页，编辑加入码时首次 Esc 结束编辑，再按一次返回标题。进房后检查移动、镜头和 HUD 点击，点击按钮不能触发攻击。
3. 用两个 UIPanel 分别设 Modal 和 Inventory，单独打开背包应可移动，叠在模态窗口上应禁止移动。仅改变显示层级应保持原输入权限。移除中间窗口后检查移动恢复，关窗帧不补发攻击或滚轮。
4. 结算时确认角色输入被阻止、离开按钮可用，失败时主机可重试。退房重进后检查无残留上下文。记录 Unity Profiler 分配和多人弱网实测结果。

### 配置服务

运行 Tools/Project/Validate Config Tables，检查标签、地址、表解码、重复初始化、缺表和损坏后重试。Play Mode 从 BootstrapEntry 进入，确认配置成功日志，立即点开房间也要等待配置就绪。用新构建的 Addressables 内容在独立 Player 验证首启、失败重试和句柄释放。

### 背包验证

Tools/Project/Validate Inventory 使用真实导表数据验证容量与增删整理，样例依赖 10001 药水和 20001 木剑。Play Mode 进房后在空背包运行 Tools/Project/Fill Empty Test Backpack。检查跨页、过滤后选择映射、详情、两次确认丢弃、整理、关闭后重开、移动和攻击过滤。退房重进应为空。用 Addressables Profiler 确认退房释放窗口。

### 角色页回归

从 BootstrapEntry 进房，点击角色，检查角色名、等级、生命、魔力、技能和移动数值。验证受击、倒地、救援和重试时 HUD 与角色栏同步。分别在主机和客机确认只反映本地角色状态，观察角色栏打开时移动、攻击、ESC 和背包重叠行为。重新进房后检查数据与窗口生命周期。

## 联机战斗回归

在同版本主机和两名客户端上分别测试两种角色。检查背包使用、换装和倒地拒绝操作。两人同 tick 击杀同一怪物时，仅最后一击获得一次 ExpReward。重生后再击杀应再次结算。玩家倒地和救援不发经验。分别在 100、200 ms RTT 与 2% 丢包下复测。

## 掉落回归

执行 Tools/Project/Validate Inventory。双端击杀 1001，核对双方看到相同的枫木数量。让满包玩家先按 F，另一人应仍能拾取。再次击杀并同时拾取同一物品，两人背包总数只增加一份。检查倒地、超距、60 秒过期、怪物重生、迟加入、退出重入和附近开门。

## 装备与快捷栏回归

运行 Tools/Project/Validate Inventory。对比木剑和枫纹长剑，检查换回木剑时减少的力量、百分比和暴击率。验证详情返回、满包卸下、药水绑定与取消、排序后使用、耗尽补货、模态窗口拦截、点击快捷格不触发普攻和重新进房后的默认绑定。

状态效果回归可用 Tools/Project/Validate Config Tables。联机检查回旋斩、下砸、史莱姆命中、蘑菇精毒伤、闪避免疫直接命中、毒伤倒地、救援、重试和重连。确认两端血量与移动速度一致且倒计时只出现在本地角色 HUD。

技能回归使用 Tools/Project/Validate Config Tables。重点验证 4→5 和 9→10 级、单技能角色、刚好够蓝、缺蓝时普攻、连续按键、缓冲过期、药水补蓝及施法期间换装。双端对照冷却、角色栏倍率和主机扣蓝次数。

刷怪验证使用 Tools/Project/Validate Monster AI。Scene 选中三个 Monster Spawn Zone 核对地表点。双端沿 101→201→301 往返，确认每区目标数为 3、4、3，分区回收后不残留掉落。验证多人同时范围攻击、单次经验奖励、占位延迟重生、团灭仅有一个重试面板、训练模式仍可获胜。

怪物血条回归需检查野外怪物和训练靶。两端从相反方向观察，确认名字正向、血量比例一致、死亡隐藏、重生恢复且不遮挡点击。

## 任务导航验收

Tools/Project/Validate Navigation 检查网格、分区和调度规则。进入房间、构建完成后运行 Tools/Project/Check Loaded Quest Paths，主城检查杂货商和桥头，加载 Forest_01 后再检查跨桥往返。双端测手动打断、切换目标、交互距离、重进房间和怪物绕墙回巢。

## 地图点选

分别在枫木村与巨树森林检查缩放、拖动松手不会发起导航、定位玩家、点击换目标和取消。点击道路应正常抵达，点击隔断地形时检查是否停在当前连通面末端，确认不会穿越悬崖或触发交互。测试跨区后橙色终点标记和任务追踪选择。

路线显示检查：在小地图跟随角色绕墙，展开大地图平移和缩放，确认路线在地图边界正确截断。切换目的地、取消、抵达、跨区重建时检查旧路线消失，断路时检查线段停在可达终点。

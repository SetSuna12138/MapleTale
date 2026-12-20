# MapleTale

MapleTale 是一款 2–4 人合作探索的第三人称 PvE 动作冒险游戏。当前是可开发试玩的 [M2 原型](plan/M2/M2.md)，使用 Photon Fusion Host 模式，测试房间最多支持 1 名主机和 3 名客户端。M0、M1 的验收记录保留在 [归档](plan/archive/README.md)。

制作场景先看[森林三格的范围、落脚点与试玩入口](docs/08-world.md#森林场景制作)。开发前可以查阅[工程依赖与环境准备](docs/02-tech-stack.md)、[代码入口](docs/03-architecture.md#51-当前三格灰盒的代码入口)和[当前技术任务](plan/README.md)。

## 当前功能

- **合作玩法**：主机负责角色与战斗状态；包含怪物战斗、掉落拾取、背包、装备和金币。
- **场景与导航**：主城、山谷、桥梁和森林按分区加载。可从地图点选或任务详情发起寻路；无法到达目标时停在可达终点，WASD 可打断导航。
- **NPC 与任务**：配置驱动的分支对话、任务详情与进度追踪，联动 NPC 头顶标记和小地图。Unity 内提供对话节点编辑工具。
- **组队界面**：队友面板显示 HP、MP 和倒地状态。聊天支持「全部 / 组队 / 系统」，系统频道展示个人击杀和升级播报。
- **本机存档**：在进房前选择本地账号和角色。Windows x64 主机使用 SQLite 保存金币、背包、装备与任务进度。账号和档案仅限本机，不提供在线认证或跨设备云存档。详见[存档说明](docs/09-save.md)。

## 启动与入房

1. 首次检出在仓库根目录执行 `git lfs install` 和 `git lfs pull`，再用 Unity `6000.6.7f1` 打开项目。进入 Play Mode 前打开 `Assets/_Project/Scenes/BootstrapEntry.unity`。
2. 在本机的 Fusion PhotonAppSettings 中填写自己的 AppId。该配置不随仓库分发。联机各端使用相同的 AppId、Region 和同版构建，避免旧包混用。
3. 点击开始游戏，注册或登录本地账号并选择角色。房主点击 **Host**，客户端输入房间码并点击 **Join**。同一房间不需要各端使用同一个本地账号。
4. 用 **WASD** 移动，鼠标转动视角，**左 Shift** 跑步，**空格** 跳跃，**Q** 使用技能，**左 Alt** 闪避。靠近隧道门按 **E** 开门。在倒地队友 2 米内按住 **E** 两秒救援。
5. 沿 +Z 走过隧道进入 B，穿过拱门继续向北。到 C 的双石柱门前按 **E** 开门。全队退回 A 后再去 C，可确认门仍开启。等待其他端加载时可以掉头。默认击败 A 的靶标后全队仍可探索。全队倒地后主机点击 **Retry**。主机用 `-m1-arena` 启动时可复测旧的全队胜利流程。

## 构建与自动化测试

- 先运行 `Tools/Project/Validate Assets`，从 Console 查看启动场景、输入、预制体和分区配置的检查结果。[检查范围](docs/11-content-pipeline.md#5-资源校验)
- 在 Build Profiles 的 Scene List 中只启用 `BootstrapEntry`。A、B、C 由 Addressables 随 Player Build 构建，保留 `Region_Forest` 组、完整场景路径和 `FusionScenes` 标签。
- 选中 `Assets/_Project/Content/Config/ForestRoute.asset` 配置场景、出生点、接缝和落脚检测。在 Inspector 下方核对房间容量与预取、等待、卸载的 Z 坐标。出生点数量决定房间容量。
- 在 Unity Test Runner 的 EditMode 中运行 `Game.Tests.EditMode`。联机回归另外用独立进程。给一端加 `-cell-ready-delay 18` 可模拟两条接缝的迟到确认。

## 联机复测

以下为复测步骤，不代表当前提交已完成 Unity 实机或多人验收。建议先验证角色选择、入房、互发组队消息、队友状态刷新，以及退出重进后的角色存档恢复。

1. 双机测试至少一端使用独立 Build。客户端先输入错码并确认看到失败提示，再用同一客户端输入正确码加入。
2. 三端测试用 1 个 Host + 2 个远端客户端。A 先加入，在约 100 ms、200 ms RTT 两档下各测转向停步、短按跳跃、撞墙停步，每档设置 2% 模拟丢包。对照主机和观察端的停步落点。
3. 每档从一间新房开始。A 先确认关门时角色被挡住，靠近后按 **E**，确认主机和 A 都能通行。重复按 **E** 后门保持打开。B 再加入并走过已开的门。
4. 保持 Host 开着，关闭 A，确认 Host 和 B 能继续游戏。重新启动 A，用原加入码入房，检查门仍可通行。最后保持两个客户端开着并关闭 Host，记录两端结束会话后的界面和 Join 按钮状态。
5. 记录构建版本、各端运行方式、实测 RTT、丢包设置和结果。已有结果见 [M0 归档](plan/archive/M0.md)，完整要求见 [网络测试清单](docs/05-network.md#7-网络测试要求)。

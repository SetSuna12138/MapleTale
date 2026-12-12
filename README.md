# MapleTale

MapleTale 是一款 2–4 人合作探索的第三人称 PvE 动作冒险游戏。当前为 [M2 三格灰盒](plan/M2/M2.md)，测试房间可容纳 1 名主机和 3 名客户端。M0、M1 的验收记录保留在 [归档](plan/archive/README.md)。

制作场景先看[森林三格的范围、落脚点与试玩入口](docs/08-world.md#森林场景制作)。开发前可以查阅[工程依赖与环境准备](docs/02-tech-stack.md)、[代码入口](docs/03-architecture.md#51-当前三格灰盒的代码入口)和[当前技术任务](plan/README.md)。

## 启动与入房

1. 使用 Unity `6000.6.7f1` 打开项目。在编辑器测试时，只打开 `Assets/_Project/Scenes/Bootstrap.unity` 后进入 Play Mode。
2. 首次检出先拉取 Git LFS 资源，在 Fusion 的 PhotonAppSettings 中填入本地 AppId。该资产及其 meta 已排除出 Git。所有端使用相同的 AppId、测试 Region `ussc` 和同版构建。三格版调整了接缝状态与石门同步字段，旧包不可混用。
3. 主机点击 **Host**，等游戏显示 8 位加入码。客户端输入该码并点击 **Join**，成功时显示 `Joined.`。Fusion 会让客户端跟随主机加载灰盒。
4. 用 **WASD** 移动，鼠标转动视角，**左 Shift** 跑步，**空格** 跳跃，**Q** 使用技能，**左 Alt** 闪避。靠近隧道门按 **E** 开门。在倒地队友 2 米内按住 **E** 两秒救援。
5. 沿 +Z 走过隧道进入 B，穿过拱门继续向北。到 C 的双石柱门前按 **E** 开门。全队退回 A 后再去 C，可确认门仍开启。等待其他端加载时可以掉头。默认击败 A 的靶标后全队仍可探索。全队倒地后主机点击 **Retry**。主机用 `-m1-arena` 启动时可复测旧的全队胜利流程。

## 构建与自动化测试

- 先运行 `Tools/Project/Validate Assets`，从 Console 查看启动场景、输入、预制体和分区配置的检查结果。[检查范围](docs/11-content-pipeline.md#5-资源校验)
- 在 Build Profiles 的 Scene List 中只启用 `Bootstrap`。A、B、C 由 Addressables 随 Player Build 构建，保留 `Region_Forest` 组、完整场景路径和 `FusionScenes` 标签。
- 选中 `Assets/_Project/Content/Config/ForestRoute.asset` 配置场景、出生点、接缝和落脚检测。在 Inspector 下方核对房间容量与预取、等待、卸载的 Z 坐标。出生点数量决定房间容量。
- 在 Unity Test Runner 的 EditMode 中运行 `Game.Tests.EditMode`。联机回归另外用独立进程。给一端加 `-cell-ready-delay 18` 可模拟两条接缝的迟到确认。

## 联机复测

1. 双机测试至少一端使用独立 Build。客户端先输入错码并确认看到失败提示，再用同一客户端输入正确码加入。
2. 三端测试用 1 个 Host + 2 个远端客户端。A 先加入，在约 100 ms、200 ms RTT 两档下各测转向停步、短按跳跃、撞墙停步，每档设置 2% 模拟丢包。对照主机和观察端的停步落点。
3. 每档从一间新房开始。A 先确认关门时角色被挡住，靠近后按 **E**，确认主机和 A 都能通行。重复按 **E** 后门保持打开。B 再加入并走过已开的门。
4. 保持 Host 开着，关闭 A，确认 Host 和 B 能继续游戏。重新启动 A，用原加入码入房，检查门仍可通行。最后保持两个客户端开着并关闭 Host，记录两端结束会话后的界面和 Join 按钮状态。
5. 记录构建版本、各端运行方式、实测 RTT、丢包设置和结果。已有结果见 [M0 归档](plan/archive/M0.md)，完整要求见 [网络测试清单](docs/05-network.md#7-网络测试要求)。

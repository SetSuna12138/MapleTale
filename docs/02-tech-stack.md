# 技术栈

### Photon 本地源码调整（2026-12-21）

在项目固定的 Unity 6000.6.7f1 下，FusionBehaviourStatisticsPage 和 NetworkProjectConfigImporterEditor 使用 CurrentAssemblies.GetLoadedAssemblies() 枚举已加载程序集。版本面板与 FusionPluginProjectSettings 的增量导出通过 GetLoadedAssemblyPath() 读取路径。没有可读文件时，面板回退到程序集版本，增量导出仍按编译输出的绝对路径匹配。升级 SDK 后复查 UAC0005、UAC0007，核对统计类型、版本显示及编译路径。此调整不改动网络协议、同步字段或会话配置。

为让 Unity 按文件名识别辅助类，将 Fusion.Unity.Editor.cs 中的 FusionUnitySurrogateBaseWrapper 和 RegionHandler.cs 中的 MonoBehaviourEmpty 各自移至同目录同名文件。保留原程序集、命名空间、编译条件和类体。更新 SDK 时先检查厂商是否已拆分，避免合并文件和独立文件重复定义。升级后复测编辑器代理创建和区域回调。

> 引擎、包与工具的选型依据。新增包、升级引擎或更换关键技术前必须读本文并更新。

## 1. 当前工程

先看 [Unity 版本](../ProjectSettings/ProjectVersion.txt)、[直接依赖](../Packages/manifest.json)和[锁定依赖](../Packages/packages-lock.json)。这里记录 M2 三格灰盒实际使用的技术。功能入口见[运行时模块](03-architecture.md#51-当前三格灰盒的代码入口)。

| 用途 | 工程版本或配置 | 当前用法 |
|---|---|---|
| 开发和出包 | Unity 6000.6.7f1 | Windows x64 开发包。维持当前引擎版本 |
| 渲染 | URP 17.6.0 | PC 使用 [Forward+](../Assets/_Project/Settings/URP/PC_Renderer.asset)，Shader Graph 随 URP 解析 |
| 输入 | Input System 1.20.1 | [GameControls](../Assets/_Project/Settings/Input/GameControls.inputactions) 的 Player 动作表。已验证键鼠，手柄全流程待验 |
| 相机 | Cinemachine 6.6.0 | 网络玩家预制体上的第三人称相机只对本地输入权威启用 |
| 联机 | Photon Fusion 2.1.4.2500 | Host Mode。SDK 在 `Assets/Photon/Fusion/`，程序集配置见 [NetworkProjectConfig](../Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion) |
| 资源 | Addressables 2.11.2 | 构建场景列表只保留 Bootstrap，A、B、C 共用本地 `Region_Forest` 组。两者的装配方式见[内容管线](11-content-pipeline.md) |
| 界面 | UGUI 2.6.0 和 TextMeshPro | 入房菜单和灰盒结算。救援进度由角色表现组件更新 |
| 异步 | C# Task、Unity 协程 | 会话创建和目录解析使用 Task，场景就绪与退房清理由协程推进 |
| 测试 | Unity Test Framework 1.8.0 | EditMode 回归。联机用独立 Player 进程或多台机器 |
| 编辑器自动化 | Unity Pipeline 1.0.1 | 可通过本机 Unity CLI 调用。常规操作也可在编辑器里完成 |
| 版本管理 | Git 和 Git LFS | 文本资产保留 YAML，大型二进制资源按 [.gitattributes](../.gitattributes) 管理 |

## 2. 为什么选 Fusion 2

- 动作游戏对**客户端预测、状态纠正、延迟补偿**要求高，NGO 需要自己写大量网络代码。
- Fusion 2 的 Host Mode 适合 2–4 人 PvE：主机即服务器，省服务器成本。
- 1–3 人团队没有时间自研预测系统，Fusion 能省下数月。
- Photon 按 CCU 和云流量计量。M1 的朋友内测使用免费档，授权预算为 US$0。

M1 冻结 M0 已验证的 Fusion 2 Host Mode，沿用 SDK `2.1.4.2500`。公开测试或商用发布前复核档位，见 [ADR-002](04-adr.md#adr-002m1-网络层)。

## 3. 依赖边界

- **直接依赖**以 `manifest.json` 为准。修改包时一并核对锁文件。Fusion 等随仓库导入的 SDK 单独跟踪版本。
- **间接依赖**包括 Shader Graph 17.6.0、Newtonsoft.Json 3.2.2 和 Test Framework 1.8.0。测试框架已有实际用途。JSON 包的存在不代表磁盘存档已实现。
- **后续候选**包括 Terrain Tools、ProBuilder、Timeline、VFX Graph、DOTween、ParrelSync、Odin Inspector、Steamworks.NET 和 GameCI。当前搭环境、开发或联机均无需先安装这些工具。基础地形模块与 Terrain Tools 是两个不同的依赖。
- **后续功能**包括角色 Animator 与动画接入、音频混音、补间、存档序列化和 Steam 联机邀请。结合对应阶段评估，优先复用现有能力。
- 引入新包或升级引擎前按项目规则说明收益，更新本页与[变更记录](CHANGELOG.md)。关键方案写入 [ADR](04-adr.md)。预览包须记录采用理由。

## 4. 新检出工程的验证顺序

1. 安装对应版本的 Unity 和 Git LFS。在仓库根目录执行 `git lfs install`、`git lfs pull`。制作 Windows 包时确认本机有对应 Build Support。
2. 用 Unity Hub 打开仓库根目录。等包解析和编译完成，在本机设置 Photon AppId 和团队统一的测试 Region。保留 [Photon 本机配置排除项](../.gitignore)。
3. 运行 `Tools/Project/Validate Assets`，再从 Test Runner 的 EditMode 运行 `Game.Tests.EditMode`。检查范围见[测试说明](14-testing-build.md)。
4. 打开仓库现有的 [Bootstrap.unity](../Assets/_Project/Scenes/Bootstrap.unity)，进入 Play Mode。开房、加入、联机回归和出包步骤见 [README](../README.md)。

## 相关文档

- [03-architecture.md](03-architecture.md)：程序集与目录
- [05-network.md](05-network.md)：Fusion 的使用方式
- [11-content-pipeline.md](11-content-pipeline.md)：Addressables 与资源规范

## Excel 配置工具

GameConfig 使用官方 Luban 5.2.0（.NET 10）离线导表。二进制所需的 C# 支持源码以独立 Luban.Runtime 程序集提供，保留 MIT 授权。无 Unity 包升级。

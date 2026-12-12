# 技术栈

> 引擎、包与工具的选型依据。新增包、升级引擎或更换关键技术前必须读本文并更新。

## 1. 核心选型

| 类别 | 选择 | 说明 |
|---|---|---|
| 引擎 | Unity 6000.6.7f1 | 与工程版本一致，不随意升级 |
| 渲染管线 | URP | Forward+，卡通风格首选 |
| 输入 | Input System | 键鼠 + 手柄 |
| 相机 | Cinemachine 6.6.0（Unity 6000.6 内置，3.x API） | 第三人称跟随、震屏、切镜 |
| 网络 | **Photon Fusion 2** | Host Mode，内置客户端预测与纠正能力 |
| 资源 | Addressables 2.11.2 | Unity 6000.6 发布版本，按区域分包 |
| 着色 | Shader Graph + 自定义 HLSL | 卡通渲染 |
| 特效 | VFX Graph | GPU 粒子 |
| 动画 | Animator + PlayableGraph | 位移由代码驱动，避免 Root Motion 与预测冲突 |
| UI | UGUI + TextMeshPro | Unity 6 已整合 |
| 音频 | Unity Audio | 音频需求复杂后再评估 FMOD |
| 序列化 | Newtonsoft.Json | 存档、配置导出 |
| 异步 | Unity Awaitable / 协程 | 不引入 UniTask，除非有明确收益 |
| 补间 | DOTween | UI / 表现层 |
| 测试 | Unity Test Framework | EditMode + PlayMode |
| 多开 | ParrelSync | 一个编辑器模拟多个客户端 |
| 版本控制 | Git + LFS | 美术资源必须 LFS |
| CI | GitHub Actions + GameCI（可选） | 至少保证本地能出包 |
| Steam | Steamworks.NET（后期） | 成就、好友、邀请 |

## 2. 为什么选 Fusion 2

- 动作游戏对**客户端预测、状态纠正、延迟补偿**要求高，NGO 需要自己写大量网络代码。
- Fusion 2 的 Host Mode 适合 2–4 人 PvE：主机即服务器，省服务器成本。
- 1–3 人团队没有时间自研预测系统，Fusion 能省下数月。
- Photon 按 CCU 和云流量计量。M1 的朋友内测使用免费档，授权预算为 US$0。

M1 冻结 M0 已验证的 Fusion 2 Host Mode，沿用 SDK `2.1.4.2500`。公开测试或商用发布前复核档位，见 [ADR-002](04-adr.md#adr-002m1-网络层)。

## 3. 包清单

| 包 | 用途 |
|---|---|
| `com.unity.render-pipelines.universal` | URP |
| `com.unity.inputsystem` | 输入 |
| `com.unity.cinemachine` | 相机 |
| `com.unity.addressables` | 资源 |
| `com.unity.nuget.newtonsoft-json` | JSON |
| `com.unity.test-framework` | 测试 |
| `com.unity.probuilder` | 灰盒 |
| `com.unity.terrain-tools` | 地形 |
| `com.unity.timeline` | 过场 |
| `com.unity.visualeffectgraph` | VFX |
| `com.unity.ugui` | UI |
| Photon Fusion 2 | 网络（Asset Store / Photon） |
| DOTween | 补间（Asset Store） |
| ParrelSync | 多开测试（Git URL） |
| Odin Inspector（可选） | 编辑器效率 |
| Steamworks.NET（后期） | Steam 接入 |

当前工程的 UPM 依赖包括 URP 17.6.0、Input System 1.20.1、Cinemachine 6.6.0、UGUI 2.6.0。Photon Fusion 2 SDK 已导入 `Assets/Photon/Fusion/`。Host/Join 与双机验收结果见 [M0 归档](../plan/archive/M0.md)。

**包管理规则**：

- UPM 直接依赖在 `Packages/manifest.json` 固定版本。像 Fusion 这样导入 `Assets/` 的 SDK，升级时在变更记录注明版本。
- 不引入 preview 包，除非在本文档记录理由。
- 新增包必须更新本文档，并在 [CHANGELOG.md](CHANGELOG.md) 记一笔。

## 4. 环境准备

1. 安装 Unity Hub + Unity 6000.6.7f1（与工程版本一致）。
2. 安装 Git + Git LFS，执行 `git lfs install`。
3. 用 Unity Hub 打开 `D:\Unity\Projects\MapleTale`。
4. 安装 ParrelSync，用于多客户端测试。
5. 首次打开后，确认 URP Asset、Input Actions 配置已生效。
6. 创建并打开 `Assets/_Project/Scenes/Bootstrap.unity` 运行。

## 相关文档

- [03-architecture.md](03-architecture.md)：程序集与目录
- [05-network.md](05-network.md)：Fusion 的使用方式
- [11-content-pipeline.md](11-content-pipeline.md)：Addressables 与资源规范

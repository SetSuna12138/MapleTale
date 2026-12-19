# AGENTS.md

> 项目入口文档。这里只放：项目速览、必须遵守的硬约束、按任务查文档的导航、提交检查。
> 规范在 `docs/`，执行计划在 `plan/`；按任务阅读，不必一次全读。
>
> - 最后更新：2026-12-15
> - 项目阶段：Pre-Production（M0、M1 已归档，M2 的 A↔B 灰盒已获用户确认，A↔B↔C 已接通，当前制作森林场景）
> - 团队规模：1–3 人
> - 本文件、`docs/` 与 `plan/` 都是活文档：决策或规范变化，必须同步更新对应文档。

---

## 1. 项目速览

| 项 | 决策 |
|---|---|
| 类型 | 2–4 人第三人称 PvE 动作冒险。长期目标是四人一起发现目标、自由选路、分头探索和会合 |
| 玩法与美术参考 | 《塞尔达传说 旷野之息》《塞尔达传说 王国之泪》。注重地标引导、空间层次与风格化自然景观，见 [ADR-014](docs/04-adr.md#adr-014四人合作探索与美术方向) |
| 平台 | PC（Steam 优先） |
| 引擎 | Unity 6000.6.7f1（不随意升级） |
| 渲染 | URP |
| 网络 | Photon Fusion 2，Host Mode |
| 世界 | 箱庭式开放世界。Demo 交付 1 个完整区域，第 2 个按 M4 产能决定。长期目标为 1 Hub + 4–6 区域，共 2–4 km² |
| 架构 | 分层 + asmdef + 模块化 |
| 帧率 | 60 FPS / 60 Tick |
| 战斗深度 | 轻量：普攻 + 技能 + 闪避，无锁定/连招/弹反/处决 |
| 团队 | 1–3 人，能买就买，能复用就复用，不造轮子 |

**明确不做**：MMO、8 人以上联机、真无缝 100 km²、DOTS/ECS 全盘化、HDRP、热更新、自研网络底层、自研引擎级渲染管线、2D 横版、深度战斗（锁定/连招/弹反/处决/架势条）。

**当前阶段**：M0、M1 已完成并归档，M2 的 A↔B 灰盒已获用户确认，A↔B↔C 已接通，当前制作森林场景。验收见 [M0 归档](plan/archive/M0.md) 和 [M1 归档](plan/archive/M1.md)，后续任务见 [当前计划](plan/README.md)。

---

## 2. 文档导航

本文件是唯一必读文档，其余按任务查表：

| 任务 | 先读 |
|---|---|
| 看当前阶段 / 本周任务 / 进度 | [当前计划](plan/README.md)、[M0 归档](plan/archive/M0.md) |
| 判断需求是否在范围内 | [01-product](docs/01-product.md)、[plan/roadmap](plan/roadmap.md)、[plan/risks](plan/risks.md) |
| 加包 / 升级引擎 / 换技术 | [02-tech-stack](docs/02-tech-stack.md)、[04-adr](docs/04-adr.md) |
| 新增代码 / 程序集 / 目录 / 场景 | [03-architecture](docs/03-architecture.md)、[13-coding-standards](docs/13-coding-standards.md) |
| 写网络功能 | [05-network](docs/05-network.md)、[06-gameplay](docs/06-gameplay.md)、[14-testing-build](docs/14-testing-build.md) |
| 写玩法 / 战斗 / 敌人 | [06-gameplay](docs/06-gameplay.md)、[07-combat](docs/07-combat.md) |
| 做场景 / 流式 / 光照 | [08-world](docs/08-world.md)、[10-art-audio](docs/10-art-audio.md) |
| 制作、生成、采购、修改、导入或重导美术资产 | [美术总纲与分工表](docs/art/00-art-bible.md)，强制执行下方第 5.1 节 |
| 做存档 / 读档 | [09-save](docs/09-save.md) |
| 接资源 / 配置表 / 本地化 | [11-content-pipeline](docs/11-content-pipeline.md) |
| 优化性能 | [12-performance](docs/12-performance.md) |
| 测试 / 出包 / Steam | [14-testing-build](docs/14-testing-build.md) |
| 改关键方案 | [04-adr](docs/04-adr.md) |
| 完整索引 / 阅读路径 | [docs/README.md](docs/README.md) |

---

## 3. 架构铁律

分层（上层依赖下层，禁止反向依赖；跨层用接口或事件）：

```
Bootstrap → UI → Gameplay → World → Network → Core → Foundation
```

- 程序集：`Game.Foundation`（无依赖）→ `Game.Core` → `Game.Network` → `Game.World` → `Game.Gameplay` → `Game.UI`；`Game.Bootstrap` 依赖全部；`Game.Editor` 仅编辑器。
- `Gameplay` **禁止**引用 `UI`。
- `World` **禁止**引用 `Gameplay` 具体类，只能通过接口/事件。
- `UI` 只能读 `Gameplay` 的只读模型，修改玩法状态必须走命令/事件。
- `Foundation` 不引用任何其他项目程序集。
- 业务代码禁止写在 `Assembly-CSharp`。
- 编辑器代码放 `Game.Editor`，或 `#if UNITY_EDITOR` 包裹。
- 新增程序集、包或架构方案前，先更新 `docs/`；关键方案还要更新 ADR。

完整 asmdef 表与目录结构见 [docs/03-architecture.md](docs/03-architecture.md)。

---

## 4. 网络铁律

- Fusion 2 **Host Mode**；主机权威，客户端只做预测与表现。
- 主机保存交互结果。会话内的当前状态用 `[Networked]` 同步，操作请求或一次性表现可用 RPC。**禁止每帧 RPC**。
- 只有主机能生成/销毁 `NetworkObject`，客户端只能请求。
- 静态场景物体不网络化，动态物体才加 `NetworkObject`。
- 本地玩家预测，远程玩家插值（缓冲 2 tick）。
- 2–4 人全量同步，不做 AOI/兴趣管理。
- M1 网络层已冻结为 Fusion 2 Host Mode。朋友内测使用免费档，授权预算为 US$0。扩大到公开测试或商用发布前复核档位，见 [ADR-002](docs/04-adr.md#adr-002m1-网络层)。
- M0 双机基本流程用 1 台主机 + 1 个远端客户端。每项网络改动另须用 1 台主机 + 2 个远端客户端验证，覆盖 100/200 ms RTT 与 2% 丢包，见 [网络测试清单](docs/05-network.md)。

---

## 5. 性能与资源铁律

- 目标 60 FPS；战斗中 GC Alloc 0 B/帧；Draw Call 1500–3000。
- 热路径禁止 LINQ、字符串拼接、装箱、每帧 `new`、每帧 `GetComponent`。
- 特效、子弹、掉落物、UI Item 必须池化。
- 运行时资源只用 Addressables，**禁止 `Resources.Load`**；句柄必须释放。
- 新增内容必须对比性能基线，退化不得超过 10%。

完整预算见 [docs/12-performance.md](docs/12-performance.md)。

### 5.1 美术资产强制规范

所有新制和变更的美术资产都必须遵守 [docs/art/](docs/art/00-art-bible.md)，包括 AI 生成、外购、免费包、批量处理、脚本生成和既有资产重导。占位件必须标明用途和替换条件。

1. 动手前读总纲、[风格](docs/art/01-style.md)、[预算](docs/art/14-performance.md)、[制作导入](docs/art/15-production.md)、[验收](docs/art/16-validation.md)，按总纲补读全部相关专项。先明确用途、玩家视距、同屏数量、来源权限和预算档位。
2. 按项目目录和命名交付，保留源文件、授权依据、原有 GUID 与引用。批量制作或导入前先验证代表样件。来源或使用权限不清的资源不得入库。
3. 按验收单记录结果、证据和未验证项。超预算必须优化或登记单项例外并完成复测，禁止用样件放宽通用标准。未验证不得标为正式通过。

---

## 6. 代码铁律

- 命名：类型/方法 PascalCase，私有字段 `_camelCase`，接口 `I` 前缀，事件 `On` + 过去式。
- 一个文件一个主类，文件名与类名一致；单文件不超过 500 行。
- 禁止：`FindObjectOfType`、`SendMessage`、全局单例、`DontDestroyOnLoad`（Bootstrap 除外）、直接修改其他模块内部状态、在 `Update` 里做全量 AI/寻路。
- 服务通过 Bootstrap 注册，业务代码用 `Services.Get<T>()`，不要自己 `new` 全局服务。
- 事件必须强类型；订阅必须在 `OnDisable`/`OnDestroy` 取消。
- 日志统一走 `Log.*`，不直接 `Debug.Log`。
- 不提交密钥、账号、证书。

完整规范见 [docs/13-coding-standards.md](docs/13-coding-standards.md)。

---

## 7. Agent 工作流程

### 7.1 开始前

1. 读本文件。
2. 确认任务属于哪个模块、哪个优先级（见 [03-architecture](docs/03-architecture.md) 第 6 节），并看 [plan/README.md](plan/README.md) 的当前阶段，读对应文档。
3. 确认不会跨越 asmdef 边界。
4. 确认不会引入新包/新架构；如需要，先说明理由并更新文档与 ADR。

#### 按难度自动分配模型

除非用户另有指定，主会话按以下规则选择执行模型。主会话已使用目标模型和推理强度时直接处理，否则自动调用对应的子代理。此规则不会更改主会话的模型设置。

| 任务 | 推荐模型 |
|---|---|
| 修改变量、注释、简单代码 | 6.2 Sol Low |
| 阅读和讲解项目代码 | 6.3 Astra Low |
| 日常 C# 功能开发 | **6.3 Astra Low** |
| Unity UI、Prefab 操作 | 6.3 Astra Low |
| Blender 模型创作 | 6.3 Astra Medium |
| 跨模块功能开发 | 6.3 Astra Medium |
| 网络同步、热更新 | 6.3 Astra High |
| 底层架构设计 | 6.3 Astra High |
| 疑难 Bug 排查 | 6.3 Astra High / XHigh |
| 大规模项目审查 | 6.3 Astra XHigh / Ultra |

- **默认主力：6.3 Astra Low**，用于日常开发、功能实现和代码理解。
- **进阶主力：6.3 Astra Medium**，用于复杂功能、跨文件修改和工程任务。
- **节省额度：6.2 Sol Medium**，用于大量常规任务或额度不足时。
- **攻坚模型：6.3 Astra High 以上**，用于复杂架构、核心系统和疑难问题。

**执行与升级**

- **中途升级**时，若仍无法定位根因，或验证失败且修复方向不明，主会话按上表选择更高强度，并移交已查证的事实、尝试和验证结果。
- **混合任务**按上表分别为关键设计、难点和常规实现选择模型。主会话统一分配、整合和验证，子代理不再转派。
- **调用提醒**：每个问题首次成功调用 Astra 子代理时，主会话立即告知实际调用的模型和推理强度。直接调用、中途升级和混合任务都适用。同一问题只提醒一次，调用失败时不发送成功提示。

若无法调用目标模型或子代理，主会话说明限制并继续完成可执行的工作。

### 7.2 修改原则

- **小步提交**：一个 PR/提交只做一件事。
- **不重写无关代码**：保持周围风格一致。
- **不删除用户未提交的改动**：发现陌生改动先询问。
- **不引入新依赖**：需要时先说明理由并更新文档。
- **不改变 ADR**：需要改变时，先写清理由和影响。
- **不做过度抽象**：1–3 人团队，简单直接优先。
- **新功能必须有最小可运行验证**。
- **性能敏感代码必须说明分配情况**。
- **编辑器工具必须放 `Game.Editor`**。
- **发现范围蔓延**：主动提醒，并对照项目非目标。

### 7.3 提交前检查

- [ ] 涉及美术时已附[美术验收记录](docs/art/16-validation.md)，列明预算、实际画面、性能与例外。

- [ ] 编译通过，无新增警告。
- [ ] 相关测试通过。
- [ ] 没有每帧 GC / 热路径分配。
- [ ] 没有跨越 asmdef。
- [ ] 没有 `Resources.Load` / `FindObjectOfType`。
- [ ] 网络功能已完成主机 + 2 个远端客户端的弱网验证。
- [ ] 文档已更新。
- [ ] 没有提交 `Library/`、`Temp/`、`Build/`。

---

## 8. 文档维护

| 改动 | 必须更新 |
|---|---|
| 架构 / 分层 / asmdef / 目录 | [03-architecture](docs/03-architecture.md)，涉及硬规则时也改本文件 |
| 关键方案 / ADR | [04-adr](docs/04-adr.md) |
| 网络协议 / 同步方式 | [05-network](docs/05-network.md) |
| 玩法流程 / 模块职责 | [06-gameplay](docs/06-gameplay.md) |
| 战斗 / 数值 / AI / 物理层 | [07-combat](docs/07-combat.md) |
| 世界 / 流式 / 光照 | [08-world](docs/08-world.md) |
| 存档格式 / 迁移 | [09-save](docs/09-save.md) |
| 美术 / 渲染 / 音频 | [10-art-audio](docs/10-art-audio.md) |
| 美术制作、导入或验收规则 | [美术总纲](docs/art/00-art-bible.md)及相应专项，同步资源管线与性能文档中受影响的条款 |
| 资源 / 配置表 / 本地化 | [11-content-pipeline](docs/11-content-pipeline.md) |
| 性能预算 | [12-performance](docs/12-performance.md) |
| 代码规范 | [13-coding-standards](docs/13-coding-standards.md) |
| 测试 / 构建 / CI | [14-testing-build](docs/14-testing-build.md) |
| 当前进度 / 本周任务 | [当前计划](plan/README.md) |
| 里程碑 / 范围 | [01-product](docs/01-product.md)、[plan/roadmap](plan/roadmap.md)、[plan/risks](plan/risks.md) |
| 新增包 / 引擎版本 | [02-tech-stack](docs/02-tech-stack.md) |
| 任何规范变更 | [docs/CHANGELOG.md](docs/CHANGELOG.md) |

文档与代码冲突时，以代码为准，并立即修正文档。

---

## 9. 沟通

- 文档用中文，代码标识符用英文。
- 不确定时先问，不猜。
- 报告时说清楚：改了什么、为什么、怎么验证。
- 发现范围蔓延时，主动提醒。

---

## 参考

- 当前计划：[plan/README.md](plan/README.md)
- 文档索引：[docs/README.md](docs/README.md)
- 外部链接：[docs/references.md](docs/references.md)
- 变更记录：[docs/CHANGELOG.md](docs/CHANGELOG.md)

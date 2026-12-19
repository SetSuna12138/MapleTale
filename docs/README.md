# 文档索引

> 项目：MapleTale（暂定名）—— 2–4 人第三人称 PvE 动作冒险，以四人合作探索为长期目标。
>
> 本目录是项目的规范与设计文档。入口文档是仓库根目录的 `AGENTS.md`。

> 执行计划（当前阶段、里程碑任务、风险）在 [`../plan/`](../plan/README.md)，不在本目录。

## 怎么读

1. 所有 Agent / 开发者先读 [`../AGENTS.md`](../AGENTS.md)，那里是速览与硬约束。
2. 按任务查下表，只读相关文档，不必一次读完。
3. 文档与代码冲突时，以代码为准，并立即修正文档。

## 文档列表

制作、修改或导入美术资产前，先读[美术资产规范总纲](art/00-art-bible.md)，按任务选择专项，交付时填写[验收记录](art/16-validation.md)。

| 文档 | 内容 | 什么时候读 |
|---|---|---|
| [01-product.md](01-product.md) | 四人合作探索、玩法与美术参考、Demo 范围、非目标与世界观 | 判断需求是否在范围内 |
| [02-tech-stack.md](02-tech-stack.md) | 已用技术、间接依赖、候选工具、首次检出 | 加包、搭环境、换技术 |
| [03-architecture.md](03-architecture.md) | 分层、asmdef、目录、场景组织、三格灰盒的代码入口 | 定位模块、新增代码/程序集/目录 |
| [04-adr.md](04-adr.md) | 架构决策记录 | 想改变关键方案 |
| [05-network.md](05-network.md) | 拓扑、权威、同步、预测、晚加入、断线、测试清单 | 写任何网络功能 |
| [06-gameplay.md](06-gameplay.md) | Bootstrap、Session、Player、Interaction、会话流程 | 做核心玩法流程 |
| [07-combat.md](07-combat.md) | 战斗手感、网络战斗、AI、难度、掉落、物理层 | 做战斗/敌人/伤害 |
| [08-world.md](08-world.md) | 世界规格、流式加载、坐标、NavMesh、光照、世界状态 | 做场景/区域/地形 |
| [09-save.md](09-save.md) | 主机世界与客人奖励的归属、保存时机、格式与迁移 | 做掉落、离队、存档/读档 |
| [10-art-audio.md](10-art-audio.md) | 风格化自然景观、角色与地标辨识、美术预算、命名、音频 | 做 Shader/资产/音频 |
| [11-content-pipeline.md](11-content-pipeline.md) | Addressables、配置表、Prefab、版本控制、校验、本地化 | 接资源/做工具 |
| [12-performance.md](12-performance.md) | 帧预算、性能规则、遥测 | 优化/验收 |
| [13-coding-standards.md](13-coding-standards.md) | 命名、禁止事项、事件、日志、服务注册 | 写代码 |
| [14-testing-build.md](14-testing-build.md) | EditMode 回归、联机测试、构建、CI、Steam | 提测/出包 |
| [references.md](references.md) | 官方文档与工具链接 | 查 API |
| [CHANGELOG.md](CHANGELOG.md) | 文档变更记录 | 追溯规范变化 |

## 阅读路径

- 当前进度 / 本周任务：[当前计划](../plan/README.md)
- 已完成里程碑：[M0 归档](../plan/archive/M0.md)、[M1 归档](../plan/archive/M1.md)
- 定位问题：[三格代码入口](03-architecture.md#51-当前三格灰盒的代码入口) → [检查已保存的启动资源](11-content-pipeline.md#5-资源校验) → [运行对应测试](14-testing-build.md#当前可执行的检查)
- 新成员 / 新 Agent：`AGENTS.md` → 01 → 03 → 13 → 06
- 网络功能：05 → 06 → 07 → 14
- 内容 / 美术：[美术总纲](art/00-art-bible.md) → 对应专项 → 10、11、12
- 系统 / 工具：02 → 03 → 11 → 12

## 相关目录

- [`../plan/`](../plan/README.md)：当前阶段、里程碑任务、风险与归档

## 约定

- 文档用中文，代码标识符用英文。
- 每个文件从 `#` 一级标题开始，标题保持稳定，方便互相链接。
- 改动规范时，同步更新本索引与 [CHANGELOG.md](CHANGELOG.md)。

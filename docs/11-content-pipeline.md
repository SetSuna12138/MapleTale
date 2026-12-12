# 资源与内容管线

> 接资源、做配置表、写导入/校验工具前先读本文。

## 1. Addressables 分组

| 组 | 内容 |
|---|---|
| `Shared` | 通用材质、UI、音效、字体 |
| `Region_Hub` | Hub 区域资源 |
| `Region_Forest` | 森林区域资源 |
| `Region_XXX` | 其他区域 |
| `Characters` | 玩家/敌人 |
| `Audio` | 音乐/音效 |
| `Localization` | 本地化 |

规则：

- 每个区域独立组，避免整包下载。
- 共享资源单独组，避免重复打包。
- 运行时只用 Addressables，禁止 `Resources.Load`。
- 句柄必须释放，泄漏检测纳入周检。
- M2 首轮 B 在 `Region_Forest` 本地组，地址使用完整场景资产路径，附加 `FusionScenes` 标签。Addressables 随 Player Build 构建目录和场景包。进房前解析目录，常规卸载由 Fusion 调用 Addressables，退房时 Unity 的场景卸载事件释放 Addressables 场景句柄。
- M2 双格灰盒在进房前通过 Addressables 异步打开 B 的本地依赖包，随即释放位置句柄。首次加载 B 交给场景持有依赖后，或提前退房时，释放预热句柄。这个步骤不加载场景，不改变接缝放行条件。扩区前重新评估预热成本，避免把全部区域塞进入房流程。
- 保持远程目录关闭。远程目录的构建和加载字段保留 Profile 默认的 `Remote.BuildPath` 与 `Remote.LoadPath` 引用，避免构建报告读取空 ID。

## 2. 配置表

- 小规模配置：ScriptableObject。
- 大规模表格（物品、任务、刷怪）：Excel/CSV → 二进制。
- 导出工具放 `Tools/ConfigExport`。
- 运行时只读，不直接读 Excel。
- 配置表带版本号，存档引用 ID 而不是索引。

## 3. Prefab 规则

- 不跨场景直接引用 Prefab 实例。
- 动态生成物必须可被 Addressables 加载。
- 频繁生成物必须走对象池。
- Prefab 上不允许 Missing Script。
- 提交前运行资源校验。

## 4. 版本控制与提交

- `.gitignore` 排除 `Library/`、`Temp/`、`Obj/`、`Build/`、`Logs/`、`UserSettings/`、`.vs/`。
- 二进制资源走 Git LFS：`*.fbx`、`*.png`、`*.psd`、`*.tga`、`*.wav`、`*.mp3`、`*.exr`、`*.hdr`。Unity 的 `.asset`/`.unity`/`.prefab` 默认是文本 YAML，不要放 LFS；TerrainData 等大二进制资产单独评估。
- 场景文件冲突是常态：**一个 Cell 同时只允许一个人编辑**。
- 大改前先拉取，提交前跑一次完整加载。

## 5. 资源校验

编辑器菜单 `Tools/Project/Validate Assets` 至少检查：

- 命名规范。
- 纹理尺寸/压缩。
- 缺失引用。
- Collider 缺失。
- LOD 配置。
- Addressables 标记。
- 材质 Shader 是否正确。

## 6. 本地化

- MVP 至少支持简体中文 + 英文。
- 文本不硬编码，走 ID + 本地化表。
- UI 预留文本长度，避免英文/中文切换溢出。
- TMP 配置 Fallback 字体，覆盖常用符号。

## 相关文档

- [02-tech-stack.md](02-tech-stack.md)：Addressables 与包
- [03-architecture.md](03-architecture.md)：`Assets/_Project` 目录
- [10-art-audio.md](10-art-audio.md)：资产命名前缀
- [12-performance.md](12-performance.md)：Draw Call 与内存预算

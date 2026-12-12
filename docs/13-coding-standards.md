# 代码规范

> 所有 C# 代码遵守本文。提交前对照 [AGENTS.md](../AGENTS.md) 的检查清单。

## 1. 命名

| 类型 | 规则 | 示例 |
|---|---|---|
| 命名空间 | PascalCase | `Game.Gameplay.Combat` |
| 类/结构体 | PascalCase | `PlayerMotor` |
| 接口 | `I` + PascalCase | `IInteractable` |
| 方法 | PascalCase | `TryAttack` |
| 私有字段 | `_camelCase` | `_moveSpeed` |
| 公共属性 | PascalCase | `CurrentHealth` |
| 常量 | PascalCase | `MaxPlayers` |
| 事件 | `On` + 过去式 | `OnPlayerDied` |
| 枚举 | PascalCase，单数 | `CombatState` |

- 代码标识符用英文。
- 注释可以用中文，但只解释“为什么”，不解释“是什么”。
- 一个文件一个主类，文件名与类名一致。
- 单文件不超过 500 行，超过就拆。

## 2. 禁止事项

- ❌ `Resources.Load`
- ❌ `FindObjectOfType` / `FindFirstObjectByType` 在运行时业务代码中
- ❌ `SendMessage`
- ❌ 全局单例（Bootstrap 注册的服务除外）
- ❌ `DontDestroyOnLoad`（Bootstrap 除外）
- ❌ 每帧 RPC
- ❌ 每帧 `GetComponent`
- ❌ 热路径 LINQ / 字符串拼接
- ❌ 直接修改其他模块的内部状态
- ❌ 在 `Update` 里做全量 AI/寻路
- ❌ 提交 `Library/`、`Temp/`、`Build/`

## 3. 事件

- 使用强类型事件，不用字符串事件名。
- 订阅必须在 `OnDisable`/`OnDestroy` 取消。
- 跨模块事件放 `Game.Core` 或 `Game.Foundation`。
- 事件不携带 Unity 对象引用，传 ID 或 DTO。

## 4. 日志

- 统一走 `Log.Info/Warn/Error`，不直接 `Debug.Log`。
- 网络关键路径加带上下文日志。
- 发布包关闭 Verbose 日志。
- 不打印每帧日志。

## 5. 服务注册

```csharp
public interface ISessionService { /* ... */ }

public sealed class GameBootstrap : MonoBehaviour
{
    private void Awake()
    {
        Services.Register<ISessionService>(new FusionSessionService());
    }
}
```

- 业务代码通过构造函数或 `Services.Get<T>()` 获取服务。
- 不允许在业务代码里 `new` 全局服务。
- 服务生命周期由 Bootstrap 管理。

## 相关文档

- [03-architecture.md](03-architecture.md)：分层与 asmdef
- [05-network.md](05-network.md)：网络代码规则
- [12-performance.md](12-performance.md)：热路径与 GC
- [14-testing-build.md](14-testing-build.md)：测试与构建

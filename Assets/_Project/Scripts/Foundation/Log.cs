using UnityEngine;

namespace Game.Foundation
{
    /// <summary>
    /// 统一日志入口。业务代码禁止直接调用 Debug.Log，发布包才能集中关闭 Verbose 输出。
    /// </summary>
    public static class Log
    {
        public static void Info(string message)
        {
            Debug.Log(message);
        }

        public static void Warn(string message)
        {
            Debug.LogWarning(message);
        }

        public static void Error(string message)
        {
            Debug.LogError(message);
        }
    }
}

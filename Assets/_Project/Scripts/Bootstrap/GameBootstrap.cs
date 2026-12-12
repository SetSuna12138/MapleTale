using Game.Core;
using Game.Foundation;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>
    /// 唯一组合根：负责服务装配与启动流程。场景里只放这一个常驻对象。
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            // 后续在这里按顺序注册服务：配置 → 资源 → 网络 → UI。
            Log.Info("[Bootstrap] MapleTale started.");

            Application.targetFrameRate = 60;
        }

        private void OnDestroy()
        {
            Services.Clear();
        }
    }
}

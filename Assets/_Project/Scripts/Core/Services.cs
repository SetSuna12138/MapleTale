using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// 服务注册表。只有 Bootstrap 允许写入，业务代码只读，避免全局单例散落。
    /// </summary>
    public static class Services
    {
        private static readonly Dictionary<Type, object> Registry = new();

        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Registry[typeof(T)] = service;
        }

        public static T Get<T>() where T : class
        {
            if (Registry.TryGetValue(typeof(T), out var service))
            {
                return (T)service;
            }

            throw new InvalidOperationException($"Service not registered: {typeof(T).Name}");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Registry.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }

            service = null;
            return false;
        }

        public static void Unregister<T>() where T : class => Registry.Remove(typeof(T));

        public static void Clear()
        {
            Registry.Clear();
        }
    }
}

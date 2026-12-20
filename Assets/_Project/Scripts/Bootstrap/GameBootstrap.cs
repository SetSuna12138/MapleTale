using System;
using Game.Core;
using Game.Core.Config;
using Game.Foundation;
using Game.UI;
using UnityEngine;

namespace Game.Bootstrap
{
    /// <summary>
    /// 唯一组合根：负责服务装配与启动流程。场景里只放这一个常驻对象。
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private BestiaryRedDotProvider _bookDots;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            var config = new ConfigService(AddressableConfigLoader.LoadAsync);
            Services.Register<IConfigService>(config);
            Preload(config);
            Services.Register<IAccountService>(new Game.Gameplay.Inventory.LocalAccountService(
                Game.Gameplay.Inventory.SqlitePlayerSaveStore.DatabasePath, PlayerPrefs.GetString("MapleTale.GuestId.v1")));

            Services.Register<IInputContextStack>(new InputContextStack());
            Services.Register(new Game.Gameplay.LocalPlayerAnchor());
            Services.Register(new Game.Gameplay.Combat.BestiaryProgress(
                id => UnityEngine.PlayerPrefs.GetInt("MapleTale.Bestiary.v1." + id, 0),
                (id, stage) =>
                {
                    UnityEngine.PlayerPrefs.SetInt("MapleTale.Bestiary.v1." + id, stage);
                    UnityEngine.PlayerPrefs.Save();
                },
                id => UnityEngine.PlayerPrefs.GetInt("MapleTale.Bestiary.Viewed.v1." + id, 0),
                (id, stage) =>
                {
                    UnityEngine.PlayerPrefs.SetInt("MapleTale.Bestiary.Viewed.v1." + id, stage);
                    UnityEngine.PlayerPrefs.Save();
                }));
            var dots = new RedDotService();
            Services.Register<IRedDotService>(dots);
            _bookDots = new BestiaryRedDotProvider(dots, Services.Get<Game.Gameplay.Combat.BestiaryProgress>());
            Services.Register(new Game.Gameplay.Interaction.NpcInteractions());
            Services.Register<IMapPointRegistry>(new Game.World.MapPointRegistry());
            Services.Register<IUIStack>(new UIStack());
            gameObject.AddComponent<UIInputRouter>();
            Log.Info("[Bootstrap] MapleTale started.");

            ClientSettings.Restore();
        }

        private async void Preload(IConfigService config)
        {
            try
            {
                await config.InitializeAsync();
                if (this != null)
                    Log.Info($"[Config] Loaded {config.Tables.TbItem.DataList.Count} items.");
            }
            catch (Exception error)
            {
                if (this != null)
                    Log.Error($"[Config] Preload failed. Starting a session will retry. {error}");
            }
        }

        private void OnDestroy()
        {
            _bookDots?.Dispose();
            Services.Clear();
        }
    }
}

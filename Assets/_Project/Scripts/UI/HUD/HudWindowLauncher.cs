using System;
using Game.Core;
using Game.Foundation;

using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Game.UI
{
    public abstract class HudWindowLauncher : MonoBehaviour
    {
        [SerializeField] private Image _entry;

        private GameObject _window;
        private int _generation;
        private bool _loading;

        protected abstract string Address { get; }
        protected abstract void AttachView(GameObject instance);

        protected void Awake() => WindowButton.Bind(_entry.transform, Open);

        protected void OnDisable()
        {
            _generation++;
            _loading = false;
            if (_window != null)
            {
                _window.SetActive(false);
                Addressables.ReleaseInstance(_window);
                _window = null;
            }
        }

        private async void Open()
        {
            if (_loading || !Services.TryGet<Game.Core.Config.IConfigService>(out var config) || !config.IsReady ||
                !Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut))
                return;
            if (_window != null)
            {
                _window.SetActive(!_window.activeSelf);
                return;
            }

            int generation = _generation;
            _loading = true;
            AsyncOperationHandle<GameObject> handle = default;
            bool retained = false;
            try
            {
                handle = Addressables.InstantiateAsync(Address, transform, false);
                var instance = await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded || instance == null)
                    throw new InvalidOperationException($"{Address} load failed.", handle.OperationException);
                if (this == null || generation != _generation ||
                    !Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut))
                    return;
                instance.SetActive(false);
                instance.AddComponent<UIPanel>().ConfigureInventory();
                AttachView(instance);
                _window = instance;
                retained = true;
                instance.SetActive(true);
            }
            catch (Exception error)
            {
                if (this != null && generation == _generation)
                    Log.Error($"[{Address}] {error}");
            }
            finally
            {
                if (!retained && handle.IsValid())
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded)
                        Addressables.ReleaseInstance(handle);
                    else
                        Addressables.Release(handle);
                }
                if (this != null && generation == _generation)
                    _loading = false;
            }
        }
    }
}


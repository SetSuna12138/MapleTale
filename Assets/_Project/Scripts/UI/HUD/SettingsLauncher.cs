using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class SettingsLauncher : MonoBehaviour
    {
        [SerializeField] private Image _entry;
        [SerializeField] private RectTransform _window;
        [SerializeField] private Text _code;
        [SerializeField] private Button _leave;

        private void Awake()
        {
            _window.gameObject.SetActive(false);
            _window.gameObject.AddComponent<UIPanel>().ConfigureInventory();
            _window.gameObject.AddComponent<SettingsView>().Build(_code, _leave, GetComponent<HudWindowSkin>());
            WindowButton.Bind(_entry.transform, Toggle);
        }

        private void Toggle()
        {
            if (Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut))
                _window.gameObject.SetActive(!_window.gameObject.activeSelf);
        }

        private void OnDisable()
        {
            if (_window) _window.gameObject.SetActive(false);
        }
    }
}

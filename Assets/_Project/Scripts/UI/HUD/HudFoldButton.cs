using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class HudFoldButton : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Text _label;
        [SerializeField] private string _collapsedLabel;

        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void OnEnable()
        {
            _button.onClick.AddListener(Toggle);
            Refresh();
        }

        private void OnDisable() => _button.onClick.RemoveListener(Toggle);

        internal void Expand()
        {
            _content.SetActive(true);
            Refresh();
        }

        private void Toggle()
        {
            _content.SetActive(!_content.activeSelf);
            Refresh();
        }

        private void Refresh() => _label.text = _content.activeSelf ? "收起" : _collapsedLabel;
    }
}

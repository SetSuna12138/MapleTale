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
        private Transform _chevron;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _chevron = transform.Find("QuestChevron");
        }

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

        private void Refresh()
        {
            bool expanded = _content.activeSelf;
            if (_chevron)
            {
                _chevron.localRotation = expanded ? Quaternion.identity : Quaternion.Euler(0, 0, 180);
                _button.image.color = expanded ? Color.clear : Color.white;
                return;
            }
            _label.text = expanded ? "收起" : _collapsedLabel;
        }
    }
}

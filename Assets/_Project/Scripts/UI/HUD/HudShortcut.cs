using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Toggle))]
    public sealed class HudShortcut : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private Image _background;
        private Toggle _toggle;
        private bool _hovered;
        private bool _pressed;
        private bool _focused;

        private void Awake() => _toggle = GetComponent<Toggle>();

        private void OnEnable()
        {
            _toggle.onValueChanged.AddListener(Refresh);
            Refresh(_toggle.isOn);
        }

        private void OnDisable()
        {
            _toggle.onValueChanged.RemoveListener(Refresh);
            _toggle.SetIsOnWithoutNotify(false);
            _hovered = _pressed = _focused = false;
        }

        public void OnPointerEnter(PointerEventData data)
        {
            _hovered = true;
            Refresh(_toggle.isOn);
        }

        public void OnPointerExit(PointerEventData data)
        {
            _hovered = false;
            Refresh(_toggle.isOn);
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left)
                return;
            _pressed = true;
            Refresh(_toggle.isOn);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left)
                return;
            _pressed = false;
            Refresh(_toggle.isOn);
        }

        public void OnSelect(BaseEventData data)
        {
            _focused = data is not PointerEventData;
            Refresh(_toggle.isOn);
        }

        public void OnDeselect(BaseEventData data)
        {
            _focused = false;
            Refresh(_toggle.isOn);
        }

        private void Refresh(bool selected)
        {
            bool highlight = _hovered || _focused;
            bool down = _pressed && _hovered;
            _icon.rectTransform.localScale = Vector3.one * (down ? 0.90f : highlight ? 1.08f : 1f);
            _icon.color = selected ? new Color32(244, 198, 92, 255) : Color.white;
            _background.color = down ? new Color32(9, 27, 38, 242)
                : highlight ? new Color32(42, 99, 108, 235)
                : new Color32(12, 37, 49, 190);
        }
    }
}

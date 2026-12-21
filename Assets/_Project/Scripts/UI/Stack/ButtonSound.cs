using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    [DisallowMultipleComponent]
    internal sealed class ButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        private Button _button;
        private UISound _sound;

        internal static void Attach(Button button, UISound sound = UISound.Click)
        {
            if (button.TryGetComponent<ButtonSound>(out _)) return;
            var feedback = button.gameObject.AddComponent<ButtonSound>();
            feedback._button = button;
            feedback._sound = sound;
            button.onClick.AddListener(feedback.Play);
        }

        private void Play() => UISounds.Queue(_sound);

        public void OnPointerEnter(PointerEventData data)
        {
            if (_button && _button.isActiveAndEnabled && _button.IsInteractable() &&
                !data.dragging && data.delta.sqrMagnitude > 0f)
                UISounds.Queue(UISound.Hover);
        }

        private void OnDestroy()
        {
            if (_button) _button.onClick.RemoveListener(Play);
        }
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    internal static class WindowButton
    {
        internal static Button Bind(Transform root, UnityAction action)
        {
            var image = root.GetComponent<Image>();
            image.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            return button;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class HudWindowSkin : MonoBehaviour
    {
        [SerializeField] private Sprite _frame, _panel, _row, _active, _divider;
        [SerializeField] private Sprite _book, _trophy, _gear;

        [SerializeField] private Sprite _quest, _chat, _shop, _focus;

        internal Sprite Quest => _quest;
        internal Sprite Chat => _chat;
        internal Sprite Shop => _shop;
        internal void Focus(Image image) => Paint(image, _focus, 1f);

        internal Sprite Trophy => _trophy;
        internal Sprite Book => _book;
        internal Sprite Gear => _gear;

        private static void Paint(Image image, Sprite sprite, float scale)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = scale;
            image.color = Color.white;
        }

        internal void Frame(Image image) => Paint(image, _frame, .56f);
        internal void Panel(Image image) => Paint(image, _panel, .75f);
        internal void Row(Image image) => Paint(image, _row, 1f);
        internal void Button(Image image) => Paint(image, _frame, 1.65f);
        internal void Active(Image image) => Paint(image, _active, 1f);
        internal void Divider(Image image) => Paint(image, _divider, 1f);

        internal void Emblem(Transform parent, Sprite sprite)
        {
            var go = new GameObject("Emblem", typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.anchoredPosition = new Vector2(52, -40);
            rect.sizeDelta = new Vector2(52, 52);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        internal void Window(Transform root, Sprite sprite)
        {
            root.Find("Border").GetComponent<Image>().enabled = false;
            var background = root.Find("Background").GetComponent<Image>();
            Frame(background);
            background.rectTransform.sizeDelta = Vector2.zero;
            background.raycastTarget = true;
            var header = root.Find("Header");
            header.GetComponent<Image>().color = Color.clear;
            Emblem(header, sprite);
            var title = header.Find("Title").GetComponent<Text>();
            title.rectTransform.offsetMin = new Vector2(90, 0);
            title.color = new Color32(255, 232, 181, 255);
            Divider(header.Find("Divider").GetComponent<Image>());
            var close = header.Find("ClosePlaceholder").GetComponent<Image>();
            Button(close);
            close.rectTransform.anchoredPosition = new Vector2(-51, 0);
        }
    }
}

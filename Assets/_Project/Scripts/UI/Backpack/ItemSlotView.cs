using Game.Core;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class ItemSlotView
    {
        private readonly GameObject _root;
        private readonly Text _name;
        private readonly ItemIconView _icon;
        private readonly Text _count;
        private readonly GameObject _selected;
        private readonly Image _frame;
        private readonly Color _empty;
        private int _slot;
        private readonly RedDotGraphic _badge;

        public ItemSlotView(Transform root, Action<int> select)
        {
            _root = root.gameObject;
            _badge = RedDotGraphic.Attach(root, null, 14);
            _frame = root.GetComponent<Image>();
            _empty = _frame.color;
            _count = root.Find("ItemCount").GetComponent<Text>();
            _selected = root.Find("Selected").gameObject;
            _name = UnityEngine.Object.Instantiate(_count, root, false);
            _name.name = "ItemName";
            _name.alignment = TextAnchor.MiddleCenter;
            _name.fontSize = 17;
            _name.resizeTextForBestFit = true;
            _name.resizeTextMinSize = 12;
            _name.resizeTextMaxSize = 17;
            _name.rectTransform.anchoredPosition = new Vector2(8, -6);
            _name.rectTransform.sizeDelta = new Vector2(72, 48);
            _icon = new ItemIconView(root.Find("ItemIcon").GetComponent<Image>(), _name);
            _count.gameObject.AddComponent<Outline>();
            WindowButton.Bind(root, () =>
            {
                if (_slot >= 0) UISounds.Queue(UISound.ItemMove);
                select(_slot);
            }, UISound.Silent);
        }

        public void ReleaseIcon() => _icon.Release();

        public void Bind(int slot, string name, int count, Color color, bool selected, bool visible,
            RedDotNode badge = null, string iconPath = null)
        {
            _slot = slot;
            _badge.Bind(badge);
            _root.SetActive(visible);
            _selected.SetActive(selected);
            _frame.color = count > 0 ? color : _empty;
            _name.gameObject.SetActive(count > 0);
            _icon.Bind(iconPath, name, Color.white);
            _name.color = color;
            _count.gameObject.SetActive(count > 1);
            _count.text = count > 1 ? count.ToString() : string.Empty;
        }
    }
}

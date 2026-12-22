using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class QuickSlotBar : MonoBehaviour
    {
        private readonly ItemIconView[] _icons = new ItemIconView[QuickSlots.Size];
        private static readonly Key[] Keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private readonly Text[] _labels = new Text[QuickSlots.Size];
        private readonly long[] _counts = new long[QuickSlots.Size];
        private readonly int[] _shown = new int[QuickSlots.Size];
        private IInventoryService _bag;
        private IConfigService _config;
        private IInputContextStack _input;
        private IUIStack _windows;
        private QuickSlots _slots;
        private Text _notice;
        private float _until;
        private int _lastFrame = -1;

        private void Awake()
        {
            for (int i = 0; i < QuickSlots.Size; i++)
            {
                int slot = i;
                var root = transform.Find($"Slot {i + 1}");
                WindowButton.Bind(root, () => Activate(slot), UISound.Silent).navigation = new Navigation { mode = Navigation.Mode.None };
                var icon = root.Find("Item Slot").GetComponent<Image>();
                var fallback = Instantiate(root.Find("Index").GetComponent<Text>(), root, false);
                fallback.name = "ItemName";
                fallback.rectTransform.anchoredPosition = new Vector2(8, -9);
                fallback.rectTransform.sizeDelta = new Vector2(68, 40);
                fallback.resizeTextForBestFit = true;
                fallback.resizeTextMinSize = 11;
                fallback.resizeTextMaxSize = 17;
                fallback.raycastTarget = false;
                _icons[i] = new ItemIconView(icon, fallback);
                var label = Instantiate(root.Find("Index").GetComponent<Text>(), root, false);
                label.name = "Quantity";
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.one * 0.5f;
                label.rectTransform.anchoredPosition = new Vector2(-1, 0);
                label.rectTransform.sizeDelta = new Vector2(68, 64);
                label.alignment = TextAnchor.LowerRight;
                label.raycastTarget = false;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 11;
                label.resizeTextMaxSize = 21;
                label.text = "";
                label.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1.5f, -1.5f);
                _labels[i] = label;
            }
            _notice = Instantiate(_labels[0], transform, false);
            _notice.rectTransform.anchoredPosition = new Vector2(0, 80);
            _notice.rectTransform.sizeDelta = new Vector2(600, 38);
            _notice.alignment = TextAnchor.MiddleCenter;
        }

        private void OnEnable()
        {
            if (!Services.TryGet<IInventoryService>(out var bag)) return;
            _input = Services.Get<IInputContextStack>();
            _windows = Services.Get<IUIStack>();
            _config = Services.Get<IConfigService>();
            if (_bag != bag)
            {
                Services.TryGet<CharacterPreferences>(out var preferences);
                _slots = new QuickSlots(_config, bag, preferences);
            }
            _bag = bag;
            _bag.Model.OnChanged += Refresh;
            _bag.Completed += Report;
            Refresh();
        }

        private void OnDisable()
        {
            if (_bag == null) return;
            _bag.Model.OnChanged -= Refresh;
            _bag.Completed -= Report;
            for (int i = 0; i < _icons.Length; i++)
            {
                _icons[i].Release();
                _shown[i] = -1;
            }
            _notice.text = "";
        }

        private void Update()
        {
            if (_until > 0 && Time.unscaledTime >= _until)
            {
                _notice.text = "";
                _until = 0;
            }
            var keys = Keyboard.current;
            if (keys == null || _input == null || !_input.IsAllowed(InputCapability.Shortcut)) return;
            for (int i = 0; i < QuickSlots.Size; i++)
                if (keys[Keys[i]].wasPressedThisFrame)
                {
                    Activate(i);
                    return;
                }
        }

        private void Activate(int index)
        {
            if (_input == null || !_input.IsAllowed(InputCapability.Shortcut) || _lastFrame == Time.frameCount) return;
            _lastFrame = Time.frameCount;
            if (_windows.Peek(UILayer.Window) is UIPanel panel &&
                panel.TryGetComponent<BackpackView>(out var view))
            {
                int id = view.SelectedConsumable;
                if (id == 0) { UISounds.Queue(UISound.Error); Notify("请先在背包中选择消耗品"); return; }
                if (_slots.Toggle(index, id))
                {
                    UISounds.Queue(UISound.ItemMove);
                    Refresh();
                    view.ShowBinding(_slots[index] == 0 ? "已解除绑定" : $"快捷键 {index + 1}");
                }
                return;
            }

            int source = _slots.FindStack(index);
            if (source < 0)
            {
                UISounds.Queue(UISound.Error);
                Notify(_slots[index] == 0 ? "在背包中选中消耗品，按数字键绑定" : "该物品已用完");
                return;
            }
            UISounds.Request(_bag, BagAction.Use, source, _slots[index]);
        }

        private void Report(BagResult result)
        {
            if (result == BagResult.AtCap) Notify("当前数值已满，未消耗药水");
            else if (result == BagResult.Unavailable) Notify("当前状态无法操作");
        }

        private void Notify(string message)
        {
            _notice.text = message;
            _until = Time.unscaledTime + 1.6f;
        }

        private void Refresh()
        {
            for (int i = 0; i < QuickSlots.Size; i++)
            {
                int id = _slots[i];
                long count = _slots.Count(i);
                if (_shown[i] == id && _counts[i] == count) continue;
                _shown[i] = id;
                _counts[i] = count;
                var item = id == 0 ? null : _config.Tables.TbItem.Get(id);
                ShowItem(i, item?.Icon, item?.Name, count);
            }
        }

        private void ShowItem(int index, string key, string itemName, long count)
        {
            var label = _labels[index];
            label.color = count == 0 ? Color.gray : Color.white;
            label.text = itemName == null ? "" : count.ToString();
            _icons[index].Bind(key, itemName, label.color);
        }
    }
}

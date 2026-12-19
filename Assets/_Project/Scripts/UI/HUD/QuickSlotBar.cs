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
                WindowButton.Bind(root, () => Activate(slot)).navigation = new Navigation { mode = Navigation.Mode.None };
                var label = Instantiate(root.Find("Index").GetComponent<Text>(), root.Find("Item Slot"), false);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.one * 0.5f;
                label.rectTransform.anchoredPosition = Vector2.zero;
                label.rectTransform.sizeDelta = new Vector2(70, 68);
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 11;
                label.resizeTextMaxSize = 21;
                label.text = "";
                _labels[i] = label;
            }
            _notice = Instantiate(_labels[0], transform, false);
            _notice.rectTransform.anchoredPosition = new Vector2(0, 80);
            _notice.rectTransform.sizeDelta = new Vector2(600, 38);
            _notice.gameObject.AddComponent<Outline>();
        }

        private void OnEnable()
        {
            if (!Services.TryGet<IInventoryService>(out var bag)) return;
            _input = Services.Get<IInputContextStack>();
            _windows = Services.Get<IUIStack>();
            _config = Services.Get<IConfigService>();
            if (_bag != bag) _slots = new QuickSlots(_config, bag);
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
                if (id == 0) { Notify("请先在背包中选择消耗品"); return; }
                if (_slots.Toggle(index, id))
                {
                    Refresh();
                    view.ShowBinding(_slots[index] == 0 ? "已解除绑定" : $"快捷键 {index + 1}");
                }
                return;
            }

            int source = _slots.FindStack(index);
            if (source < 0)
            {
                Notify(_slots[index] == 0 ? "在背包中选中消耗品，按数字键绑定" : "该物品已用完");
                return;
            }
            _bag.Request(BagAction.Use, source, _slots[index]);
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
                var label = _labels[i];
                if (id == 0) { label.text = ""; continue; }
                var item = _config.Tables.TbItem.Get(id);
                string name = item.EffectId_Ref.Kind switch
                {
                    "HealHP" => "生命", "HealMP" => "魔力", _ => item.Name
                };
                label.text = $"{name}\n×{count}";
                label.color = count == 0 ? Color.gray : item.EffectId_Ref.Kind == "HealHP"
                    ? new Color32(255, 158, 148, 255) : new Color32(141, 207, 255, 255);
            }
        }
    }
}

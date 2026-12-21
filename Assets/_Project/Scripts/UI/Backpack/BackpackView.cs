using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Loot;
using Game.Gameplay.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class BackpackView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private IInventoryService _inventory;
        private SessionRedDotProvider _notifications;
        private IConfigService _config;
        private CharacterStats _stats;
        private ItemSlotView[] _slots;
        private ItemIconView _detailIcon;
        private ItemIconView _coin;
        private Text _gold;
        private int[] _indices;
        private readonly Text[] _tabs = new Text[5];
        private readonly int[] _types = { 0, 1, 2, 3, 4 };
        private int _filter;
        private int _page;
        private int _pages;
        private int _selected = -1;
        private int _itemId;
        private int _instanceId;
        private bool _confirm;
        private Text _title, _quality, _description, _capacity, _indicator, _discardText, _initial;
        private Button _previous, _next, _discard, _use;
        private Text _useLabel;
        private RectTransform _viewport;
        private bool _dragging;
        private readonly Image[] _tabFrames = new Image[5];
        private Sprite _activeTab, _inactiveTab;


        private void Awake()
        {
            _inventory = Services.Get<IInventoryService>();
            _config = Services.Get<IConfigService>();
            _stats = Services.Get<CharacterStats>();
            _notifications = Services.Get<SessionRedDotProvider>();
            _indices = new int[_inventory.Model.Capacity];
            transform.Find("Background").GetComponent<Image>().raycastTarget = true;
            WindowButton.Bind(transform.Find("Header/ClosePlaceholder"), () => gameObject.SetActive(false));
            var content = transform.Find("Content");
            var tabs = content.Find("CategoryBar");
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                var tab = tabs.GetChild(i);
                _tabFrames[i] = tab.GetComponent<Image>();
                _tabs[i] = tab.Find("Label").GetComponent<Text>();
                RedDotGraphic.Attach(tab, Services.Get<IRedDotService>().Register(RedDotKeys.Category(_types[i])));
                WindowButton.Bind(tab, () => ChangeCategory(index), UISound.Tab);
            }

            _activeTab = _tabFrames[0].sprite;
            _inactiveTab = _tabFrames[1].sprite;
            var area = content.Find("InventoryArea");
            _viewport = (RectTransform)area.Find("ScrollView/Viewport");
            var track = _viewport.Find("Content");
            // 保留三页美术预览，运行时反复绑定第一页的格子。
            for (int i = 1; i < track.childCount; i++)
                track.GetChild(i).gameObject.SetActive(false);
            var grid = track.GetChild(0);
            _slots = new ItemSlotView[grid.childCount];
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new ItemSlotView(grid.GetChild(i), SelectSlot);

            var nav = area.Find("Pagination");
            _indicator = nav.Find("PageIndicator").GetComponent<Text>();
            _previous = WindowButton.Bind(nav.Find("PrevButton"), () => Turn(-1));
            _next = WindowButton.Bind(nav.Find("NextButton"), () => Turn(1));
            var detail = content.Find("ItemDetail");
            _title = detail.Find("ItemName").GetComponent<Text>();
            _quality = detail.Find("ItemQuality").GetComponent<Text>();
            _description = detail.Find("ItemDescription").GetComponent<Text>();
            _description.rectTransform.anchoredPosition = new Vector2(20, -347);
            _description.rectTransform.sizeDelta = new Vector2(392, 197);
            _description.supportRichText = true;
            _description.resizeTextForBestFit = true;
            _description.resizeTextMinSize = 13;
            _description.resizeTextMaxSize = 21;
            _initial = Instantiate(_title, detail.Find("ItemIcon"), false);
            _initial.rectTransform.anchoredPosition = Vector2.zero;
            _initial.rectTransform.sizeDelta = new Vector2(128, 128);
            _initial.fontSize = 48;
            var image = detail.Find("ItemIcon/Empty").GetComponent<Image>();
            image.rectTransform.anchoredPosition = new Vector2(10, -10);
            image.rectTransform.sizeDelta = new Vector2(108, 108);
            _detailIcon = new ItemIconView(image, _initial);
            _use = WindowButton.Bind(detail.Find("ActionButtons/UseButton"), Use, UISound.Silent);
            _useLabel = _use.transform.Find("Label").GetComponent<Text>();
            _discard = WindowButton.Bind(detail.Find("ActionButtons/DiscardButton"), Discard, UISound.Silent);
            _discardText = _discard.transform.Find("Label").GetComponent<Text>();
            var footer = transform.Find("Footer");
            _gold = footer.Find("CurrencyBar").GetComponent<Text>();
            _gold.rectTransform.anchoredPosition = new Vector2(727, -6);
            _gold.rectTransform.sizeDelta = new Vector2(124, 48);
            _gold.resizeTextForBestFit = true;
            _gold.resizeTextMinSize = 14;
            _gold.resizeTextMaxSize = 20;
            var coin = new GameObject("Maple Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = coin.rectTransform;
            rect.SetParent(footer, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(690, -15);
            rect.sizeDelta = new Vector2(30, 30);
            _coin = new ItemIconView(coin);
            _capacity = footer.Find("Capacity").GetComponent<Text>();
            _capacity.rectTransform.anchoredPosition = new Vector2(856, -6);
            _capacity.rectTransform.sizeDelta = new Vector2(124, 48);
            _capacity.resizeTextForBestFit = true;
            _capacity.resizeTextMinSize = 14;
            _capacity.resizeTextMaxSize = 20;
            WindowButton.Bind(footer.Find("SortButton"), () => UISounds.Request(_inventory, BagAction.Sort), UISound.Silent);
        }

        private void OnEnable()
        {
            _coin.Bind(DropRules.GoldIcon, null, Color.white);
            _inventory.Model.OnChanged += ResetSelection;
            _inventory.Completed += Report;
            _stats.OnChanged += RefreshRequirement;
            ChangeCategory(_filter);
        }

        private void OnDisable()
        {
            _inventory.Model.OnChanged -= ResetSelection;
            _inventory.Completed -= Report;
            _stats.OnChanged -= RefreshRequirement;
            _detailIcon.Release();
            _coin.Release();
            foreach (var slot in _slots) slot.ReleaseIcon();
            _dragging = false;
        }

        private void ChangeCategory(int index)
        {
            _filter = index;
            _page = 0;
            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].color = i == index ? new Color32(51, 31, 15, 255) : Color.white;
                _tabFrames[i].sprite = i == index ? _activeTab : _inactiveTab;
            }
            ResetSelection();
        }

        private void Turn(int step)
        {
            int target = _page + step;
            if (target < 0 || target >= _pages)
                return;
            _page = target;
            UISounds.Queue(UISound.Tab);
            ResetSelection();
        }

        private void ResetSelection() => SelectSlot(-1);

        private void SelectSlot(int index)
        {
            _selected = index;
            _confirm = false;
            var model = _inventory.Model;
            if (index >= 0) _notifications.ViewItem(model[index]);
            int count = 0;
            for (int i = 0; i < model.Capacity; i++)
            {
                var stack = model[i];
                if (_filter == 0 || (stack.Count > 0 && _config.Tables.TbItem.Get(stack.ItemId).TypeId == _types[_filter]))
                    _indices[count++] = i;
            }
            _pages = Mathf.Max(1, (count + _slots.Length - 1) / _slots.Length);
            _page = Mathf.Min(_page, _pages - 1);
            for (int i = 0; i < _slots.Length; i++)
            {
                int pos = _page * _slots.Length + i;
                int source = pos < count ? _indices[pos] : -1;
                var stack = source < 0 ? default : model[source];
                if (stack.Count > 0 && _config.TryGetItem(stack.ItemId, out var item))
                {
                    ColorUtility.TryParseHtmlString(item.QualityId_Ref.Color, out var color);
                    _slots[i].Bind(source, item.Name, stack.Count, color, source == index, true,
                        _notifications.ItemNode(stack), item.Icon);
                }
                else
                    _slots[i].Bind(-1, "", 0, Color.white, false, _filter != 0 || source >= 0);
            }
            _indicator.text = $"{_page + 1} / {_pages}";
            _previous.interactable = _page > 0;
            _next.interactable = _page + 1 < _pages;
            _gold.text = model.Gold.ToString();
            _capacity.text = $"容量 {model.Used}/{model.Capacity}";
            _discardText.text = "丢弃 1 个";
            _discard.interactable = index >= 0;
            _use.interactable = false;
            _useLabel.text = "使用";
            if (index < 0)
            {
                _detailIcon.Release();
                _title.text = "未选择物品";
                _quality.text = "品质  —";
                _description.text = "选择左侧格子查看物品信息";
                return;
            }
            _itemId = model[index].ItemId;
            _instanceId = model[index].InstanceId;
            var selected = _config.Tables.TbItem.Get(_itemId);
            _title.text = _instanceId == 0 ? selected.Name : $"{selected.Name}  #{_instanceId}";
            _detailIcon.Bind(selected.Icon, selected.Name.Substring(0, 1), Color.white);
            if (ColorUtility.TryParseHtmlString(selected.QualityId_Ref.Color, out var tint))
                _initial.color = tint;
            _quality.text = $"{selected.QualityId_Ref.Name}  ·  {selected.TypeId_Ref.Name}  × {model[index].Count}";
            _description.text = selected.Description + $"\n售价  {selected.SellPrice}    ·    堆叠上限  {selected.MaxStack}";
            if (selected.TypeId == 1)
            {
                var gear = _config.Tables.TbEquipment.Get(_itemId);
                var worn = _inventory.EquippedItem(gear.Slot - 1);
                _description.text += "\n" + EquipmentText.Describe(_config, _itemId, worn.ItemId);
                RefreshRequirement();
            }
            else if (selected.TypeId == 2)
            {
                _use.interactable = true;
                _description.text += $"\n{selected.EffectId_Ref.Name} +{selected.EffectId_Ref.Amount}\n按 1–9 绑定快捷栏，再按同一键解除";
            }
        }

        private void RefreshRequirement()
        {
            if (_selected < 0 || _config.Tables.TbItem.Get(_itemId).TypeId != 1) return;
            var gear = _config.Tables.TbEquipment.Get(_itemId);
            if (!_stats.IsBound)
            {
                _use.interactable = false;
                _useLabel.text = "等待角色";
                return;
            }
            var result = InventoryService.CheckRequirements(gear, _stats.Final.Level, _stats.Definition.Job);
            _use.interactable = _stats.IsBound && result == BagResult.Success;
            _useLabel.text = result switch
            {
                BagResult.LevelTooLow => "等级不足",
                BagResult.WrongJob => "职业不符",
                _ => _inventory.EquippedItem(gear.Slot - 1).IsEquipment ? "替换装备" : "装备"
            };
        }

        internal int SelectedConsumable => _selected >= 0 && _config.Tables.TbItem.Get(_itemId).TypeId == 2 ? _itemId : 0;

        internal void ShowBinding(string message)
        {
            if (SelectedConsumable == 0) return;
            var item = _config.Tables.TbItem.Get(_itemId);
            _quality.text = $"{item.QualityId_Ref.Name}  ·  {item.TypeId_Ref.Name}  × {_inventory.Model[_selected].Count}";
            _quality.text += "  ·  " + message;
        }

        private void Use()
        {
            if (_selected >= 0) UISounds.Request(_inventory, BagAction.Use, _selected, _itemId, _instanceId);
        }

        private void Report(BagResult result)
        {
            if (result == BagResult.Success || result == BagResult.PickupFull || result == BagResult.GoldLimit) return;
            _description.text = result switch
            {
                BagResult.LevelTooLow => "角色等级不足",
                BagResult.WrongJob => "角色职业不符",
                BagResult.AtCap => "当前数值已满，未消耗药水",
                BagResult.Unavailable => "当前状态无法操作",
                BagResult.Stale => "背包已变化，请重新选择",
                _ => "无法使用该物品"
            };
        }

        private void Discard()
        {
            if (_selected < 0)
                return;
            if (!_confirm)
            {
                _confirm = true;
                UISounds.Queue(UISound.Click);
                _discardText.text = "确认丢弃 1 个";
                return;
            }
            UISounds.Request(_inventory, BagAction.Discard, _selected, _itemId, _instanceId);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            _dragging = RectTransformUtility.RectangleContainsScreenPoint(_viewport, data.pressPosition, data.pressEventCamera);
            if (_dragging)
                data.eligibleForClick = false;
        }

        public void OnDrag(PointerEventData data) { }

        public void OnEndDrag(PointerEventData data)
        {
            Vector2 delta = data.position - data.pressPosition;
            if (_dragging && Mathf.Abs(delta.x) > Mathf.Max(40f, Mathf.Abs(delta.y)))
                Turn(delta.x < 0 ? 1 : -1);
            _dragging = false;
        }
    }
}

using System.Collections.Generic;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class GroceryShopView : MonoBehaviour
    {
        private static readonly Color Gold = new Color32(248, 201, 115, 255);
        private static readonly Color Cream = new Color32(244, 230, 202, 255);
        private static readonly Color Brown = new Color32(70, 53, 45, 255);
        private readonly ItemIconView[] _icons = new ItemIconView[GroceryShop.Count];
        private ItemIconView _detailIcon;
        private HudWindowSkin _skin;
        private readonly Image[] _rows = new Image[GroceryShop.Count];
        private Font _font;
        private IConfigService _config;
        private InventoryModel _bag;
        private NetworkPlayerInventory _player;
        private Text _wallet, _name, _description, _owned, _quantity, _total, _message;
        private Button _trade, _minus, _plus, _maximum, _previous, _next, _buyTab, _sellTab;
        private readonly List<int> _slots = new();
        private readonly Text[] _names = new Text[GroceryShop.Count], _prices = new Text[GroceryShop.Count];
        private Text _tradeLabel, _pageLabel;
        private int _selected, _count, _page, _slot, _itemId, _instance, _limit;
        private float _nextTradeAt;
        private bool _waiting, _selling, _confirm;
        private string _receipt;

        internal static GroceryShopView Create(Transform parent, Font font)
        {
            var go = new GameObject("Grocery Shop", typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(820, 488);
            var view = go.AddComponent<GroceryShopView>();
            view._font = font;
            view._config = Services.Get<IConfigService>();
            view.Build();
            return view;
        }

        private void Build()
        {
            _skin = GetComponentInParent<HudWindowSkin>(true);
            _skin.Frame(GetComponent<Image>());
            _skin.Emblem(transform, _skin.Shop);
            Label("东市杂货铺", 84, 15, 150, 52, 27, Gold);
            _buyTab = Control("购买", 240, 19, 100, () => Switch(false));
            _sellTab = Control("出售", 350, 19, 100, () => Switch(true));
            _wallet = Label("", 460, 15, 328, 52, 19, Gold, TextAnchor.MiddleRight);
            _skin.Divider(Box("Divider", 32, 78, 756, 2, Brown));
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                int id = GroceryShop.ItemAt(i);

                float y = 104 + 92 * i;
                _rows[i] = Box("Offer " + id, 32, y, 332, 80, Brown);
                WindowButton.Bind(_rows[i].transform, () => Select(index));
                _icons[i] = new ItemIconView(Box("Item", 44, y + 9, 62, 62, Color.white));
                _names[i] = Label("", 116, y + 5, 232, 36, 21, Cream);
                _prices[i] = Label("", 116, y + 40, 232, 30, 17, Gold);
            }

            _skin.Row(Box("Details", 380, 96, 415, 151, Brown));
            _detailIcon = new ItemIconView(Box("Preview", 395, 119, 72, 72, Color.white));
            _name = Label("", 480, 98, 300, 44, 24, Gold);
            _description = Label("", 480, 144, 300, 60, 19, Cream);
            _owned = Label("", 397, 209, 388, 36, 18, Cream);
            _minus = Control("-", 397, 256, 58, () => Change(_count - 1));
            _quantity = Label("", 455, 256, 128, 44, 22, Cream, TextAnchor.MiddleCenter);
            _plus = Control("+", 583, 256, 58, () => Change(_count + 1));
            _maximum = Control("最大", 659, 256, 128, () => Change(_limit));
            _total = Label("", 397, 316, 388, 46, 21, Gold);
            _message = Label("", 32, 368, 756, 46, 18, Cream);
            Control("返回对话", 32, 421, 174, () => gameObject.SetActive(false));
            _previous = Control("<", 240, 421, 50, () => Turn(-1));
            _pageLabel = Label("", 292, 421, 156, 44, 18, Gold, TextAnchor.MiddleCenter);
            _next = Control(">", 450, 421, 50, () => Turn(1));
            _trade = WindowButton.Bind(Box("Trade", 573, 421, 214, 44, Brown).transform, Trade);
            _skin.Active(_trade.image);
            _tradeLabel = Label("", 573, 421, 214, 44, 20, Brown, TextAnchor.MiddleCenter);
        }

        internal void Open(NetworkPlayerInventory player)
        {
            _player = player;
            _bag = Services.Get<IInventoryService>().Model;
            _bag.OnChanged += BagChanged;
            _waiting = player.TradePending;
            if (!_waiting)
            {
                _selected = _page = 0;
                _selling = _confirm = false;
                _count = 1;
                _nextTradeAt = 0;
            }
            _message.text = _waiting ? "正在确认上一笔交易…" : "";
            gameObject.SetActive(true);
            Refresh();
        }

        private void OnDisable()
        {
            if (_bag != null) _bag.OnChanged -= BagChanged;
            foreach (var icon in _icons) icon?.Release();
            _detailIcon?.Release();
            _bag = null;
            _player = null;
        }

        private void Switch(bool selling)
        {
            if (_waiting) return;
            _selling = selling;
            _selected = _page = 0;
            Change(1);
        }

        private void Turn(int step)
        {
            if (_waiting) return;
            _page = Mathf.Clamp(_page + step, 0, Mathf.Max(0, (_slots.Count - 1) / _rows.Length));
            Select(0);
        }

        private void Select(int index)
        {
            if (_waiting) return;
            _selected = index;
            Change(1);
        }

        private void Change(int count)
        {
            if (_waiting) return;
            _confirm = false;
            _count = Mathf.Max(1, count);
            _message.text = "";
            Refresh();
        }

        private void BagChanged()
        {
            if (_confirm) _message.text = "背包已更新，请重新确认出售物品。";
            _confirm = false;
            if (!_waiting && _selling) _count = 1;
            Refresh();
        }

        private void StyleTab(Button tab, bool active)
        {
            if (active) _skin.Active(tab.image);
            else _skin.Panel(tab.image);
            tab.GetComponentInChildren<Text>().color = active ? Brown : Cream;
        }

        private void Refresh()
        {
            _slots.Clear();
            for (int i = 0; i < _bag.Capacity; i++)
                if (_bag[i].Count > 0 && GroceryShop.SellPrice(_config, _bag[i].ItemId) > 0)
                    _slots.Add(i);
            int pages = _selling ? Mathf.Max(1, (_slots.Count + _rows.Length - 1) / _rows.Length) : 1;
            _page = Mathf.Clamp(_page, 0, pages - 1);
            int offset = _page * _rows.Length;
            int visible = _selling ? Mathf.Min(_rows.Length, _slots.Count - offset) : GroceryShop.Count;
            _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, visible - 1));
            _wallet.text = $"背包 {_bag.Used}/{_bag.Capacity}    金币 {_bag.Gold}";
            StyleTab(_buyTab, !_selling);
            StyleTab(_sellTab, _selling);
            _previous.interactable = !_waiting && _page > 0;
            _next.interactable = !_waiting && _page + 1 < pages;
            _pageLabel.text = $"{_page + 1} / {pages}";
            for (int i = 0; i < _rows.Length; i++)
            {
                bool show = i < visible;
                _rows[i].gameObject.SetActive(show);
                _names[i].enabled = _prices[i].enabled = show;
                if (!show)
                {
                    _icons[i].Release();
                    continue;
                }
                var stack = _selling ? _bag[_slots[offset + i]] : default;
                int id = _selling ? stack.ItemId : GroceryShop.ItemAt(i);
                var data = _config.Tables.TbItem.Get(id);
                int price = _selling ? data.SellPrice : GroceryShop.Price(_config, id);
                _names[i].text = !_selling ? data.Name : stack.IsEquipment ?
                    $"{data.Name}  #{stack.InstanceId}" : $"{data.Name}  × {stack.Count}";
                _prices[i].text = $"{price} 金币 / 件";
                _icons[i].Bind(data.Icon, null, Color.white);
                if (i == _selected) _skin.Focus(_rows[i]);
                else _skin.Panel(_rows[i]);
            }
            _tradeLabel.text = !_selling ? "购买" : _confirm ? "确认出售" : "出售";
            if (visible == 0)
            {
                _detailIcon.Release();
                _itemId = 0;
                _name.text = "暂无可出售物品";
                _description.text = "已穿戴装备和任务物品不参与出售。";
                _owned.text = _total.text = _quantity.text = "";
                _trade.interactable = _minus.interactable = _plus.interactable = _maximum.interactable = false;
                return;
            }
            _slot = _selling ? _slots[offset + _selected] : -1;
            var selected = _selling ? _bag[_slot] : default;
            _instance = selected.InstanceId;
            _itemId = _selling ? selected.ItemId : GroceryShop.ItemAt(_selected);
            var item = _config.Tables.TbItem.Get(_itemId);
            _detailIcon.Bind(item.Icon, null, Color.white);
            _name.text = _names[_selected].text;
            _description.text = item.Description;
            int owned = 0;
            for (int i = 0; i < _bag.Capacity; i++)
                if (_bag[i].ItemId == _itemId) owned += _bag[i].Count;
            _owned.text = _selling ? $"本格可售  {selected.Count} 件" : $"已拥有  {owned} 件";
            int unit = _selling ? item.SellPrice : GroceryShop.Price(_config, _itemId);
            int limit = _selling ? selected.Count : unit > 0 ? _bag.Gold / unit : 0;
            _limit = Mathf.Min(GroceryShop.MaxQuantity, limit);
            _count = Mathf.Clamp(_count, 1, Mathf.Max(1, _limit));
            _quantity.text = _count.ToString();
            long total = (long)unit * _count;
            long balance = _selling ? _bag.Gold + total : _bag.Gold - total;
            _total.text = _selling ? $"获得 {total} 金币    售后余额 {balance}" :
                balance < 0 ? $"合计 {total} 金币    余额不足" : $"合计 {total} 金币    剩余 {balance}";
            _trade.interactable = !_waiting && _limit > 0 && balance <= int.MaxValue;
            _minus.interactable = !_waiting && _count > 1;
            _plus.interactable = _maximum.interactable = !_waiting && _count < _limit;
        }

        private void Trade()
        {
            if (_waiting || !_player || !_player.QuestReady || _itemId == 0 || Time.unscaledTime < _nextTradeAt) return;
            if (_selling && !_confirm)
            {
                _confirm = true;
                _tradeLabel.text = "确认出售";
                _message.text = $"将出售 {_config.Tables.TbItem.Get(_itemId).Name} × {_count}，请确认。";
                _nextTradeAt = Time.unscaledTime + .3f;
                return;
            }
            _nextTradeAt = Time.unscaledTime + .35f;
            _confirm = false;
            _receipt = _selling ? $"出售成功，获得 {(long)GroceryShop.SellPrice(_config, _itemId) * _count} 金币。" :
                $"购买成功，{_name.text} × {_count} 已放入背包。";
            _waiting = _selling ? _player.RequestSale(_slot, _itemId, _instance, _count)
                : _player.RequestPurchase(_itemId, _count);
            _message.text = _waiting ? "正在确认交易…" : "暂时无法交易，请稍后再试。";
            Refresh();
        }

        private void LateUpdate()
        {
            if (!_player || !_player.QuestReady) { gameObject.SetActive(false); return; }
            if (!_waiting || _player.TradePending) return;
            _waiting = false;
            _message.text = _player.LastTrade switch
            {
                TradeResult.Success => _receipt,
                TradeResult.GoldLimit => "金币已达上限，未出售物品。",
                TradeResult.BagFull => "背包空间不足，未扣除金币。",
                TradeResult.NotEnoughGold => "金币不足。",
                TradeResult.Stale => "背包已更新，请核对数量后重新交易。",
                TradeResult.Unavailable => "请靠近东市杂货商再交易。",
                _ => "商品或数量无效。"
            };
            if (_player.LastTrade == TradeResult.Success) _count = 1;
            Refresh();
        }

        private T Element<T>(string name, float x, float y, float w, float h, Color color) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            var graphic = go.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        private Image Box(string name, float x, float y, float w, float h, Color color) =>
            Element<Image>(name, x, y, w, h, color);

        private Text Label(string value, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = Element<Text>("Label", x, y, w, h, color);
            text.font = _font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 14;
            text.alignment = align;
            text.text = value;
            return text;
        }

        private Button Control(string title, float x, float y, float width, UnityEngine.Events.UnityAction click)
        {
            var button = WindowButton.Bind(Box(title, x, y, width, 44, Brown).transform, click);
            _skin.Button(button.image);
            var caption = Label(title, 0, 0, width, 44, 20, Cream, TextAnchor.MiddleCenter);
            caption.rectTransform.SetParent(button.transform, false);
            return button;
        }
    }
}

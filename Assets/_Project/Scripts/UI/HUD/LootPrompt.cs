using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Loot;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class LootPrompt : MonoBehaviour
    {
        [SerializeField] private Text _fontSource;
        private Text _label;
        private IInventoryService _bag;
        private string _prompt;
        private float _resetAt;

        private void Awake()
        {
            var panel = new GameObject("LootPrompt", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.32f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(430, 52);
            var background = panel.GetComponent<Image>();
            background.color = new Color(0.09f, 0.07f, 0.05f, 0.9f);
            background.raycastTarget = false;
            _label = new GameObject("Item", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            _label.rectTransform.SetParent(rect, false);
            _label.rectTransform.anchorMin = Vector2.zero;
            _label.rectTransform.anchorMax = Vector2.one;
            _label.rectTransform.offsetMin = _label.rectTransform.offsetMax = Vector2.zero;
            _label.font = _fontSource.font;
            _label.fontSize = 23;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = new Color(1, 0.85f, 0.5f);
            _label.raycastTarget = false;
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (!Services.TryGet(out _bag)) return;
            _bag.NearbyLootChanged += Show;
            _bag.Completed += Report;
            Show(_bag.NearbyItemId, _bag.NearbyCount);
        }

        private void OnDisable()
        {
            if (_bag == null) return;
            _bag.NearbyLootChanged -= Show;
            _bag.Completed -= Report;
            Show(0, 0);
        }

        private void Show(int itemId, int count)
        {
            _resetAt = 0;
            var visible = itemId > 0 || itemId == DropRules.GoldId;
            _label.transform.parent.gameObject.SetActive(visible);
            _prompt = itemId == DropRules.GoldId ? $"[F / Y]  拾取   金币 × {count}" :
                visible && Services.Get<IConfigService>().TryGetItem(itemId, out var item)
                ? $"[F / Y]  拾取   {item.Name} × {count}" : null;
            _label.text = _prompt;
        }

        private void Report(BagResult result)
        {
            if (_prompt == null || (result != BagResult.PickupFull && result != BagResult.GoldLimit)) return;
            _label.text = result == BagResult.GoldLimit ? "金币已达上限" : "背包已满，物品仍在地上";
            _resetAt = Time.unscaledTime + 1.5f;
        }

        private void Update()
        {
            if (_resetAt <= 0 || Time.unscaledTime < _resetAt) return;
            _resetAt = 0;
            _label.text = _prompt;
        }
    }
}

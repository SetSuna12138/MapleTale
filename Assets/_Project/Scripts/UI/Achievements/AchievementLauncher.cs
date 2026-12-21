using System.Collections.Generic;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class AchievementLauncher : HudWindowLauncher
    {
        protected override string Address => "UI/CommonWindow";
        protected override string BadgeKey => RedDotKeys.Achievements;

        private static readonly Color Gold = new Color32(244, 197, 117, 255);
        private static readonly Color Cream = new Color32(248, 231, 201, 255);
        private static readonly Color Ink = new Color32(62, 37, 20, 255);
        private static readonly Color Green = new Color32(159, 213, 155, 255);

        private sealed class Row
        {
            internal int Id;
            internal Image Root, Medal, Fill;
            internal Text Name, Goal, Progress, Reward, Gold, Action;
            internal ItemIconView Icon;
            internal Button Claim;
        }

        private readonly Row[] _rows = new Row[4];
        private readonly List<int> _ids = new(), _filtered = new();
        private readonly List<int> _inProgress = new(), _claimed = new();
        private readonly List<string> _categories = new();
        private readonly Queue<int> _unlocks = new(30);
        private readonly List<Text> _tabs = new();
        private LocalPlayerAnchor _anchor;
        private Transform _target;
        private NetworkPlayerInventory _player;
        private HudWindowSkin _skin;
        private IConfigService _config;
        private IRedDotService _dots;
        private GameObject _panel;
        private Text _summary, _pageLabel, _message, _toastLabel;
        private Image _toast;
        private Font _font;
        private Button _previous, _next;
        private int _revision, _category, _page;
        private bool _visible, _ready, _pending;
        private float _hideAt;

        private void OnEnable()
        {
            _anchor = Services.Get<LocalPlayerAnchor>();
            _config = Services.Get<IConfigService>();
            _dots = Services.Get<IRedDotService>();
            _skin = GetComponent<HudWindowSkin>();
        }

        protected override void OnDisable()
        {
            Bind(null);
            _dots?.SetCount(BadgeKey, 0, "退出房间");
            ReleaseIcons();
            _visible = _ready = false;
            _panel = null;
            base.OnDisable();
        }

        private void Bind(Transform target)
        {
            if (!ReferenceEquals(_player, null)) _player.OnAchievementUnlocked -= QueueToast;
            _target = target;
            _player = target ? target.GetComponentInParent<NetworkPlayerInventory>() : null;
            if (_player) _player.OnAchievementUnlocked += QueueToast;
            _unlocks.Clear();
            if (_toast) _toast.gameObject.SetActive(false);
        }

        private void QueueToast(int id) => _unlocks.Enqueue(id);

        private void LateUpdate()
        {
            var target = _anchor.Target;
            bool changed = !ReferenceEquals(target, _target);
            if (changed) Bind(target);
            if (!_config.IsReady) return;
            bool ready = _player && _player.QuestReady;
            int revision = ready ? _player.AchievementRevision : 0;
            bool pending = ready && _player.AchievementPending;
            changed |= ready != _ready || revision != _revision || pending != _pending;
            _ready = ready;
            _revision = revision;
            _pending = pending;
            if (changed)
            {
                int count = 0;
                var entries = _config.Tables.TbAchievement.DataList;
                for (int i = 0; ready && i < entries.Count; ++i)
                {
                    int id = entries[i].Id;
                    if (_player.AchievementUnlocked(id) && !_player.AchievementClaimed(id)) count++;
                }
                _dots.SetCount(BadgeKey, count, "成就待领取");
            }

            bool visible = _panel && _panel.activeInHierarchy;
            if (visible && (changed || !_visible)) Render(ready);
            if (!visible && _visible) ReleaseIcons();
            _visible = visible;
            if (_toast && _toast.gameObject.activeSelf && Time.unscaledTime >= _hideAt)
                _toast.gameObject.SetActive(false);
            if (_unlocks.Count > 0 && (!_toast || !_toast.gameObject.activeSelf)) ShowToast();
        }

        private void ShowToast()
        {
            if (!_toast)
            {
                _font ??= GetComponentInChildren<Text>(true).font;
                _toast = Add<Image>(transform, "Achievement toast", 0, 126, 404, 68, Color.white);
                _toast.rectTransform.anchorMin = _toast.rectTransform.anchorMax = new Vector2(.5f, 1);
                _toast.rectTransform.pivot = new Vector2(.5f, 1);
                var canvas = _toast.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)UILayer.Toast * 100;
                _skin.Button(_toast);
                var medal = Add<Image>(_toast.transform, "Trophy", 18, 14, 40, 40, Gold);
                medal.sprite = _skin.Trophy;
                _toastLabel = Label(_toast.transform, "Unlock", 72, 18, 314, 21, Gold);
            }
            _toastLabel.text = "解锁成就    " + _config.Tables.TbAchievement.Get(_unlocks.Dequeue()).Name;
            _toast.transform.SetAsLastSibling();
            _toast.gameObject.SetActive(true);
            _hideAt = Time.unscaledTime + 2.6f;
        }

        protected override void AttachView(GameObject instance)
        {
            _panel = instance;
            var window = (RectTransform)instance.transform;
            window.sizeDelta = new Vector2(800, 648);
            _skin.Window(window, _skin.Trophy);
            var title = window.Find("Header/Title").GetComponent<Text>();
            title.text = "成就";
            _font = title.font;
            WindowButton.Bind(window.Find("Header/ClosePlaceholder"), () => instance.SetActive(false));

            var table = _config.Tables.TbAchievement;
            _ids.Clear();
            _categories.Clear();
            _tabs.Clear();
            _category = _page = 0;
            _categories.Add("全部");
            foreach (var entry in table.DataList) _ids.Add(entry.Id);
            _ids.Sort((a, b) => table.Get(a).Sort.CompareTo(table.Get(b).Sort));
            foreach (int id in _ids)
            {
                string category = table.Get(id).Category;
                if (!_categories.Contains(category)) _categories.Add(category);
            }

            var content = window.Find("Content");
            float step = 548f / _categories.Count;
            for (int i = 0; i < _categories.Count; ++i)
            {
                int index = i;
                var tab = Control(content, _categories[i], i * step, 0, step - 6, () =>
                {
                    _category = index;
                    _page = 0;
                    Render(_ready);
                });
                _tabs.Add(tab.GetComponentInChildren<Text>(true));
            }
            _summary = Label(content, "Summary", 550, 5, 194, 18, Gold, TextAnchor.MiddleRight);
            for (int i = 0; i < _rows.Length; i++) _rows[i] = BuildRow(content, i);
            _message = Label(content, "Receipt", 8, 474, 458, 18, Cream);
            _previous = Control(content, "上一页", 474, 469, 92, () => { _page--; Render(_ready); });
            _pageLabel = Label(content, "Page", 566, 474, 94, 18, Gold, TextAnchor.MiddleCenter);
            _next = Control(content, "下一页", 660, 469, 92, () => { _page++; Render(_ready); });
        }

        private Row BuildRow(Transform parent, int index)
        {
            var row = new Row { Root = Add<Image>(parent, "Achievement", 0, 54 + index * 104, 752, 98, Color.white) };
            _skin.Panel(row.Root);
            var root = row.Root.transform;
            row.Medal = Add<Image>(root, "Medal", 15, 25, 48, 48, Gold);
            row.Medal.sprite = _skin.Trophy;
            row.Name = Label(root, "Title", 77, 7, 210, 22, Gold);
            row.Goal = Label(root, "Goal", 77, 39, 328, 17, Cream);
            row.Progress = Label(root, "Progress", 286, 7, 119, 17, Cream, TextAnchor.MiddleRight);
            var track = Add<Image>(root, "Track", 77, 76, 328, 9, Color.white);
            _skin.Row(track);
            row.Fill = Add<Image>(track.transform, "Fill", 0, 0, 328, 9, Color.white);
            _skin.Active(row.Fill);
            row.Icon = new ItemIconView(Add<Image>(root, "Item", 420, 27, 44, 44, Color.white));
            row.Reward = Label(root, "Reward", 468, 16, 153, 17, Cream);
            row.Gold = Label(root, "Gold", 468, 49, 153, 17, Gold);
            row.Claim = Control(root, "领取", 628, 28, 106, () => Claim(row.Id));
            row.Action = row.Claim.GetComponentInChildren<Text>(true);
            return row;
        }

        private void Claim(int id)
        {
            if (!_player || !_player.QuestReady || _player.AchievementPending) return;
            _message.text = _player.RequestAchievementReward(id) ? "正在领取…" : "暂时无法领取，请稍后重试";
        }

        private void Render(bool ready) =>
            RenderContent(ready ? _player : null, ready && _player.AchievementPending, ready ? _player.AchievementMessage : "");

        private void RenderContent(IAchievementProgress state, bool pending, string message)
        {
            bool ready = state != null;
            var table = _config.Tables.TbAchievement;
            _filtered.Clear();
            _inProgress.Clear();
            _claimed.Clear();
            foreach (int id in _ids)
            {
                if (_category != 0 && table.Get(id).Category != _categories[_category]) continue;
                if (!ready || !state.AchievementUnlocked(id)) _inProgress.Add(id);
                else if (state.AchievementClaimed(id)) _claimed.Add(id);
                else _filtered.Add(id);
            }
            int done = _filtered.Count + _claimed.Count;
            _filtered.AddRange(_inProgress);
            _filtered.AddRange(_claimed);
            _summary.text = ready ? $"已达成   {done} / {_filtered.Count}" : "等待角色同步";
            _message.text = !ready ? "" : pending ? "正在领取…" : message;
            int pages = Mathf.Max(1, (_filtered.Count + _rows.Length - 1) / _rows.Length);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _pageLabel.text = $"{_page + 1} / {pages}";
            _previous.interactable = _page > 0;
            _next.interactable = _page + 1 < pages;
            for (int i = 0; i < _tabs.Count; ++i)
            {
                var bg = _tabs[i].transform.parent.GetComponent<Image>();
                if (i == _category) _skin.Active(bg);
                else _skin.Panel(bg);
                _tabs[i].color = i == _category ? Ink : Cream;
            }
            for (int i = 0; i < _rows.Length; ++i)
            {
                var row = _rows[i];
                int index = _page * _rows.Length + i;
                bool show = index < _filtered.Count;
                row.Root.gameObject.SetActive(show);
                if (!show) { row.Icon.Release(); continue; }
                int id = row.Id = _filtered[index];
                var entry = table.Get(id);
                bool unlocked = ready && state.AchievementUnlocked(id);
                bool claimed = ready && state.AchievementClaimed(id);
                int progress = unlocked ? entry.Required : ready ? state.AchievementProgress(id) : 0;
                row.Name.text = entry.Name;
                row.Goal.text = entry.Description;
                row.Progress.text = $"{progress} / {entry.Required}";
                row.Medal.color = unlocked ? Gold : new Color32(148, 122, 90, 255);
                row.Fill.rectTransform.sizeDelta = new Vector2(328 * Mathf.Clamp01((float)progress / entry.Required), 9);
                row.Fill.color = unlocked ? new Color(.56f, 1, .74f) : Color.white;
                if (entry.RewardItemId > 0 && _config.TryGetItem(entry.RewardItemId, out var item))
                {
                    row.Icon.Bind(item.Icon, null, Color.white);
                    row.Reward.text = $"{item.Name} × {entry.RewardCount}";
                }
                else
                {
                    row.Icon.Release();
                    row.Reward.text = "";
                }
                row.Gold.text = entry.GoldReward > 0 ? $"金币 × {entry.GoldReward}" : "";
                bool claimable = unlocked && !claimed;
                if (claimable) _skin.Active(row.Claim.image);
                else _skin.Row(row.Claim.image);
                row.Claim.interactable = claimable && !pending;
                row.Action.text = claimed ? "已领取" : unlocked ? "领取" : "未达成";
                row.Action.color = claimed ? Green : unlocked ? Ink : Cream;
            }
        }

        private void ReleaseIcons()
        {
            foreach (var row in _rows) row?.Icon.Release();
        }

        private Button Control(Transform parent, string title, float x, float y, float width,
            UnityEngine.Events.UnityAction click)
        {
            var image = Add<Image>(parent, title, x, y, width, 42, Color.white);
            _skin.Button(image);
            var button = WindowButton.Bind(image.transform, click);
            Label(image.transform, "Label", 0, 5, width, 18, Cream, TextAnchor.MiddleCenter).text = title;
            return button;
        }

        private Text Label(Transform parent, string name, float x, float y, float width, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = Add<Text>(parent, name, x, y, width, 32, color);
            label.font = _font;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = size;
            label.alignment = alignment;
            return label;
        }

        private static T Add<T>(Transform parent, string name, float x, float y, float width,
            float height, Color color) where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var graphic = child.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}

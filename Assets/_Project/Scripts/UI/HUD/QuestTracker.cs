using System.Collections.Generic;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Inventory;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // Bound to the existing HUD. Folding the list must not suspend map or nameplate updates.
    internal sealed class QuestTracker
    {
        private sealed class Row
        {
            internal Image Background, Accent;
            internal Text Name, Objective, Progress;
            internal int QuestId;
            internal RedDotGraphic Badge;
        }

        private readonly List<Row> _rows = new();
        private readonly Text[] _labels = new Text[3];
        private readonly Image[] _tabs = new Image[3];
        private readonly Dictionary<int, string> _marks = new();
        private readonly List<int> _visible = new(32);
        private readonly MinimapView _map;
        private readonly QuestDetails _details;
        private readonly Text _navigationLabel;
        private NetworkPlayerMotor _motor;
        private string _lastMessage;
        private float _hideAt;
        private readonly ScrollRect _scroll;
        private readonly RectTransform _template;
        private const float Step = 75;
        private readonly Color _gold = new(1, .81f, .43f);
        private readonly Sprite _activeTab, _plainTab, _focus, _normal, _talk, _kill, _collect;
        private Transform _anchor;
        private NetworkPlayerInventory _player;
        private ulong _states;
        private bool _ready;
        private int _filter, _tracked, _version, _detailId, _historyId;

        internal QuestTracker(RectTransform panel, MinimapView map, QuestDetails details)
        {
            _map = map;
            _details = details;
            var header = panel.Find("Header").GetComponent<Text>();
            _navigationLabel = Object.Instantiate(header, panel, false);
            header.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 68);
            header.raycastTarget = true;
            var titleButton = header.gameObject.AddComponent<Button>();
            ButtonSound.Attach(titleButton);
            titleButton.targetGraphic = header;
            titleButton.onClick.AddListener(ShowDetails);
            _navigationLabel.name = "Navigation status";
            var labelRect = _navigationLabel.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = Vector2.up;
            labelRect.sizeDelta = new Vector2(185, 46);
            labelRect.anchoredPosition = new Vector2(130, -4);
            _navigationLabel.alignment = TextAnchor.MiddleCenter;
            _navigationLabel.fontSize = 17;
            _navigationLabel.raycastTarget = false;
            _navigationLabel.text = "";
            _template = (RectTransform)panel.Find("Quest 1");
            var viewport = new GameObject("Quest viewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            viewport.anchorMin = viewport.anchorMax = viewport.pivot = Vector2.up;
            viewport.anchoredPosition = _template.anchoredPosition;
            viewport.sizeDelta = _template.sizeDelta + Vector2.up * (2 * Step);
            viewport.GetComponent<Image>().color = Color.clear;
            _scroll = viewport.GetComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 35;
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = content.anchorMax = content.pivot = Vector2.up;
            content.sizeDelta = viewport.sizeDelta;
            content.anchoredPosition = Vector2.zero;
            _scroll.content = content;
            _template.gameObject.SetActive(false);
            AddRow((RectTransform)panel.Find("Quest 2"));
            AddRow((RectTransform)panel.Find("Quest 3"));
            string[] names = { "当前", "进行中", "已完成" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                _labels[i] = panel.Find("Category " + i).GetComponent<Text>();
                _labels[i].text = names[i];
                _tabs[i] = panel.Find("Tab " + i).GetComponent<Image>();
                WindowButton.Bind(_tabs[i].transform, () => { _filter = index; ScrollTo(0); Draw(); });
            }
            // Capture the authored examples before recycling rows or changing tabs.
            _activeTab = _tabs[0].sprite;
            _plainTab = _tabs[1].sprite;
            _focus = _template.GetComponent<Image>().sprite;
            _normal = _rows[0].Background.sprite;
            _talk = _template.Find("Accent").GetComponent<Image>().sprite;
            _kill = _rows[0].Accent.sprite;
            _collect = _rows[1].Accent.sprite;
            Draw();
        }

        private void ShowDetails()
        {
            if (_detailId == 0 || !_player || !_player.QuestReady ||
                !Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut)) return;
            _details.Show(_detailId, _player);
        }

        private void SelectQuest(int id)
        {
            if (id == 0 || !_player || !_player.QuestReady ||
                !Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut)) return;
            if (QuestRules.Read(_player.QuestStates, id) == QuestStage.Rewarded)
            {
                _historyId = id;
                Draw();
                if (_details.IsOpen) ShowDetails();
                return;
            }
            _tracked = id;
            if (Services.TryGet<CharacterPreferences>(out var preferences)) preferences.Track(id);
            Draw();
            _details.Close();
            if (_motor) _motor.NavigateToQuest(id);
        }

        private void AddRow(RectTransform root)
        {
            root.SetParent(_scroll.content, false);
            root.anchoredPosition = Vector2.down * (Step * _rows.Count);
            var row = new Row
            {
                Badge = RedDotGraphic.Attach(root, null),
                Background = root.GetComponent<Image>(),
                Accent = root.Find("Accent").GetComponent<Image>(),
                Name = root.Find("Name").GetComponent<Text>(),
                Objective = root.Find("Objective").GetComponent<Text>(),
                Progress = root.Find("Progress").GetComponent<Text>()
            };
            _rows.Add(row);
            WindowButton.Bind(root, () => SelectQuest(row.QuestId));
        }

        private void ScrollTo(float y)
        {
            _scroll.StopMovement();
            float limit = Mathf.Max(0, _scroll.content.sizeDelta.y - ((RectTransform)_scroll.transform).sizeDelta.y);
            _scroll.content.anchoredPosition = Vector2.up * Mathf.Clamp(y, 0, limit);
        }

        internal string Mark(int npc) => _marks.TryGetValue(npc, out var mark) ? mark : null;

        internal void Refresh(Transform anchor)
        {
            bool changed = !ReferenceEquals(_anchor, anchor);
            if (changed)
            {
                _anchor = anchor;
                _player = anchor ? anchor.GetComponentInParent<NetworkPlayerInventory>() : null;
                _motor = _player ? _player.GetComponent<NetworkPlayerMotor>() : null;
                _lastMessage = null;
                _navigationLabel.text = "";
                _historyId = _tracked = _filter = 0;
                ScrollTo(0);
            }
            var message = _motor ? _motor.NavigationMessage : null;
            if (_lastMessage != message)
            {
                _lastMessage = message;
                _navigationLabel.text = message ?? "";
                _hideAt = Time.unscaledTime + 4;
            }
            if (_motor && !_motor.IsNavigating && Time.unscaledTime >= _hideAt && _navigationLabel.text.Length > 0)
                _navigationLabel.text = "";
            bool ready = _player && _player.QuestReady;
            ulong states = ready ? _player.QuestStates : 0;
            int version = ready ? _player.ObjectiveVersion : 0;
            if (!changed && ready == _ready && states == _states && version == _version) return;
            bool follow = false;
            ulong previous = _states;
            _version = version;
            bool previouslyReady = _ready;
            _ready = ready;
            _states = states;
            _details.Refresh(ready ? _player : null);
            _visible.Clear();
            _marks.Clear();
            if (ready)
            {
                if ((changed || !previouslyReady) && Services.TryGet<CharacterPreferences>(out var preferences))
                    _tracked = preferences.TrackedQuest;
                var tables = Services.Get<IConfigService>().Tables;
                foreach (var quest in tables.TbQuest.DataList)
                {
                    if (!QuestRules.Unlocked(states, quest.PreviousId)) continue;
                    var stage = QuestRules.Read(states, quest.Id);
                    if (!changed && stage == QuestStage.Active && QuestRules.Read(previous, quest.Id) == QuestStage.Available)
                    {
                        _tracked = quest.Id;
                        follow = true;
                        if (_filter == 2) _filter = 0;
                    }
                    if (!changed && stage == QuestStage.Available && !QuestRules.Unlocked(previous, quest.PreviousId) && !follow)
                    {
                        _tracked = quest.Id;
                        follow = true;
                        if (_filter == 2) _filter = 0;
                    }
                    int npc = Destination(quest, stage);
                    if (npc == 0) continue;
                    if (stage != QuestStage.Available || !_marks.ContainsKey(npc))
                        _marks[npc] = stage == QuestStage.Available ? "!" : "?";
                }
            }
            Draw(follow);
        }

        private bool InProgress(MapleConfig.DialogueConfig.Quest q, QuestStage stage) =>
            stage == QuestStage.Active && _player.Progress(q.Id) < q.Required;

        private int Destination(MapleConfig.DialogueConfig.Quest q, QuestStage stage) =>
            InProgress(q, stage) ? (q.Objective == "Talk" ? q.TargetId : 0) :
                QuestRules.Target(stage, q.AcceptNpc, q.SubmitNpc, q.RewardNpc);

        private void Draw(bool follow = false)
        {
            _visible.Clear();
            var tables = _ready ? Services.Get<IConfigService>().Tables : null;
            int best = 0, priority = 0;
            if (tables != null)
            {
                foreach (var quest in tables.TbQuest.DataList)
                {
                    if (!QuestRules.Unlocked(_states, quest.PreviousId)) continue;
                    var stage = QuestRules.Read(_states, quest.Id);
                    bool done = stage == QuestStage.Rewarded;
                    if (!done)
                    {
                        int rank = quest.Id == _tracked ? 4 : (int)stage + 1;
                        if (rank > priority) { priority = rank; best = quest.Id; }
                    }
                    if ((_filter == 0 && !done) || (_filter == 1 && !done && stage != QuestStage.Available) || (_filter == 2 && done))
                        _visible.Add(quest.Id);
                }
            }
            if (best != _tracked) _tracked = 0;
            int preferred = _filter == 2 ? _historyId : best;
            _detailId = _visible.Contains(preferred) ? preferred : _visible.Count > 0 ? _visible[0] : 0;
            int target = 0;
            Vector2? location = null;
            if (best != 0)
            {
                var q = tables.TbQuest.Get(best);
                target = Destination(q, QuestRules.Read(_states, best));
                if (target == 0) location = new Vector2(q.X, q.Z);
            }
            _map.SetQuests(_marks, target, location);
            int count = Mathf.Max(1, _visible.Count);
            while (_rows.Count < count) AddRow(Object.Instantiate(_template, _scroll.content, false));
            _scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, count * Step - 6);
            ScrollTo(follow ? _visible.IndexOf(best) * Step : _scroll.content.anchoredPosition.y);
            for (int i = 0; i < 3; i++)
            {
                _tabs[i].sprite = i == _filter ? _activeTab : _plainTab;
                _labels[i].color = i == _filter ? new Color(.18f, .11f, .06f) : Color.white;
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                int index = i;
                bool empty = _visible.Count == 0 && i == 0;
                row.Background.gameObject.SetActive(empty || index < _visible.Count);
                if (!row.Background.gameObject.activeSelf) continue;
                row.QuestId = empty ? 0 : _visible[index];
                row.Badge.Bind(empty ? null : Services.Get<IRedDotService>().Register(RedDotKeys.Quest(row.QuestId)));
                bool selected = !empty && row.QuestId == _detailId;
                row.Background.sprite = selected ? _focus : _normal;
                row.Name.color = selected ? _gold : Color.white;
                row.Accent.enabled = !empty;
                if (empty)
                {
                    row.Name.text = _ready ? "暂无符合条件的任务" : "等待角色进入";
                    row.Objective.text = row.Progress.text = "";
                    continue;
                }
                var q = tables.TbQuest.Get(row.QuestId);
                row.Accent.sprite = q.Objective switch
                {
                    "Kill" => _kill,
                    "Collect" => _collect,
                    _ => _talk
                };
                var stage = QuestRules.Read(_states, q.Id);
                int npc = QuestRules.Target(stage, q.AcceptNpc, q.SubmitNpc, q.RewardNpc);
                row.Name.text = q.Name;
                if (InProgress(q, stage))
                {
                    row.Progress.text = $"{_player.Progress(q.Id)} / {q.Required}";
                    row.Objective.text = QuestDetails.Goal(q);
                    continue;
                }
                row.Progress.text = stage switch
                {
                    QuestStage.Available => "可接取",
                    QuestStage.Active => "可提交",
                    QuestStage.Submitted => "可领奖",
                    _ => "已完成"
                };
                row.Objective.text = npc == 0 ? "已领取奖励" :
                    "找" + tables.TbNpc.Get(npc).Name + (stage == QuestStage.Available ? "接取任务" :
                    stage == QuestStage.Active ? "提交任务" : "领取奖励");
            }
        }
    }
}

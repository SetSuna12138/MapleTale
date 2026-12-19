using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Attributes;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Inventory;

namespace Game.UI
{
    public sealed class SessionRedDotProvider : IDisposable
    {
        private readonly IRedDotService _dots;
        private readonly IConfigService _config;
        private readonly CharacterStats _stats;
        private readonly QuestSnapshot _quests;
        private readonly IInventoryService _bag;
        private readonly Dictionary<int, string> _paths = new();
        private Dictionary<int, int> _previous = new(), _current = new();
        private bool _initialized;
        private int _level;
        private ulong _states;

        public SessionRedDotProvider(IRedDotService dots, IConfigService config,
            CharacterStats stats, QuestSnapshot quests, IInventoryService bag)
        {
            _dots = dots;
            _config = config;
            _stats = stats;
            _quests = quests;
            _bag = bag;
            stats.OnChanged += CheckLevel;
            quests.Changed += CheckQuests;
            bag.Model.OnChanged += CheckInventory;
            CheckLevel();
            CheckQuests(quests.States);
        }

        private void CheckLevel()
        {
            int next = _stats.IsBound ? _stats.Final.Level : 0;
            if (_level == next) return;
            if (next > _level && _level > 0)
                _dots.SetCount(RedDotKeys.Level, 1, $"角色升级至 Lv.{next}");
            else _dots.SetCount(RedDotKeys.Level, 0, "初始化角色");
            _level = next;
        }

        public void ViewStats() => _dots.SetCount(RedDotKeys.Level, 0, "已查看角色属性");

        private void CheckQuests(ulong states)
        {
            using (_dots.Batch())
            {
                foreach (var q in _config.Tables.TbQuest.DataList)
                {
                    var stage = QuestRules.Read(states, q.Id);
                    if (stage == QuestRules.Read(_states, q.Id)) continue;
                    bool ready = stage == QuestStage.Submitted;
                    _dots.SetCount(RedDotKeys.Quest(q.Id), ready ? 1 : 0,
                        q.Name + (ready ? " · 奖励待领取" : " · 无待领取奖励"));
                }
            }
            _states = states;
        }

        private static int Key(ItemStack item) => item.IsEquipment ? -item.InstanceId : item.ItemId;

        public RedDotNode ItemNode(ItemStack item) =>
            _paths.TryGetValue(Key(item), out var path) ? _dots.Find(path) : null;

        public void ViewItem(ItemStack item)
        {
            if (_paths.TryGetValue(Key(item), out var path))
                _dots.SetCount(path, 0, "已查看物品");
        }

        private void CheckInventory()
        {
            // Positive keys aggregate stacks, negative keys identify equipment across moves.
            _current.Clear();
            using (_dots.Batch())
            {
                for (int i = 0; i < _bag.Model.Capacity; i++)
                {
                    var item = _bag.Model[i];
                    if (item.Count == 0) continue;
                    int key = Key(item);
                    _current.TryGetValue(key, out int total);
                    _current[key] = total + item.Count;
                    if (!_paths.ContainsKey(key))
                    {
                        int type = _config.Tables.TbItem.Get(item.ItemId).TypeId;
                        string path = RedDotKeys.Item(type, item.ItemId, item.InstanceId);
                        _paths.Add(key, path);
                        _dots.Register(path);
                    }
                }
                for (int i = 0; i < InventoryService.SlotCount; i++)
                {
                    var gear = _bag.EquippedItem(i);
                    if (!gear.IsEquipment) continue;
                    int key = Key(gear);
                    _current[key] = 1;
                    if (_paths.TryGetValue(key, out var path)) _dots.SetCount(path, 0, "已装备");
                }
                if (_initialized)
                {
                    foreach (var pair in _current)
                    {
                        _previous.TryGetValue(pair.Key, out int before);
                        if (pair.Value > before && _paths.TryGetValue(pair.Key, out var path))
                            _dots.SetCount(path, 1, $"新增物品 ×{pair.Value - before}");
                    }
                    foreach (int key in _previous.Keys)
                        if (!_current.ContainsKey(key) && _paths.TryGetValue(key, out var path))
                        {
                            _dots.Remove(path);
                            _paths.Remove(key);
                        }
                }
                (_previous, _current) = (_current, _previous);
                _initialized = true;
            }
        }

        public void Dispose()
        {
            _stats.OnChanged -= CheckLevel;
            _quests.Changed -= CheckQuests;
            _bag.Model.OnChanged -= CheckInventory;
            using (_dots.Batch())
            {
                foreach (string path in _paths.Values) _dots.Remove(path);
                foreach (var q in _config.Tables.TbQuest.DataList)
                    _dots.SetCount(RedDotKeys.Quest(q.Id), 0, "退出房间");
                _dots.SetCount(RedDotKeys.Level, 0, "退出房间");
            }
        }
    }
}

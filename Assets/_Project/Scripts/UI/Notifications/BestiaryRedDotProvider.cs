using System;
using System.Collections.Generic;
using Game.Core;
using Game.Gameplay.Combat;

namespace Game.UI
{
    public sealed class BestiaryRedDotProvider : IDisposable
    {
        private readonly BestiaryProgress _journal;
        private readonly IRedDotService _dots;
        private readonly Dictionary<int, string> _paths = new();

        public BestiaryRedDotProvider(IRedDotService dots, BestiaryProgress journal)
        {
            _dots = dots;
            _journal = journal;
            using (dots.Batch())
                foreach (var entry in MonsterCatalog.Entries)
                {
                    if (entry.EnemyId <= 0) continue;
                    _paths.Add(entry.EnemyId, RedDotKeys.Species(entry.EnemyId, entry.Boss));
                    Update(entry.EnemyId, journal.IsUnread(entry.EnemyId));
                }
            journal.UnreadChanged += Update;
            journal.OnCharacterChanged += Refresh;
        }

        private void Refresh()
        {
            using (_dots.Batch())
                foreach (int id in _paths.Keys) Update(id, _journal.IsUnread(id));
        }

        private void Update(int id, bool unread)
        {
            if (_paths.TryGetValue(id, out string key))
                _dots.SetCount(key, unread ? 1 : 0, unread ? "解锁图鉴信息" : "已查看图鉴");
        }

        public void Dispose()
        {
            _journal.UnreadChanged -= Update;
            _journal.OnCharacterChanged -= Refresh;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Gameplay.Combat
{
    public enum Discovery { Unknown, Seen, Defeated }

    // Stable enemy IDs survive catalogue reordering. Cosmetic progress never grants gameplay rewards.
    public sealed class BestiaryProgress
    {
        private readonly Dictionary<int, Discovery> _known = new();
        private readonly Func<int, int> _read;
        private readonly Action<int, int> _write;
        private readonly Dictionary<int, Discovery> _viewed = new();
        private readonly Func<int, int> _readViewed;
        private readonly Action<int, int> _writeViewed;
        public event Action<int> Changed;
        public event Action<int, bool> UnreadChanged;
        public event Action OnCharacterChanged;
        private bool _active = true;

        internal void SwitchCharacter(Inventory.SqliteConnection db, string owner = null)
        {
            _active = false;
            _known.Clear();
            _viewed.Clear();
            if (db != null)
            {
                db.Query("SELECT enemy,stage,viewed FROM CharacterBestiary WHERE owner=?", row =>
                {
                    int id = checked((int)Inventory.SqliteConnection.Number(row, 0));
                    _known[id] = (Discovery)Inventory.SqliteConnection.Number(row, 1);
                    _viewed[id] = (Discovery)Inventory.SqliteConnection.Number(row, 2);
                }, owner);
                _active = true;
            }
            OnCharacterChanged?.Invoke();
        }

        public BestiaryProgress(Func<int, int> read, Action<int, int> write,
            Func<int, int> readViewed = null, Action<int, int> writeViewed = null)
        {
            _read = read;
            _write = write;
            _readViewed = readViewed;
            _writeViewed = writeViewed;
        }

        public Discovery Get(int id)
        {
            if (!_active || id <= 0) return Discovery.Unknown;
            if (_known.TryGetValue(id, out var value)) return value;
            int saved = _read(id);
            value = saved is 1 or 2 ? (Discovery)saved : Discovery.Unknown;
            _known.Add(id, value);
            return value;
        }

        public bool IsUnread(int id)
        {
            var stage = Get(id);
            if (stage == Discovery.Unknown) return false;
            if (!_viewed.TryGetValue(id, out var viewed))
            {
                int saved = _readViewed?.Invoke(id) ?? 0;
                viewed = saved is 1 or 2 ? (Discovery)saved : Discovery.Unknown;
                _viewed.Add(id, viewed);
            }
            return stage > viewed;
        }

        public void MarkViewed(int id, Discovery displayed)
        {
            // A late preview must never acknowledge a newer discovery.
            if (displayed != Get(id) || !IsUnread(id)) return;
            _viewed[id] = displayed;
            _writeViewed?.Invoke(id, (int)displayed);
            UnreadChanged?.Invoke(id, false);
        }

        internal void Record(int id, Discovery stage)
        {
            if (!_active || id <= 0 || stage <= Get(id)) return;
            bool wasUnread = IsUnread(id);
            _known[id] = stage;
            _write(id, (int)stage);
            if (!wasUnread && IsUnread(id)) UnreadChanged?.Invoke(id, true);
            Changed?.Invoke(id);
        }
    }
}

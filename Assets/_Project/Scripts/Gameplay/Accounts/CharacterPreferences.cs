using System.IO;
using Newtonsoft.Json;

namespace Game.Gameplay.Inventory
{
    // 只存本机角色的操作偏好，不保存物品数量或任务完成状态。
    public sealed class CharacterPreferences
    {
        private readonly string _path;
        private string _owner;
        private int[] _slots;
        public int TrackedQuest { get; private set; }

        internal CharacterPreferences(string path) => _path = path;

        internal void Clear()
        {
            _owner = null;
            _slots = null;
            TrackedQuest = 0;
        }

        internal void Load(SqliteConnection db, string owner)
        {
            Clear();
            _owner = owner;
            db.Query("SELECT slots,tracked FROM CharacterPreferences WHERE owner=?", row =>
            {
                TrackedQuest = (int)SqliteConnection.Number(row, 1);
                try
                {
                    var slots = JsonConvert.DeserializeObject<int[]>(SqliteConnection.Text(row, 0));
                    if (slots?.Length == QuickSlots.Size) _slots = slots;
                }
                catch (JsonException) { /* 损坏的偏好回退到默认快捷栏。 */ }
            }, owner);
        }

        public int[] ReadSlots() => (int[])_slots?.Clone();

        public void SaveSlots(int[] slots)
        {
            if (_owner == null || slots?.Length != QuickSlots.Size) return;
            _slots = (int[])slots.Clone();
            Write("INSERT INTO CharacterPreferences(owner,slots) VALUES(?,?) ON CONFLICT(owner) DO UPDATE SET slots=excluded.slots",
                JsonConvert.SerializeObject(_slots));
        }

        public void Track(int id)
        {
            if (_owner == null || id < 0 || id > 32) return;
            TrackedQuest = id;
            Write("INSERT INTO CharacterPreferences(owner,tracked) VALUES(?,?) ON CONFLICT(owner) DO UPDATE SET tracked=excluded.tracked", id);
        }

        private void Write(string sql, object value)
        {
            try
            {
                using var db = SaveDatabase.Open(_path);
                db.Execute(sql, _owner, value);
            }
            catch (IOException ex)
            {
                Game.Foundation.Log.Error($"[Save] 角色偏好写入失败。{ex.Message}");
            }
        }
    }
}

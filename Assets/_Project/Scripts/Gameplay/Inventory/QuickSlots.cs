using Game.Core.Config;

namespace Game.Gameplay.Inventory
{
    // Bind item IDs only. Resolve a stack from the current snapshot on each use.
    public sealed class QuickSlots
    {
        public const int Size = 9;
        private readonly int[] _items = new int[Size];
        private readonly IConfigService _config;
        private readonly IInventoryService _bag;
        private readonly CharacterPreferences _preferences;
        public int this[int index] => _items[index];

        public QuickSlots(IConfigService config, IInventoryService bag, CharacterPreferences preferences = null)
        {
            _config = config;
            _bag = bag;
            _preferences = preferences;
            var saved = preferences?.ReadSlots();
            if (saved != null)
            {
                for (int i = 0; i < Size; i++)
                {
                    int id = saved[i];
                    if (id > 0 && config.TryGetItem(id, out var row) && row.TypeId == 2 &&
                        System.Array.IndexOf(_items, id) < 0) _items[i] = id;
                }
                return;
            }
            int index = 0;
            foreach (var item in config.Tables.TbItem.DataList)
            {
                if (item.TypeId != 2 || item.StarterCount <= 0) continue;
                _items[index++] = item.Id;
                if (index == Size) break;
            }
        }

        public bool Toggle(int index, int itemId)
        {
            if ((uint)index >= Size || !_config.TryGetItem(itemId, out var item) || item.TypeId != 2)
                return false;
            int previous = System.Array.IndexOf(_items, itemId);
            if (previous >= 0) _items[previous] = 0;
            if (previous != index) _items[index] = itemId;
            _preferences?.SaveSlots(_items);
            return true;
        }

        public long Count(int index)
        {
            long total = 0;
            var model = _bag.Model;
            for (int i = 0; i < model.Capacity; i++)
                if (model[i].ItemId == _items[index]) total += model[i].Count;
            return total;
        }

        public int FindStack(int index)
        {
            if ((uint)index >= Size || _items[index] == 0) return -1;
            var model = _bag.Model;
            for (int i = 0; i < model.Capacity; i++)
                if (model[i].ItemId == _items[index] && model[i].Count > 0) return i;
            return -1;
        }
    }
}

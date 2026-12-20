using System;

namespace Game.Gameplay.Inventory
{
    public sealed class InventoryModel
    {
        private readonly ItemStack[] _slots;
        public int Gold { get; internal set; }
        public int Capacity => _slots.Length;
        public int Used { get; private set; }
        public ItemStack this[int index] => _slots[index];
        public event Action OnChanged;

        internal InventoryModel(int capacity) => _slots = new ItemStack[capacity];

        internal void Set(int index, ItemStack value)
        {
            if (_slots[index].Count == 0 && value.Count > 0)
                Used++;
            if (_slots[index].Count > 0 && value.Count == 0)
                Used--;
            _slots[index] = value;
        }

        internal void Notify() => OnChanged?.Invoke();
    }
}

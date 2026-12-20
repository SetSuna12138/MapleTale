using System;
using System.Collections.Generic;
using Game.Core.Config;

namespace Game.Gameplay.Inventory
{
    public sealed partial class InventoryService : IInventoryService, IComparer<ItemStack>
    {
        // Shared by all players in this host process. Allocate only after capacity validation.
        private static long _lastInstanceId;
        private readonly IConfigService _config;
        private readonly ItemStack[] _sorted;
        public InventoryModel Model { get; }

        public InventoryService(IConfigService config, int startingGold = 0)
        {
            _config = config;
            Model = new InventoryModel(config.Tables.TbInventory.Get(1).InitialCapacity);
            Model.Gold = Math.Max(0, startingGold);
            _sorted = new ItemStack[Model.Capacity];
        }

        // 先确认容量，失败不写入任何格子。
        public bool TryAdd(int itemId, int count)
        {
            if (!TryAddCore(itemId, count)) return false;
            Model.Notify();
            return true;
        }

        private bool TryAddCore(int itemId, int count)
        {
            if (count <= 0 || !_config.TryGetItem(itemId, out var item) || item.MaxStack <= 0)
                return false;
            long free = (long)(Model.Capacity - Model.Used) * item.MaxStack;
            for (int i = 0; i < Model.Capacity && free < count; i++)
                if (Model[i].Count > 0 && Model[i].ItemId == itemId)
                    free += item.MaxStack - Model[i].Count;
            if (free < count)
                return false;

            if (item.TypeId == 1)
            {
                if (item.MaxStack != 1) return false;
                long last = System.Threading.Interlocked.Add(ref _lastInstanceId, count);
                if (last > int.MaxValue) return false;
                int next = (int)(last - count);
                for (int i = 0; i < Model.Capacity && next < last; i++)
                    if (Model[i].Count == 0)
                        Model.Set(i, ItemStack.Equipment(itemId, ++next));
                return true;
            }

            for (int pass = 0; pass < 2 && count > 0; pass++)
            {
                for (int i = 0; i < Model.Capacity && count > 0; i++)
                {
                    var slot = Model[i];
                    if (pass == 0 ? slot.Count == 0 || slot.ItemId != itemId : slot.Count != 0)
                        continue;
                    int added = Math.Min(count, item.MaxStack - slot.Count);
                    Model.Set(i, new ItemStack(itemId, slot.Count + added));
                    count -= added;
                }
            }
            return true;
        }

        public bool TryRemove(int itemId, int count)
        {
            // Generic removal by template would silently pick an arbitrary equipment instance.
            if (count <= 0 || !_config.TryGetItem(itemId, out var item) || item.TypeId == 1)
                return false;
            long available = 0;
            for (int i = 0; i < Model.Capacity; i++)
                if (Model[i].ItemId == itemId)
                    available += Model[i].Count;
            if (available < count)
                return false;

            for (int i = Model.Capacity - 1; i >= 0 && count > 0; i--)
            {
                var slot = Model[i];
                if (slot.ItemId != itemId)
                    continue;
                int removed = Math.Min(slot.Count, count);
                Reduce(i, removed);
                count -= removed;
            }
            Model.Notify();
            return true;
        }

        public bool TryDiscard(int slot, int expectedItemId, int count, int expectedInstanceId = 0)
        {
            if ((uint)slot >= (uint)Model.Capacity || count <= 0 ||
                Model[slot].ItemId != expectedItemId || Model[slot].InstanceId != expectedInstanceId || Model[slot].Count < count)
                return false;
            Reduce(slot, count);
            Model.Notify();
            return true;
        }

        private void Reduce(int index, int count)
        {
            var slot = Model[index];
            Model.Set(index, slot.Count == count ? default : new ItemStack(slot.ItemId, slot.Count - count));
        }

        public void Sort()
        {
            int length = 0;
            for (int i = 0; i < Model.Capacity; i++)
                if (Model[i].Count > 0)
                    _sorted[length++] = Model[i];
            Array.Sort(_sorted, 0, length, this);
            int write = 0;
            for (int i = 0; i < length; i++)
            {
                var slot = _sorted[i];
                if (!slot.IsEquipment && write > 0 && Model[write - 1].ItemId == slot.ItemId)
                {
                    var previous = Model[write - 1];
                    int max = _config.Tables.TbItem.Get(slot.ItemId).MaxStack;
                    int merge = Math.Min(max - previous.Count, slot.Count);
                    Model.Set(write - 1, new ItemStack(slot.ItemId, previous.Count + merge));
                    if (merge == slot.Count)
                        continue;
                    slot = new ItemStack(slot.ItemId, slot.Count - merge);
                }
                Model.Set(write++, slot);
            }
            while (write < Model.Capacity)
                Model.Set(write++, default);
            Model.Notify();
        }

        int IComparer<ItemStack>.Compare(ItemStack a, ItemStack b)
        {
            var x = _config.Tables.TbItem.Get(a.ItemId);
            var y = _config.Tables.TbItem.Get(b.ItemId);
            int order = x.TypeId_Ref.Sort.CompareTo(y.TypeId_Ref.Sort);
            if (order == 0)
                order = y.QualityId_Ref.Sort.CompareTo(x.QualityId_Ref.Sort);
            if (order == 0) order = a.ItemId.CompareTo(b.ItemId);
            return order != 0 ? order : a.InstanceId.CompareTo(b.InstanceId);
        }
    }
}

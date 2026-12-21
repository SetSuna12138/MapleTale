using System;
using System.Collections.Generic;
using Game.Gameplay.Attributes;

namespace Game.Gameplay.Inventory
{
    public sealed partial class InventoryService
    {
        public void Capture(PlayerData data)
        {
            data.Gold = Model.Gold;
            if (data.Slots?.Length != Model.Capacity) data.Slots = new long[Model.Capacity];
            if (data.Equipment?.Length != SlotCount) data.Equipment = new long[SlotCount];
            for (int i = 0; i < Model.Capacity; i++) data.Slots[i] = Model[i].Pack();
            for (int i = 0; i < SlotCount; i++) data.Equipment[i] = _gear[i].Pack();
        }

        // Validate both containers before changing the authoritative bag.
        public bool Restore(PlayerData data, CharacterAttributes stats)
        {
            if (data.Gold < 0 || data.Slots == null || data.Slots.Length > Model.Capacity ||
                data.Equipment?.Length != SlotCount || data.Level < stats.Current.Level ||
                data.Experience < 0 || data.Experience >= ProgressionRules.NextLevelExp(data.Level))
                return false;

            var ids = new HashSet<int>();
            var modifiers = new StatModifier[SlotCount][];
            bool Valid(long packed, int slot)
            {
                if (packed == 0) return true;
                if (packed < 0 || unchecked((int)packed) == int.MinValue) return false;
                var stack = ItemStack.Unpack(packed);
                if (!_config.TryGetItem(stack.ItemId, out var item) || stack.Count < 1 ||
                    stack.Count > item.MaxStack || stack.IsEquipment != (item.TypeId == 1)) return false;
                if (stack.IsEquipment && (!ids.Add(stack.InstanceId) || stack.InstanceId == int.MaxValue))
                    return false;
                if (slot < 0) return true;
                var gear = _config.Tables.TbEquipment.GetOrDefault(stack.ItemId);
                return stack.IsEquipment && gear is not null && gear.Slot == slot + 1 &&
                    CheckRequirements(gear, data.Level, stats.Job) == BagResult.Success &&
                    EquipmentRules.TryBuildModifiers(_config.Bonuses(stack.ItemId), out modifiers[slot]);
            }

            foreach (long packed in data.Slots) if (!Valid(packed, -1)) return false;
            for (int i = 0; i < SlotCount; i++) if (!Valid(data.Equipment[i], i)) return false;

            foreach (int id in ids) _lastInstanceId = Math.Max(_lastInstanceId, id);
            Model.Gold = data.Gold;
            for (int i = 0; i < Model.Capacity; i++)
                Model.Set(i, i < data.Slots.Length ? ItemStack.Unpack(data.Slots[i]) : default);
            stats.AdvanceTo(data.Level);
            for (int i = 0; i < SlotCount; i++)
            {
                _gear[i] = ItemStack.Unpack(data.Equipment[i]);
                if (_gear[i].IsEquipment) stats.Replace(ModifierSource.Equipment, i, modifiers[i]);
                else stats.Remove(ModifierSource.Equipment, i);
            }
            return true;
        }
    }
}

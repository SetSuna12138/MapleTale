using System;
using Game.Gameplay.Attributes;

namespace Game.Gameplay.Inventory
{
    public enum BagAction { Use, Unequip, Discard, Sort }
    public enum BagResult { Success, Invalid, Full, AtCap, Unavailable, Stale, LevelTooLow, WrongJob, PickupFull, GoldLimit }

    public sealed partial class InventoryService
    {
        public const int SlotCount = 6;
        private readonly ItemStack[] _gear = new ItemStack[SlotCount];
        public ItemStack EquippedItem(int slot) => _gear[slot];
        public event Action<int, int> NearbyLootChanged;
        public int NearbyItemId { get; private set; }
        public int NearbyCount { get; private set; }
        internal void ShowNearbyLoot(int itemId, int count)
        {
            NearbyItemId = itemId;
            NearbyCount = count;
            NearbyLootChanged?.Invoke(itemId, count);
        }
        public event Action<BagResult> Completed;
        internal Action<BagAction, int, int, int> Send;

        public void Request(BagAction action, int slot = 0, int itemId = 0, int instanceId = 0)
        {
            if (Send == null) Completed?.Invoke(BagResult.Unavailable);
            else Send(action, slot, itemId, instanceId);
        }

        internal void Receive(Func<int, long> read, BagResult result)
        {
            for (int i = 0; i < Model.Capacity; i++)
                Model.Set(i, ItemStack.Unpack(read(i)));
            for (int i = 0; i < SlotCount; i++)
                _gear[i] = ItemStack.Unpack(read(Model.Capacity + i));
            Model.Notify();
            Completed?.Invoke(result);
        }

#if UNITY_EDITOR
        public Action TestLevelUp { get; internal set; }
        public Action FillTestBag { get; internal set; }
#endif

        public static BagResult CheckRequirements(MapleConfig.InventoryConfig.Equipment gear, int level, string job) =>
            EquipmentRules.CheckRequirements(gear, level, job);

        internal void Seed()
        {
            foreach (var item in _config.Tables.TbItem.DataList)
                if (item.StarterCount > 0 && !TryAdd(item.Id, item.StarterCount))
                    throw new InvalidOperationException("Starter inventory exceeds capacity.");
        }

        // Called only on the authoritative bag. Equipment is not counted in bag capacity.
        public BagResult Apply(BagAction action, int slot, int itemId, CharacterAttributes stats,
            ref int hp, ref int mp, int instanceId)
        {
            if (hp <= 0) return BagResult.Unavailable;
            if (action == BagAction.Sort)
            {
                Sort();
                return BagResult.Success;
            }
            if (action == BagAction.Unequip)
            {
                if ((uint)slot >= SlotCount || itemId <= 0 || _gear[slot].ItemId != itemId ||
                    _gear[slot].InstanceId != instanceId)
                    return BagResult.Stale;
                int free = 0;
                while (free < Model.Capacity && Model[free].Count != 0) free++;
                if (free == Model.Capacity) return BagResult.Full;
                stats.Remove(ModifierSource.Equipment, slot);
                Model.Set(free, _gear[slot]);
                _gear[slot] = default;
            }
            else
            {
                if ((uint)slot >= (uint)Model.Capacity || Model[slot].ItemId != itemId ||
                    Model[slot].InstanceId != instanceId || Model[slot].Count <= 0 || !_config.TryGetItem(itemId, out var item))
                    return BagResult.Stale;
                if (action == BagAction.Discard)
                    return TryDiscard(slot, itemId, 1, instanceId) ? BagResult.Success : BagResult.Stale;
                if (action != BagAction.Use) return BagResult.Invalid;

                if (item.TypeId == 1)
                {
                    var gear = _config.Tables.TbEquipment.Get(itemId);
                    var check = CheckRequirements(gear, stats.Current.Level, stats.Job);
                    if (check != BagResult.Success) return check;
                    int position = gear.Slot - 1;
                    var rows = _config.Bonuses(itemId);
                    if (instanceId <= 0 || (uint)position >= SlotCount || Model[slot].Count != 1 || rows.Count == 0)
                        return BagResult.Invalid;
                    if (!EquipmentRules.TryBuildModifiers(rows, out var modifiers))
                        return BagResult.Invalid;
                    stats.Replace(ModifierSource.Equipment, position, modifiers);
                    var old = _gear[position];
                    _gear[position] = Model[slot];
                    Model.Set(slot, old);
                }
                else
                {
                    var effect = item.EffectId_Ref;
                    if (item.TypeId != 2 || effect.Amount <= 0) return BagResult.Invalid;
                    if (effect.Kind == "HealHP")
                    {
                        if (hp >= stats.Current.MaxHp) return BagResult.AtCap;
                        hp += Math.Min(effect.Amount, stats.Current.MaxHp - hp);
                    }
                    else if (effect.Kind == "HealMP")
                    {
                        if (mp >= stats.Current.MaxMp) return BagResult.AtCap;
                        mp += Math.Min(effect.Amount, stats.Current.MaxMp - mp);
                    }
                    else return BagResult.Invalid;
                    Reduce(slot, 1);
                }
            }
            hp = stats.Current.ClampHp(hp);
            mp = stats.Current.ClampMp(mp);
            Model.Notify();
            return BagResult.Success;
        }
    }
}

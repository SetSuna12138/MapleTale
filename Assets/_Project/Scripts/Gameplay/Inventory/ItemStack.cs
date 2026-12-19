namespace Game.Gameplay.Inventory
{
    public readonly struct ItemStack
    {
        public readonly int ItemId;
        public readonly int Count;

        // Zero is reserved for empty slots and stackable/non-equipment items.
        public readonly int InstanceId;
        public bool IsEquipment => InstanceId != 0;

        public ItemStack(int itemId, int count) : this(itemId, count, 0) { }

        private ItemStack(int itemId, int count, int instanceId)
        {
            ItemId = itemId;
            Count = count;
            InstanceId = instanceId;
        }

        internal static ItemStack Equipment(int itemId, int instanceId)
        {
            if (itemId <= 0 || instanceId <= 0) throw new System.ArgumentOutOfRangeException();
            return new ItemStack(itemId, 1, instanceId);
        }

        // Upper 32 bits identify the template. A negative lower word identifies one equipment instance.
        public long Pack() => ((long)ItemId << 32) | unchecked((uint)(IsEquipment ? -InstanceId : Count));

        public static ItemStack Unpack(long packed)
        {
            int item = (int)(packed >> 32);
            int value = unchecked((int)packed);
            return value < 0 ? Equipment(item, -value) : new ItemStack(item, value);
        }
    }
}

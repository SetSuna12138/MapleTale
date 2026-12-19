using Game.Gameplay.Inventory;

namespace Game.Gameplay.Loot
{
    public static class DropRules
    {
        public const int Capacity = 24;
        public const int Scale = 10000;
        public const float RangeSquared = 4f;

        public static bool Rolls(int chance, int roll) =>
            (uint)roll < Scale && roll < chance;

        public static BagResult Collect(InventoryService bag, ref int token, int requested,
            int itemId, int count, bool expired, float distanceSquared)
        {
            if (!CanClaim(token, requested, expired, distanceSquared)) return BagResult.Stale;
            if (!bag.TryAdd(itemId, count)) return BagResult.PickupFull;
            token = 0;
            return BagResult.Success;
        }

        public static bool CanClaim(int token, int requested, bool expired, float distanceSquared) =>
            token != 0 && token == requested && !expired && distanceSquared <= RangeSquared;
    }
}

namespace Game.Gameplay.Inventory
{
    // Local view: read snapshots and send commands. Only the authoritative bag mutates items.
    public interface IInventoryService
    {
        ItemStack EquippedItem(int slot);
        void Request(BagAction action, int slot = 0, int itemId = 0, int instanceId = 0);
        event System.Action<BagResult> Completed;
        int NearbyItemId { get; }
        int NearbyCount { get; }
        event System.Action<int, int> NearbyLootChanged;
        InventoryModel Model { get; }
    }
}

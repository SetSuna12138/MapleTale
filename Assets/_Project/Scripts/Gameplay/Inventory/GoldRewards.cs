namespace Game.Gameplay.Inventory
{
    public sealed partial class InventoryService
    {
        public bool TryCreditGold(int amount)
        {
            if (amount <= 0 || amount > int.MaxValue - Model.Gold) return false;
            Model.Gold += amount;
            Model.Notify();
            return true;
        }

        public bool TryGrantReward(int itemId, int count, int gold)
        {
            if (gold < 0 || gold > int.MaxValue - Model.Gold || !TryAddCore(itemId, count)) return false;
            Model.Gold += gold;
            Model.Notify();
            return true;
        }
    }
}

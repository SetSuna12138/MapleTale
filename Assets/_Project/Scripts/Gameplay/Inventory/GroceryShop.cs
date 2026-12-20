using Game.Core.Config;

namespace Game.Gameplay.Inventory
{
    public enum TradeAction { Buy, Sell }
    public enum TradeResult { None, Success, Invalid, Unavailable, NotEnoughGold, BagFull, Stale, GoldLimit }

    public static class GroceryShop
    {
        public const int MerchantId = 1002;
        public const int StartingGold = 300;
        public const int MaxQuantity = 99;
        private static readonly int[] Stock = { 10001, 10002, 30002 };
        public static int Count => Stock.Length;
        public static int ItemAt(int index) => Stock[index];

        // None means an out-of-order or duplicate request. Do not overwrite its original receipt.
        public static TradeResult Process(InventoryService bag, int lastReply, int request,
            int currentVersion, int expectedVersion, bool canTrade, int itemId, int quantity,
            TradeAction action = TradeAction.Buy, int slot = -1, int instanceId = 0)
        {
            if (request != unchecked(lastReply + 1)) return TradeResult.None;
            if (!canTrade || bag == null) return TradeResult.Unavailable;
            if (currentVersion != expectedVersion) return TradeResult.Stale;
            return action switch
            {
                TradeAction.Buy => bag.Purchase(itemId, quantity),
                TradeAction.Sell => bag.Sell(slot, itemId, instanceId, quantity),
                _ => TradeResult.Invalid
            };
        }

        public static int SellPrice(IConfigService config, int itemId)
        {
            if (itemId <= 0 || !config.TryGetItem(itemId, out var item) ||
                item.TypeId == 4 || item.SellPrice <= 0) return 0;
            return item.SellPrice;
        }

        public static int Price(IConfigService config, int itemId)
        {
            if (System.Array.IndexOf(Stock, itemId) < 0 || !config.TryGetItem(itemId, out var item) ||
                item.SellPrice <= 0 || item.SellPrice > int.MaxValue / 2) return 0;
            return item.SellPrice * 2;
        }
    }

    public sealed partial class InventoryService
    {
        internal TradeResult Sell(int slot, int itemId, int instanceId, int quantity)
        {
            if ((uint)slot >= Model.Capacity || quantity <= 0 || quantity > GroceryShop.MaxQuantity)
                return TradeResult.Invalid;
            var stack = Model[slot];
            if (stack.ItemId != itemId || stack.InstanceId != instanceId || stack.Count < quantity)
                return TradeResult.Stale;
            int price = GroceryShop.SellPrice(_config, itemId);
            if (price <= 0) return TradeResult.Invalid;
            long amount = (long)price * quantity;
            if (amount > int.MaxValue - Model.Gold) return TradeResult.GoldLimit;
            Reduce(slot, quantity);
            Model.Gold += (int)amount;
            Model.Notify();
            return TradeResult.Success;
        }

        // Server-side transaction. Publish a single change only after both writes succeed.
        public TradeResult Purchase(int itemId, int quantity)
        {
            if (quantity < 1 || quantity > GroceryShop.MaxQuantity) return TradeResult.Invalid;
            int price = GroceryShop.Price(_config, itemId);
            if (price <= 0) return TradeResult.Invalid;
            long total = (long)price * quantity;
            if (total > Model.Gold) return TradeResult.NotEnoughGold;
            if (!TryAddCore(itemId, quantity)) return TradeResult.BagFull;
            Model.Gold -= (int)total;
            Model.Notify();
            return TradeResult.Success;
        }
    }
}

using Fusion;
using Game.Gameplay.Inventory;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory
    {
        [Networked] public int Gold { get; private set; }
        [Networked] public int TradeReply { get; private set; }
        [Networked] public TradeResult LastTrade { get; private set; }

        private bool _tradePending;
        private int _requestedTrade;

        public bool TradePending => _tradePending;

        public bool RequestPurchase(int itemId, int quantity) =>
            RequestTrade(TradeAction.Buy, itemId, quantity, -1, 0);

        public bool RequestSale(int slot, int itemId, int instanceId, int quantity) =>
            RequestTrade(TradeAction.Sell, itemId, quantity, slot, instanceId);

        private bool RequestTrade(TradeAction action, int itemId, int quantity, int slot, int instanceId)
        {
            if (!QuestReady || TradePending || _localBag == null) return false;
            _requestedTrade = unchecked(TradeReply + 1);
            _tradePending = true;
            RPC_Trade(_requestedTrade, _seenVersion, itemId, quantity, action, slot, instanceId);
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Trade(int request, int version, int itemId, int quantity, TradeAction action, int slot, int instanceId)
        {
            bool canTrade = _health.CanAct && InInteractionRange(GroceryShop.MerchantId);
            var result = GroceryShop.Process(_serverBag, TradeReply, request, BagVersion, version,
                canTrade, itemId, quantity, action, slot, instanceId);
            if (result == TradeResult.None) return;
            TradeReply = request;
            LastTrade = result;
            if (LastTrade == TradeResult.Success)
            {
                RecordStat(action == TradeAction.Buy ? PlayerStat.Buy : PlayerStat.Sell, itemId);
                PublishInventory(BagResult.Success);
            }
        }
    }
}

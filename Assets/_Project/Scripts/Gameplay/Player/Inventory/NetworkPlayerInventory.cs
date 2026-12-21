using Game.Gameplay.Dialogue;
using Game.Gameplay.Loot;
using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;

namespace Game.Gameplay.Player
{
    [UnityEngine.RequireComponent(typeof(NetworkPlayerHealth))]
    [UnityEngine.DisallowMultipleComponent]
    public sealed partial class NetworkPlayerInventory : NetworkBehaviour
    {
        private NetworkPlayerHealth _health;
        private const int MaxSlots = 210;
        private int _gearOffset;

        internal bool HasWornGear()
        {
            if (!Object || !Object.IsValid || _gearOffset <= 0) return false;
            for (int i = 0; i < InventoryService.SlotCount; i++)
                if (BagState[_gearOffset + i] != 0) return true;
            return false;
        }
        [Networked, Capacity(MaxSlots + InventoryService.SlotCount)]
        private NetworkArray<long> BagState => default;
        [Networked] private int BagVersion { get; set; }
        [Networked] private BagResult LastResult { get; set; }
        private InventoryService _serverBag;
        private InventoryService _localBag;
        private int _seenVersion;
        private QuestSnapshot _localQuests;

        public override void Spawned()
        {
#if UNITY_EDITOR
            TestSession = false;
            _testAction = TestAction.None;
            TestMessage = null;
#endif
            _gearOffset = Services.Get<IConfigService>().Tables.TbInventory.Get(1).InitialCapacity;
            _health = GetComponent<NetworkPlayerHealth>();
            _seenVersion = 0;
            _tradePending = false;
            AchievementPending = false;
            AchievementMessage = "";
            _seenAchievementVersion = _seenUnlocks = 0;
            if (HasStateAuthority)
            {
                _serverBag = new InventoryService(Services.Get<IConfigService>(), GroceryShop.StartingGold);
            }
            if (HasInputAuthority)
            {
                Services.TryGet(out _localQuests);
                _localBag = (InventoryService)Services.Get<IInventoryService>();
                _localBag.Send = RequestItem;
                if (Services.TryGet<RoomChat>(out var chat)) chat.Bind(_health);
#if UNITY_EDITOR
                if (HasStateAuthority)
                {
                    _localBag.FillTestBag = FillTestBag;
                    _localBag.TestLevelUp = () => _health.GrantExperience(
                        Game.Gameplay.Attributes.ProgressionRules.NextLevelExp(_health.Stats.Level) - _health.Experience);
                }
#endif
                RefreshInventory();
            }
        }

        private void RequestItem(BagAction action, int slot, int itemId, int instanceId) =>
            RPC_Item(action, slot, itemId, instanceId, _seenVersion);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Item(BagAction action, int slot, int itemId, int instanceId, int version)
        {
            if (version != BagVersion) return;
            if (!_health.CanAct)
            {
                PublishInventory(BagResult.Unavailable);
                return;
            }
            int hp = _health.Hp, mp = _health.Mp;
            var result = _serverBag.Apply(action, slot, itemId, _health.Attributes, ref hp, ref mp, instanceId);
            if (result == BagResult.Success)
                _health.CommitResources(hp, mp);
            PublishInventory(result);
        }

        internal bool TryCollect(GroundDrop drop, int requested)
        {
            if (!HasStateAuthority || !_health.CanAct || _serverBag == null) return false;
            var result = DropRules.Collect(_serverBag, ref drop.Token, requested, drop.ItemId, drop.Count,
                drop.Expiry.Expired(Runner), (transform.position - drop.Position).sqrMagnitude);
            if (result == BagResult.Stale) return false;
            if (result == BagResult.Success && drop.ItemId != DropRules.GoldId)
            {
                RecordStat(PlayerStat.Collect, drop.ItemId, drop.Count);
                CreditObjective("Collect", drop.ItemId, drop.Count);
            }
            PublishInventory(result);
            return result == BagResult.Success;
        }

        private void PublishInventory(BagResult result)
        {
            if (result == BagResult.Success)
            {
                var bag = _serverBag.Model;
                CaptureProgress();
                Gold = bag.Gold;
                for (int i = 0; i < bag.Capacity; i++)
                    BagState.Set(i, bag[i].Pack());
                for (int i = 0; i < InventoryService.SlotCount; i++)
                    BagState.Set(bag.Capacity + i, _serverBag.EquippedItem(i).Pack());
            }
            LastResult = result;
            BagVersion++;
        }

#if UNITY_EDITOR
        private void FillTestBag()
        {
            if (!HasStateAuthority) return;
            var items = Services.Get<IConfigService>().Tables.TbItem.DataList;
            foreach (var item in items)
                _serverBag.TryAdd(item.Id, System.Math.Min(item.MaxStack, 12));
            foreach (var item in items)
            {
                if (item.MaxStack != 1) continue;
                int extra = System.Math.Min(72, _serverBag.Model.Capacity - _serverBag.Model.Used);
                if (extra > 0) _serverBag.TryAdd(item.Id, extra);
                break;
            }
            PublishInventory(BagResult.Success);
        }
#endif

        public override void Render() => RefreshInventory();

        private void RefreshInventory()
        {
            RefreshAchievements();
            _localQuests?.Sync(QuestStates);
            if (_tradePending && TradeReply == _requestedTrade) _tradePending = false;
            if (_localBag == null || _seenVersion == BagVersion) return;
            _seenVersion = BagVersion;
            _localBag.Model.Gold = Gold;
            _localBag.Receive(i => BagState[i], LastResult);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_localBag != null && Services.TryGet<RoomChat>(out var chat)) chat.Unbind(_health);
            if (_localBag != null && _localBag.Send == RequestItem)
            {
                _localQuests?.Sync(0);
                _localBag.Send = null;
#if UNITY_EDITOR
                _localBag.FillTestBag = null;
                _localBag.TestLevelUp = null;
#endif
            }
            _localQuests = null;
            _localBag = null;
            if (_health != null) _health.ProgressChanged -= CaptureProgress;
            FlushProgress();
            _store = null;
            _snapshot = null;
            _dirty = false;
            _retryAt = 0;
            _serverBag = null;
            _achievements = null;
            OnAchievementUnlocked = null;
        }
    }
}

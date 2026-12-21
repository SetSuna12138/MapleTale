using System;
using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory : IAchievementProgress
    {
        [Networked, Capacity(AchievementService.Capacity)] private NetworkArray<int> AchievementCounts => default;
        [Networked] private int UnlockBits { get; set; }
        [Networked] private int ClaimBits { get; set; }
        [Networked] private int AchievementVersion { get; set; }
        [Networked] private int ClaimReply { get; set; }
        [Networked] private BagResult ClaimResult { get; set; }

        private AchievementService _achievements;
        private int _seenUnlocks, _seenAchievementVersion, _expectedClaim;
        public bool AchievementPending { get; private set; }
        public string AchievementMessage { get; private set; }
        public int AchievementRevision { get; private set; }
        public event Action<int> OnAchievementUnlocked;

        private static bool ValidId(int id) => id >= 1 && id <= AchievementService.Capacity;
        public int AchievementProgress(int id) => ValidId(id) ? AchievementCounts[id - 1] : 0;
        public bool AchievementUnlocked(int id) => ValidId(id) && (UnlockBits & (1 << (id - 1))) != 0;
        public bool AchievementClaimed(int id) => ValidId(id) && (ClaimBits & (1 << (id - 1))) != 0;

        private void InitializeAchievements()
        {
            _achievements = new AchievementService(Services.Get<IConfigService>(), _snapshot);
            SyncMilestones();
            PublishAchievements();
        }

        private bool SyncMilestones()
        {
            int worn = 0;
            for (int i = 0; i < InventoryService.SlotCount; i++)
                if (_serverBag.EquippedItem(i).Count > 0) worn++;
            bool changed = _achievements.Record(PlayerStat.Level, 0, _health.Stats.Level);
            return _achievements.Record(PlayerStat.Equip, 0, worn) || changed;
        }

        internal void RecordStat(PlayerStat stat, int target, int amount = 1)
        {
            if (!HasStateAuthority || _achievements == null || !_achievements.Record(stat, target, amount)) return;
            PublishAchievements();
            _dirty = true;
        }

        private void PublishAchievements()
        {
            _achievements.Capture(_snapshot);
            bool changed = AchievementVersion == 0 || UnlockBits != _achievements.Unlocked || ClaimBits != _achievements.Claimed;
            UnlockBits = _achievements.Unlocked;
            ClaimBits = _achievements.Claimed;
            for (int i = 0; i < AchievementService.Capacity; i++)
            {
                int value = _achievements.AchievementProgress(i + 1);
                if (AchievementCounts[i] == value) continue;
                AchievementCounts.Set(i, value);
                changed = true;
            }
            if (changed) AchievementVersion++;
        }

        public bool RequestAchievementReward(int id)
        {
            if (!QuestReady || AchievementPending || !AchievementUnlocked(id) || AchievementClaimed(id)) return false;
            _expectedClaim = unchecked(ClaimReply + 1);
            AchievementPending = true;
            AchievementMessage = "正在领取…";
            AchievementRevision++;
            RPC_ClaimAchievement(id, _expectedClaim);
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_ClaimAchievement(int id, int request)
        {
            if (request != unchecked(ClaimReply + 1)) return;
            ClaimReply = request;
            ClaimResult = _achievements != null && _health.CanAct
                ? _achievements.Claim(id, _serverBag) : BagResult.Unavailable;
            if (ClaimResult != BagResult.Success) return;
            PublishAchievements();
            PublishInventory(BagResult.Success);
        }

        private void RefreshAchievements()
        {
            if (_localBag == null) return;
            if (AchievementPending && ClaimReply == _expectedClaim)
            {
                AchievementPending = false;
                AchievementMessage = ClaimResult switch
                {
                    BagResult.Success => "奖励已领取",
                    BagResult.Full => "背包已满，腾出空间后可重新领取",
                    BagResult.GoldLimit => "金币已达上限，请稍后再领取",
                    BagResult.Invalid => "未解锁或已领取",
                    _ => "暂时无法领取"
                };
                AchievementRevision++;
            }
            if (_seenAchievementVersion == AchievementVersion) return;
            int fresh = _seenAchievementVersion == 0 ? 0 : UnlockBits & ~_seenUnlocks;
            _seenUnlocks = UnlockBits;
            _seenAchievementVersion = AchievementVersion;
            AchievementRevision++;
            for (int id = 1; fresh != 0 && id <= AchievementService.Capacity; id++, fresh >>= 1)
                if ((fresh & 1) != 0) OnAchievementUnlocked?.Invoke(id);
        }
    }
}

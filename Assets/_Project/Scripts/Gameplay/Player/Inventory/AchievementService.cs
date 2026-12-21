using System;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Inventory;
using MapleConfig.AchievementConfig;

namespace Game.Gameplay.Player
{
    // One instance per authoritative character. Clients only receive capped progress.
    public sealed class AchievementService : IAchievementProgress
    {
        public const int Capacity = 30;
        private readonly PlayerStatisticsService _stats;
        private readonly TbAchievement _table;
        private readonly PlayerStat[] _keys = new PlayerStat[Capacity];
        private readonly int[] _progress = new int[Capacity];
        public int Unlocked { get; private set; }
        public int Claimed { get; private set; }
        public int AchievementProgress(int id) => id is >= 1 and <= Capacity ? _progress[id - 1] : 0;
        public bool AchievementUnlocked(int id) => id is >= 1 and <= Capacity && (Unlocked & (1 << (id - 1))) != 0;
        public bool AchievementClaimed(int id) => id is >= 1 and <= Capacity && (Claimed & (1 << (id - 1))) != 0;

        public AchievementService(IConfigService config, PlayerData data)
        {
            _table = config.Tables.TbAchievement;
            _stats = new PlayerStatisticsService(data.AchievementStats);
            Unlocked = data.AchievementUnlocked;
            Claimed = data.AchievementClaimed;
            var quests = config.Tables.TbQuest.DataList;
            for (int i = 0; i < quests.Count; i++)
                if (QuestRules.Read(data.QuestStates, quests[i].Id) == QuestStage.Rewarded)
                    _stats.Record(PlayerStat.Quest, quests[i].Id, 1);
            for (int i = 0; i < _table.DataList.Count; i++)
            {
                var row = _table.DataList[i];
                _keys[row.Id - 1] = Enum.Parse<PlayerStat>(row.StatType);
                Evaluate(row);
            }
        }

        public bool Record(PlayerStat stat, int target, int amount = 1)
        {
            if (!_stats.Record(stat, target, amount)) return false;
            for (int i = 0; i < _table.DataList.Count; i++)
            {
                var row = _table.DataList[i];
                if (_keys[row.Id - 1] == stat) Evaluate(row);
            }
            return true;
        }

        private void Evaluate(Achievement row)
        {
            int index = row.Id - 1, bit = 1 << index;
            var stat = _keys[index];
            int value = _stats.Read(stat, row.TargetId);
            if (row.ConditionType == "Distinct") value = _stats.Distinct(stat);
            else if (row.ConditionType == "Flag") value = Math.Min(1, value);
            if (value >= row.Required) Unlocked |= bit;
            _progress[index] = (Unlocked & bit) != 0 ? row.Required : value;
        }

        public BagResult Claim(int id, InventoryService bag)
        {
            var row = _table.GetOrDefault(id);
            if (row is null) return BagResult.Invalid;
            int bit = 1 << (id - 1);
            if ((Unlocked & bit) == 0 || (Claimed & bit) != 0) return BagResult.Invalid;
            if (row.GoldReward > int.MaxValue - bag.Model.Gold) return BagResult.GoldLimit;
            // Reserve before inventory notifications so a reentrant claim cannot pay twice.
            Claimed |= bit;
            bool granted = row.RewardItemId == 0
                ? bag.TryCreditGold(row.GoldReward)
                : bag.TryGrantReward(row.RewardItemId, row.RewardCount, row.GoldReward);
            if (granted) return BagResult.Success;
            Claimed &= ~bit;
            return BagResult.Full;
        }

        public void Capture(PlayerData data)
        {
            data.AchievementStats = _stats.Capture(data.AchievementStats);
            data.AchievementUnlocked = Unlocked;
            data.AchievementClaimed = Claimed;
        }
    }
}

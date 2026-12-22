using System;
using System.Threading.Tasks;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Player;

namespace Game.Editor
{
    public static class AchievementChecks
    {
        private static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        public static void Verify()
        {
            var config = new ConfigService(() => Task.FromResult(ConfigServiceChecks.ReadTables()));
            config.InitializeAsync().GetAwaiter().GetResult();
            var data = new PlayerData();
            var service = new AchievementService(config, data);
            var bag = new InventoryService(config);
            Require(service.Claim(1, bag) == BagResult.Invalid && service.Claim(-1, bag) == BagResult.Invalid,
                "Locked and invalid achievements must not pay out.");
            service.Record(PlayerStat.Kill, 1002);
            Require(service.AchievementProgress(1) == 1 && service.AchievementProgress(2) == 1 && service.AchievementProgress(3) == 1,
                "Shared kill counter or target filter failed.");
            service.Record(PlayerStat.Kill, 1001, 3);
            Require(service.AchievementProgress(2) == 4 && service.AchievementProgress(3) == 1, "Unrelated kills counted.");
            service.Record(PlayerStat.Talk, 1001);
            service.Record(PlayerStat.Talk, 1001);
            Require(service.AchievementProgress(4) == 1 && service.AchievementProgress(5) == 1, "Repeated NPC counted twice.");
            service.Record(PlayerStat.Level, 0, 2);
            service.Record(PlayerStat.Equip, 0, 2);
            service.Record(PlayerStat.Equip, 0, 1);
            Require(service.AchievementProgress(7) == 2 && service.AchievementProgress(9) == 2, "Milestone lost.");
            service.Record(PlayerStat.Buy, 10001);
            service.Record(PlayerStat.Sell, 10001);
            Require(service.AchievementProgress(10) == 1 && service.AchievementProgress(11) == 1 && service.AchievementProgress(12) == 1,
                "Trade progress incorrect.");

            var reward = config.Tables.TbAchievement.Get(1);
            int stack = config.Tables.TbItem.Get(reward.RewardItemId).MaxStack;
            Require(bag.TryAdd(reward.RewardItemId, stack * bag.Model.Capacity), "Fill failed.");
            Require(service.Claim(1, bag) == BagResult.Full && bag.Model.Gold == 0 && service.Claimed == 0,
                "Full inventory partially paid or consumed a reward.");
            Require(bag.TryRemove(reward.RewardItemId, stack), "Freeing space failed.");
            var capped = new InventoryService(config, int.MaxValue);
            Require(service.Claim(1, capped) == BagResult.GoldLimit && capped.Model.Used == 0 && service.Claimed == 0,
                "Gold overflow granted items.");
            Require(service.Claim(1, bag) == BagResult.Success && bag.Model.Gold == reward.GoldReward &&
                bag.Model[bag.Model.Capacity - 1].Count == reward.RewardCount, "Retry failed.");
            Require(service.Claim(1, bag) == BagResult.Invalid, "Duplicate claim.");
            Require(service.Claim(4, bag) == BagResult.Success && bag.Model.Gold ==
                reward.GoldReward + config.Tables.TbAchievement.Get(4).GoldReward, "Gold-only reward failed.");
            service.Capture(data);
            var restored = new AchievementService(config, data);
            restored.Record(PlayerStat.Talk, 1001);
            Require(restored.AchievementProgress(5) == 1 && restored.AchievementProgress(2) == 4 &&
                restored.Claim(1, bag) == BagResult.Invalid && restored.Claim(4, bag) == BagResult.Invalid,
                "Progress or reward state lost after restore.");
            var quests = config.Tables.TbQuest.DataList;
            for (int i = 0; i < 3; i++) data.QuestStates |= 3UL << ((quests[i].Id - 1) * 2);
            restored = new AchievementService(config, data);
            Require(restored.AchievementProgress(6) == 3, "Existing rewarded quests were not credited.");
            Require(!restored.Record(PlayerStat.Quest, quests[0].Id), "Quest was credited twice.");
        }
    }
}

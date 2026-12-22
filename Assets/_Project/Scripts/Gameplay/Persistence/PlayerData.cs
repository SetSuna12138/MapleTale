using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Game.Gameplay.Inventory
{
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class PlayerData
    {
        public string PlayerId;
        public int Gold;
        public long[] Slots;
        public long[] Equipment;
        public int Level;
        public long Experience;
        public ulong QuestStates;
        public int[] Objectives;
        public int[] AchievementStats = Array.Empty<int>();
        public int AchievementUnlocked;
        public int AchievementClaimed;

        internal bool ValidAchievements()
        {
            if ((uint)AchievementUnlocked >= 1u << 30 || (AchievementClaimed & ~AchievementUnlocked) != 0 ||
                AchievementStats == null || AchievementStats.Length % 3 != 0) return false;
            if (AchievementStats.Length == 0) return true;
            var keys = new HashSet<(int, int)>();
            for (int i = 0; i < AchievementStats.Length; i += 3)
            {
                int code = AchievementStats[i], target = AchievementStats[i + 1];
                if (code < 0 || target < 0 || AchievementStats[i + 2] < 0 || !keys.Add((code, target))) return false;
            }
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Gameplay.Attributes;
using MapleConfig.InventoryConfig;

namespace Game.Gameplay.Inventory
{
    public static class EquipmentRules
    {
        public static BagResult CheckRequirements(MapleConfig.InventoryConfig.Equipment gear, int level, string job)
        {
            if (gear.RequiredJob != "不限" && gear.RequiredJob != job) return BagResult.WrongJob;
            return level < gear.MinLevel ? BagResult.LevelTooLow : BagResult.Success;
        }

        internal static bool TryBuildModifiers(IReadOnlyList<EquipmentBonus> rows, out StatModifier[] modifiers)
        {
            modifiers = new StatModifier[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!Enum.TryParse(row.Stat, out Stat stat) || !Enum.IsDefined(typeof(Stat), stat))
                    return false;
                modifiers[i] = new StatModifier(stat, row.Flat, row.BasisPoints);
            }
            return true;
        }
    }
}

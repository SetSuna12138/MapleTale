using System.Collections.Generic;
using Game.Core.Config;

namespace Game.Gameplay.Inventory
{
    public static class EquipmentComparison
    {
        // Compare the two equipment sources before growth, buffs and rounding.
        public static Dictionary<string, (long flat, long points, long delta, long pointsDelta)>
            Compare(IConfigService config, int candidate, int equipped)
        {
            var result = new Dictionary<string, (long flat, long points, long delta, long pointsDelta)>();
            foreach (var row in config.Bonuses(candidate))
            {
                result.TryGetValue(row.Stat, out var t);
                t.flat += row.Flat;
                t.points += row.BasisPoints;
                t.delta = t.flat;
                t.pointsDelta = t.points;
                result[row.Stat] = t;
            }
            if (equipped == 0) return result;
            foreach (var row in config.Bonuses(equipped))
            {
                result.TryGetValue(row.Stat, out var t);
                t.delta -= row.Flat;
                t.pointsDelta -= row.BasisPoints;
                result[row.Stat] = t;
            }
            return result;
        }
    }
}

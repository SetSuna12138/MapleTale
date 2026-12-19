using System;

namespace Game.Gameplay.Attributes
{
    public static class ProgressionRules
    {
        // Apply the milestone to the accumulated value, not to future increments.
        public static double GrowthFactor(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            double value = 1;
            for (int next = 2; next <= level; next++)
            {
                value += 0.05 * (1 + (next - 1) / 40);
                if (next == 11) value += 2 / 1.05 - 1.95;
                if (next % 20 == 0) value *= 1.05;
                if (next == 20) value = 2; // Eliminate floating point drift.
                if (value >= int.MaxValue) return int.MaxValue;
            }
            return value;
        }

        public static (int Level, long Experience) Grant(int level, long experience, long amount)
        {
            if (experience < 0 || experience >= NextLevelExp(level))
                throw new ArgumentOutOfRangeException(nameof(experience));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            while (level < int.MaxValue)
            {
                long remaining = NextLevelExp(level) - experience;
                if (amount < remaining) return (level, experience + amount);
                amount -= remaining;
                experience = 0;
                level++;
            }
            return (level, 0);
        }

        public static long NextLevelExp(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            if (level >= 100000) return long.MaxValue; // The corrected cubic already exceeds Int64.
            decimal lv = level;
            decimal cost = 4 * lv * lv * lv + 10 * lv * lv + 86;
            if (level >= 70) cost *= 1 + 0.03m * (lv - 70);
            return (long)Math.Min(long.MaxValue, Math.Round(cost, MidpointRounding.AwayFromZero));
        }
    }
}

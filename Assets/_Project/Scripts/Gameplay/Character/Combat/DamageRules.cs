using System;
using Skill = MapleConfig.CombatConfig.Skill;

namespace Game.Gameplay.Attributes
{
    public static class DamageRules
    {
        public static double BeforeDefense(Skill skill, int baseAttack, int strength, int intelligence)
        {
            return BeforeDefense(skill.DamageType, skill.MultiplierPercent, skill.AttributeScale,
                baseAttack, strength, intelligence);
        }

        public static double BeforeDefense(string damageType, int multiplierPercent, double scale,
            int baseAttack, int strength, int intelligence)
        {
            if (multiplierPercent == 0) return 0;
            int primary = damageType switch
            {
                "Physical" => strength,
                "Magic" => intelligence,
                _ => throw new ArgumentException("Unknown damage type")
            };
            return (baseAttack + primary * scale) * multiplierPercent / 100d;
        }

        public static double AfterDefense(double damage, int defense, int k)
        {
            if (k <= 0) throw new ArgumentOutOfRangeException(nameof(k));
            return damage * k / (k + (double)Math.Max(0, defense));
        }

        public static double Expected(double afterDefense, int critPercent, int critDamagePercent) =>
            afterDefense * (1 + Math.Clamp(critPercent, 0, 100) / 100d * (critDamagePercent / 100d - 1));

        public static int Resolve(double afterDefense, int critPercent, int critDamagePercent, int roll)
        {
            if ((uint)roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            double damage = roll < critPercent ? afterDefense * critDamagePercent / 100d : afterDefense;
            return (int)Math.Clamp(Math.Round(damage, MidpointRounding.AwayFromZero), 0, int.MaxValue);
        }
    }
}

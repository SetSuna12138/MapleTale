using System;
using Game.Gameplay.Attributes;

namespace Game.Gameplay.Combat
{
    public interface ICombatant
    {
        int Hp { get; }
        int Defense { get; }
        int CritPercent { get; }
        int CritDamagePercent { get; }

        // Authority only. Players are downed, monsters die.
        event Action<ICombatant> Defeated;
    }

    public readonly struct AttackSnapshot
    {
        public readonly double Power;
        public readonly int CritPercent, CritDamagePercent;

        public AttackSnapshot(ICombatant attacker, double power)
        {
            Power = power;
            CritPercent = attacker.CritPercent;
            CritDamagePercent = attacker.CritDamagePercent;
        }
    }

    public static class CombatHit
    {
        public static int Damage(ICombatant attacker, ICombatant target, double power, int defenseK, int roll) =>
            Damage(new AttackSnapshot(attacker, power), target, defenseK, roll);

        public static int Damage(AttackSnapshot attacker, ICombatant target, int defenseK, int roll)
        {
            double reduced = DamageRules.AfterDefense(attacker.Power, target.Defense, defenseK);
            return DamageRules.Resolve(reduced, attacker.CritPercent, attacker.CritDamagePercent, roll);
        }

        public static bool TryApply(int hp, int damage, out int remaining)
        {
            remaining = hp;
            if (hp <= 0 || damage <= 0) return false;
            remaining = Math.Max(0, hp - damage);
            return true;
        }
    }
}

using System;
using Game.Gameplay.Attributes;

namespace Game.Gameplay.Buffs
{
    public enum BuffSlot { AttackUp, Regen, Slow, Poison, Count }

    public static class BuffRules
    {
        public static BuffSlot Slot(string kind) => kind switch
        {
            "AttackUp" => BuffSlot.AttackUp,
            "Regen" => BuffSlot.Regen,
            "Slow" => BuffSlot.Slow,
            "Poison" => BuffSlot.Poison,
            _ => throw new ArgumentException("Unknown buff kind", nameof(kind))
        };

        public static StatModifier[] Modifiers(BuffSlot slot, int amount) => slot switch
        {
            BuffSlot.AttackUp => new[] { new StatModifier(Stat.BaseAttack, 0, amount) },
            BuffSlot.Slow => new[] { new StatModifier(Stat.WalkSpeed, 0, -amount),
                new StatModifier(Stat.SprintSpeed, 0, -amount) },
            _ => Array.Empty<StatModifier>()
        };

        public static int Pulse(int hp, int maxHp, int amount, BuffSlot slot)
        {
            if (hp <= 0) return 0;
            if (slot == BuffSlot.Regen) return hp + Math.Min(maxHp - hp, amount);
            if (slot == BuffSlot.Poison) return Math.Max(0, hp - amount);
            return hp;
        }

        public static int NextPulse(int now, int interval, bool refresh, int previous) =>
            refresh ? previous : unchecked(now + interval);

        // First pulse after one interval. A pulse on the expiry tick still counts.
        public static bool Due(int now, int end, int next, int interval) =>
            interval > 0 && unchecked(now - next) >= 0 && unchecked(end - now) >= 0;

        public static bool Expired(int now, int end) => unchecked(now - end) >= 0;
    }
}

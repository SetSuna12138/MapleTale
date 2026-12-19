using System;
using Fusion;
using MapleConfig.CombatConfig;

namespace Game.Gameplay.Attributes
{
    public struct SkillRank : INetworkStruct
    {
        public int Rank, ManaCost, MultiplierPercent, CooldownTicks;

        public static SkillRank Resolve(TbSkillLevel table, Skill skill, int level)
        {
            var rows = table.DataList;
            SkillLevel best = null;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.SkillId == skill.Id && row.RequiredLevel <= level &&
                    (best is null || row.Rank > best.Rank)) best = row;
            }
            if (best is null) throw new InvalidOperationException($"No rank for skill {skill.Id} at level {level}");
            return new SkillRank
            {
                Rank = best.Rank,
                ManaCost = best.ManaCost,
                MultiplierPercent = checked(skill.MultiplierPercent + best.BonusPercent),
                CooldownTicks = skill.CooldownTicks - best.ReductionTicks
            };
        }

        public bool CanCast(int mana) => Rank > 0 && mana >= ManaCost;
        public bool TrySpend(int mana, out int remaining)
        {
            bool allowed = CanCast(mana);
            remaining = allowed ? mana - ManaCost : mana;
            return allowed;
        }

        public int AvailableIn(int mana, int cooldown) => CanCast(mana) ? cooldown : int.MaxValue;
    }
}

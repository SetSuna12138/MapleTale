using System;
using System.Collections.Generic;
using Fusion;
using Profile = MapleConfig.CharacterConfig.Character;

namespace Game.Gameplay.Attributes
{
    public enum Stat { BaseAttack, MaxHp, MaxMp, Strength, Agility, Intelligence, Defense, CritPercent,
        CritDamagePercent, Attack, SkillDamage, SlamDamage, WalkSpeed, SprintSpeed, DodgeSpeed }

    public enum ModifierSource { Growth, Equipment, Buff }

    public readonly struct StatModifier
    {
        public readonly Stat Stat;
        public readonly float Flat;
        public readonly int BasisPoints;

        public StatModifier(Stat stat, float flat = 0, int basisPoints = 0)
        {
            if ((uint)stat > (uint)Stat.DodgeSpeed) throw new ArgumentOutOfRangeException(nameof(stat));
            if (!float.IsFinite(flat)) throw new ArgumentOutOfRangeException(nameof(flat));
            Stat = stat;
            Flat = flat;
            BasisPoints = basisPoints;
        }
    }

    // One snapshot per player. Only the state authority owns the source list.
    public struct FinalStats : INetworkStruct
    {
        public int ProfileId, Revision, Level, MaxHp, MaxMp, Strength, Agility, Intelligence, Defense;
        public int CritPercent, CritDamagePercent, BaseAttack;
        public SkillRank ActiveRank, SlamRank;
        public float BasicPower, SkillPower, SlamPower;
        public int Attack => DamageRules.Resolve(BasicPower, 0, 100, 0);
        public int SkillDamage => DamageRules.Resolve(SkillPower, 0, 100, 0);
        public int SlamDamage => DamageRules.Resolve(SlamPower, 0, 100, 0);
        public float WalkSpeed, SprintSpeed, DodgeSpeed;

        public int ReviveHp => MaxHp - MaxHp / 2;
        public int ClampHp(int current) => Math.Clamp(current, 0, MaxHp);
        public int ClampMp(int current) => Math.Clamp(current, 0, MaxMp);
    }

    public sealed class CharacterAttributes
    {
        private readonly Profile _base;
        private readonly MapleConfig.CombatConfig.TbSkillLevel _levels;
        private readonly Dictionary<(ModifierSource, int), StatModifier[]> _sources = new();
        private readonly double[] _flat = new double[(int)Stat.DodgeSpeed + 1];
        private readonly long[] _points = new long[(int)Stat.DodgeSpeed + 1];
        public string Job => _base.Job;
        public FinalStats Current { get; private set; }

        public CharacterAttributes(Profile profile, MapleConfig.CombatConfig.TbSkillLevel levels)
        {
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            _base = profile ?? throw new ArgumentNullException(nameof(profile));
            Recalculate(profile.Level);
        }

        // Growth entries describe a single level. Recalculate from the original level every time.
        public void SetLevel(int level, params StatModifier[] perLevel)
        {
            if (level < _base.Level) throw new ArgumentOutOfRangeException(nameof(level));
            _sources[(ModifierSource.Growth, 0)] = Copy(perLevel);
            Recalculate(level);
        }

        internal void AdvanceTo(int level) => Recalculate(level);

        public void Replace(ModifierSource source, int id, params StatModifier[] modifiers)
        {
            Validate(source);
            _sources[(source, id)] = Copy(modifiers);
            Recalculate(Current.Level);
        }

        public bool Remove(ModifierSource source, int id)
        {
            Validate(source);
            if (!_sources.Remove((source, id))) return false;
            Recalculate(Current.Level);
            return true;
        }

        private static void Validate(ModifierSource source)
        {
            if (source != ModifierSource.Equipment && source != ModifierSource.Buff)
                throw new ArgumentOutOfRangeException(nameof(source));
        }

        private static StatModifier[] Copy(StatModifier[] values) =>
            (StatModifier[])(values ?? throw new ArgumentNullException(nameof(values))).Clone();

        private double Value(Stat stat, double initial)
        {
            int i = (int)stat;
            return Math.Max(0, initial + _flat[i]) * Math.Max(0, 1 + _points[i] / 10000d);
        }

        private int Number(Stat stat, double initial, int min = 0, int max = int.MaxValue) =>
            (int)Math.Clamp(Math.Round(Value(stat, initial), MidpointRounding.AwayFromZero), min, max);

        private float Speed(Stat stat, float initial) => (float)Math.Min(10000, Value(stat, initial));

        private void Recalculate(int level)
        {
            Array.Clear(_flat, 0, _flat.Length);
            Array.Clear(_points, 0, _points.Length);
            foreach (var pair in _sources)
            {
                int count = pair.Key.Item1 == ModifierSource.Growth ? level - _base.Level : 1;
                foreach (var m in pair.Value)
                {
                    _flat[(int)m.Stat] += (double)m.Flat * count;
                    _points[(int)m.Stat] += (long)m.BasisPoints * count;
                }
            }

            var b = _base;
            double factor = ProgressionRules.GrowthFactor(level);
            double squared = (double)(level - 1) * (level - 1);
            int strength = Number(Stat.Strength, b.Strength * factor);
            int intelligence = Number(Stat.Intelligence, b.Intelligence * factor);
            int attack = Number(Stat.BaseAttack, b.BaseAttack * factor);
            var active = SkillRank.Resolve(_levels, b.SkillId_Ref, level);
            var slam = b.SlamId == 0 ? default : SkillRank.Resolve(_levels, b.SlamId_Ref, level);
            float Power(Stat stat, MapleConfig.CombatConfig.Skill skill, int percent) =>
                (float)Math.Min(int.MaxValue, Value(stat, DamageRules.BeforeDefense(skill.DamageType, percent,
                    skill.AttributeScale, attack, strength, intelligence)));

            float walk = Speed(Stat.WalkSpeed, b.WalkSpeed);
            Current = new FinalStats
            {
                ProfileId = b.Id, Revision = unchecked(Current.Revision + 1), Level = level,
                MaxHp = Number(Stat.MaxHp, b.MaxHp * factor, 1), MaxMp = Number(Stat.MaxMp, b.MaxMp * factor),
                Strength = strength, Agility = Number(Stat.Agility, b.Agility * factor),
                Intelligence = intelligence, Defense = Number(Stat.Defense, b.Defense * factor),
                CritPercent = Number(Stat.CritPercent, b.CritPercent + b.CritCurve * squared, 0, 100),
                CritDamagePercent = Number(Stat.CritDamagePercent, b.CritDamagePercent + b.CritDamageCurve * squared, 100),
                BaseAttack = attack,
                ActiveRank = active, SlamRank = slam,
                BasicPower = Power(Stat.Attack, b.BasicId_Ref, b.BasicId_Ref.MultiplierPercent),
                SkillPower = Power(Stat.SkillDamage, b.SkillId_Ref, active.MultiplierPercent),
                SlamPower = b.SlamId == 0 ? 0 : Power(Stat.SlamDamage, b.SlamId_Ref, slam.MultiplierPercent),
                WalkSpeed = walk, SprintSpeed = Math.Max(walk, Speed(Stat.SprintSpeed, b.SprintSpeed)),
                DodgeSpeed = Speed(Stat.DodgeSpeed, b.DodgeId_Ref.Speed)
            };
        }
    }
}

using System;
using MapleConfig.CharacterConfig;

namespace Game.Gameplay.Attributes
{
    // Resolve the same profile that produced the authoritative snapshot.
    public sealed class CharacterStats
    {
        private readonly TbCharacter _profiles;
        public Character Definition { get; private set; }
        public FinalStats Final { get; private set; }
        public bool IsBound { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp => Final.MaxHp;
        public int Mp { get; private set; }
        public int MaxMp => Final.MaxMp;
        public long Experience { get; private set; }
        public long ExpToNext => IsBound ? ProgressionRules.NextLevelExp(Final.Level) : 0;
        public int Attack => Final.Attack;
        public float WalkSpeed => Final.WalkSpeed;
        public float SprintSpeed => Final.SprintSpeed;
        public int SkillDamage => Final.SkillDamage;
        public int SlamDamage => Final.SlamDamage;
        public float DodgeSpeed => Final.DodgeSpeed;
        public event Action OnChanged;
        public event Action CooldownsChanged;
        public int ActiveCooldown { get; private set; }
        public int SlamCooldown { get; private set; }

        internal void SyncCooldowns(int active, int slam)
        {
            if (active == ActiveCooldown && slam == SlamCooldown) return;
            ActiveCooldown = active;
            SlamCooldown = slam;
            CooldownsChanged?.Invoke();
        }
        public event Action<int> EffectChanged;
        private readonly string[] _effects = new string[(int)Game.Gameplay.Buffs.BuffSlot.Count];
        private readonly int[] _seconds = new int[(int)Game.Gameplay.Buffs.BuffSlot.Count];
        private readonly int[] _effectIds = new int[(int)Game.Gameplay.Buffs.BuffSlot.Count];
        public int EffectId(int index) => _effectIds[index];
        public string EffectName(int index) => _effects[index];
        public int EffectSeconds(int index) => _seconds[index];

        internal void SyncEffect(int index, string name, int seconds, int id = 0)
        {
            if (_effects[index] == name && _seconds[index] == seconds && _effectIds[index] == id) return;
            _effectIds[index] = id;
            _effects[index] = name;
            _seconds[index] = seconds;
            EffectChanged?.Invoke(index);
        }

        public CharacterStats(TbCharacter profiles)
        {
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        }

        internal void Sync(FinalStats stats, int hp, int mp, long experience)
        {
            if (stats.Revision == 0 || (IsBound && Final.Revision == stats.Revision &&
                Definition.Id == stats.ProfileId && Hp == hp && Mp == mp && Experience == experience))
                return;

            if (!IsBound || Definition.Id != stats.ProfileId)
                Definition = _profiles.Get(stats.ProfileId);
            Final = stats;
            Hp = hp;
            Mp = mp;
            Experience = experience;
            IsBound = true;
            OnChanged?.Invoke();
        }

        internal void Unbind()
        {
            Definition = null;
            Final = default;
            Hp = Mp = 0;
            Experience = 0;
            for (int i = 0; i < _effects.Length; i++) SyncEffect(i, null, 0);
            IsBound = false;
            SyncCooldowns(0, 0);
            OnChanged?.Invoke();
        }
    }
}

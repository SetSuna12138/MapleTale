using Fusion;
using Game.Gameplay.Attributes;
using Game.Gameplay.Combat;
using Game.Network;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerHealth : NetworkBehaviour, ICombatant
    {
        public int Defense => Stats.Defense;
        public int CritPercent => Stats.CritPercent;
        public int CritDamagePercent => Stats.CritDamagePercent;
        public event System.Action<ICombatant> Defeated;

        private CharacterAttributes _attributes;
        [Networked] public FinalStats Stats { get; private set; }
        [Networked] public long Experience { get; private set; }
        [Networked] public int Mp { get; private set; }

        [Networked, OnChangedRender(nameof(ApplyPose))]
        public int Hp { get; private set; }
        [Networked] public NetworkBool RoundEnded { get; private set; }

        [Networked, Capacity((int)Game.Gameplay.Buffs.BuffSlot.Count)]
        private NetworkArray<BuffState> Effects => default;

        public PlayerLifeState Life => PlayerStateMachine.LifeFromHp(Hp);
        public bool IsDowned => Life == PlayerLifeState.Downed;
        // 从当前房间快照读取，预测重演、晚加入和主机 RPC 校验共用同一权限。
        internal bool IsSequenceActive => Runner && Runner.SceneManager is CellSceneManager scenes &&
            scenes.State != null && scenes.State.IsSequenceActive;
        internal bool ActionsBlocked => RoundEnded || IsSequenceActive;
        public bool CanAct => PlayerStateMachine.CanAct(Life, ActionsBlocked);
        internal int EntryTick { get; private set; }
        internal NetworkPlayerCombat Combat => _combat;

        private NetworkPlayerMotor _motor;
        private NetworkPlayerCombat _combat;
        private PlayerPresentation _presentation;

        internal void RecordDefeat(int enemyId)
        {
            if (!HasStateAuthority) return;
            if (HasInputAuthority) SaveDefeat(enemyId);
            else RPC_BestiaryDefeat(enemyId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_BestiaryDefeat(int enemyId) => SaveDefeat(enemyId);

        private static void SaveDefeat(int enemyId)
        {
            ShowKillNotice(enemyId);
            Game.Core.Services.Get<BestiaryProgress>().Record(enemyId, Discovery.Defeated);
        }

        private PartyRoster _party;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _reaction.Reset();
            _party?.Leave(this);
            _party = null;
        }

        public override void Spawned()
        {
            if (!HasInputAuthority && Game.Core.Services.TryGet(out _party))
                _party.Join(this);
            var tables = Game.Core.Services.Get<Game.Core.Config.IConfigService>().Tables;
            _buffTable = tables.TbBuff;
            _motor = GetComponent<NetworkPlayerMotor>();
            _combat = GetComponent<NetworkPlayerCombat>();
            _presentation = GetComponent<PlayerPresentation>();
            _reaction.Bind(HurtTick);
            if (HasStateAuthority)
            {
                Experience = 0;
                _attributes = new CharacterAttributes(_motor.Profile, tables.TbSkillLevel);
                Stats = _attributes.Current;
                Hp = Stats.MaxHp;
                Mp = Stats.MaxMp;
                EntryTick = Runner.Tick.Raw;
            }

            ApplyPose();
        }

        // Invoke during authoritative simulation. Changing caps never heals or revives.
        public void SetLevel(int level, params StatModifier[] perLevel)
        {
            if (!HasStateAuthority) return;
            _attributes.SetLevel(level, perLevel);
            Experience = 0;
            PublishStats();
            ProgressChanged?.Invoke();
        }

        internal event System.Action ProgressChanged;

        internal void RestoreProgress(long experience)
        {
            Experience = experience;
            PublishStats();
            Hp = Stats.MaxHp;
            Mp = Stats.MaxMp;
        }

        public void GrantExperience(long amount)
        {
            if (!HasStateAuthority || amount <= 0) return;
            var result = ProgressionRules.Grant(Stats.Level, Experience, amount);
            Experience = result.Experience;
            if (result.Level != Stats.Level)
            {
                _attributes.AdvanceTo(result.Level);
                PublishStats();
                NotifyLevel(result.Level);
            }
            ProgressChanged?.Invoke();
        }

        public void ReplaceModifiers(ModifierSource source, int id, params StatModifier[] modifiers)
        {
            if (!HasStateAuthority) return;
            _attributes.Replace(source, id, modifiers);
            PublishStats();
        }

        public void RemoveModifiers(ModifierSource source, int id)
        {
            if (HasStateAuthority && _attributes.Remove(source, id))
                PublishStats();
        }

        internal CharacterAttributes Attributes => _attributes;

        internal void CommitResources(int hp, int mp)
        {
            if (!HasStateAuthority) return;
            Hp = hp;
            Mp = mp;
            PublishStats();
        }

        private void PublishStats()
        {
            Stats = _attributes.Current;
            Hp = Stats.ClampHp(Hp);
            Mp = Stats.ClampMp(Mp);
        }

        // Called only for a validated action start in the Fusion simulation.
        internal void SpendMana(SkillRank rank)
        {
            if (HasStateAuthority && rank.TrySpend(Mp, out int remaining)) Mp = remaining;
        }

        [Networked] internal int HurtTick { get; private set; }
        [Networked] internal NetworkBool HurtCritical { get; private set; }

        [Networked] private int HurtHeading { get; set; }
        private HitReaction _reaction;

        public override void Render()
        {
            if (IsDowned || RoundEnded) _reaction.Bind(HurtTick);
            else _reaction.Render(_presentation.Visual, Runner.Tick.Raw, HurtTick, HurtHeading, HurtCritical, false);
        }

        private void MarkHurt(bool critical, int heading = 0)
        {
            if (heading != 0 || HurtTick != Runner.Tick.Raw) HurtHeading = heading;
            HurtCritical = critical || (HurtTick == Runner.Tick.Raw && HurtCritical);
            HurtTick = Runner.Tick.Raw;
        }

        internal void TakeEnemyHit(NetworkMonster attacker, int skillId, int damage, bool critical = false)
        {
            if (!HasStateAuthority || !CanAct || _combat.IsInvulnerable || attacker == null ||
                attacker.Runner != Runner || !CombatHit.TryApply(Hp, damage, out int remaining))
                return;

            Hp = remaining;
            MarkHurt(critical, HitReaction.Heading(transform, attacker.transform));
            if (IsDowned) Down(attacker);
            else ApplySkillEffects(skillId, attacker);
        }

        private void Down(NetworkMonster attacker)
        {
            ClearEffects();
            _motor.StopActions();
            Defeated?.Invoke(attacker);
        }

        internal void SetRoundEnded(bool ended)
        {
            if (!HasStateAuthority || RoundEnded == ended)
                return;

            RoundEnded = ended;
            if (ended)
            {
                ClearEffects();
                _motor.StopActions();
            }
        }

        internal void Revive()
        {
            if (HasStateAuthority && IsDowned && !ActionsBlocked)
                Hp = Stats.ReviveHp;
        }

        internal void ResetForRetry()
        {
            if (!HasStateAuthority)
                return;
            ClearEffects();
            Hp = Stats.MaxHp;
            Mp = Stats.MaxMp;
            RoundEnded = false;
            _motor.ResetForRetry();
        }

        private void ApplyPose()
        {
            if (IsDowned) _reaction.Bind(HurtTick);
            _presentation.ApplyDownedPose(IsDowned);
        }
    }
}

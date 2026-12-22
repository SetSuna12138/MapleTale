using Fusion;
using Game.Gameplay.Attributes;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster : NetworkBehaviour, ICombatant
    {
        public bool SequenceActive => Runner && Runner.SceneManager is Game.Network.CellSceneManager scenes &&
            scenes.State && scenes.State.IsSequenceActive;

        private const int WarningSegments = 48;

        [SerializeField, Min(1)] private int _enemyId = 1;
        private MapleConfig.CombatConfig.Enemy _enemy;
        public int Defense => _enemy.Defense;
        public int CritPercent => _enemy.CritPercent;
        public int CritDamagePercent => _enemy.CritDamagePercent;
        internal long ExperienceReward => _enemy.ExpReward;
        public event System.Action<ICombatant> Defeated;
        [SerializeField] private Transform _visual;
        private MapleConfig.CombatConfig.Skill _attack;
        [SerializeField] private LayerMask _playerMask;
        [SerializeField] private LineRenderer _attackWarning;

        [Networked, OnChangedRender(nameof(ReportHp))]
        public int Hp { get; private set; }

        [Networked, OnChangedRender(nameof(ApplyAttackWarning))]
        public TickTimer AttackWarning { get; private set; }

        private HitReaction _reaction;
        private readonly Collider[] _nearbyPlayers = new Collider[4];
        private TickTimer _attackTimer;
        private int _lastRenderedHp;
        [Networked] private int HitHeading { get; set; }

        private float _safeRadius = 1f;
        internal Collider TargetCollider => _body;

        internal void ConfigureSpawn(int enemyId, float safeRadius)
        {
            EnemyId = enemyId;
            _safeRadius = safeRadius;
        }

        public override void Spawned()
        {
            if (HasStateAuthority && EnemyId == 0) EnemyId = _enemyId;
            _enemy = Game.Core.Services.Get<Game.Core.Config.IConfigService>().Tables.TbEnemy.Get(EnemyId);
            _attack = _enemy.SkillId_Ref;
            _body = GetComponent<BoxCollider>();
            if (HasStateAuthority)
            {
                Defeated += GrantKillExperience;
                InitializeBrain();
                StartRound();
            }
            else ApplyBody();

            _reaction.Bind(HitTick);
            _lastRenderedHp = Hp;
            Game.Core.Services.TryGet<CombatAudio>(out _combatAudio);
            _heardStrike = StrikeTick;
            _nextThreat = 0;
            _heardHit = HitTick;
            ResetDiscovery();
            ConfigureAttackWarning();
            ApplyAttackWarning();
        }

        private void GrantKillExperience(ICombatant killer)
        {
            if (HasStateAuthority && killer is NetworkPlayerHealth player && player.Runner == Runner)
            {
                player.GrantExperience(ExperienceReward);
                if (_enemy.Rank != "训练") player.RecordDefeat(EnemyId);
                if (player.TryGetComponent<NetworkPlayerInventory>(out var inventory))
                {
                    if (_enemy.Rank != "训练") inventory.RecordStat(PlayerStat.Kill, EnemyId);
                    inventory.CreditObjective("Kill", EnemyId, 1);
                }
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (_brain != null || !HasStateAuthority || Hp <= 0 || !_attackTimer.IsRunning || AttackWarning.IsRunning)
                return;

            if (_attackTimer.RemainingTicks(Runner) <= _attack.WindupTicks)
                AttackWarning = _attackTimer;
        }

        internal void ResolveAttack()
        {
            if (_brain != null)
            {
                UpdateMonster();
                return;
            }
            // The players have already simulated their dodge input for this tick.
            if (Hp > 0 && _attackTimer.Expired(Runner))
            {
                AttackClosestPlayer();
                ScheduleAttack();
            }
        }

        internal void StartRound()
        {
            Hp = _enemy.MaxHp;
            State = MonsterState.Idle;
            if (_brain == null) ScheduleAttack();
            else ResetMonster();
            ApplyBody();
        }

        internal void StopAttacks()
        {
            _attackTimer = default;
            AttackWarning = default;
        }

        internal bool TryTakeHit(NetworkPlayerHealth attacker, int damage, bool critical = false)
        {
            if (!HasStateAuthority || attacker == null || attacker.Runner != Runner ||
                !CombatHit.TryApply(Hp, damage, out int remaining))
                return false;

            Hp = remaining;
            HitHeading = HitReaction.Heading(transform, attacker.transform);
            HitCritical = critical || (HitTick == Runner.Tick.Raw && HitCritical);
            HitTick = Runner.Tick.Raw;
            if (Hp == 0)
            {
                StopAttacks();
                _victim = null;
                ClearRoute();
                _brain?.Die();
                _deathTick = Runner.Tick.Raw;
                State = MonsterState.Dead;
                ApplyBody();
                Defeated?.Invoke(attacker);
            }
            return true;
        }
    }
}

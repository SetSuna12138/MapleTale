using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed class GrayboxTarget : NetworkBehaviour
    {
        private const double HitstopSeconds = 0.065;
        private const int WarningSegments = 48;

        [SerializeField, Min(1)] private int _initialHp = 2;
        [SerializeField] private Transform _visual;
        [SerializeField] private GrayboxEnemyAttackDefinition _attack;
        [SerializeField] private LayerMask _playerMask;
        [SerializeField] private LineRenderer _attackWarning;

        [Networked, OnChangedRender(nameof(ReportHp))]
        public int Hp { get; private set; }

        [Networked, OnChangedRender(nameof(ApplyAttackWarning))]
        public TickTimer AttackWarning { get; private set; }

        private Vector3 _restScale;
        private readonly Collider[] _nearbyPlayers = new Collider[4];
        private TickTimer _attackTimer;
        private int _lastRenderedHp;
        private double _hitstopUntil;

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
                StartRound();

            _restScale = _visual.localScale;
            _lastRenderedHp = Hp;
            ConfigureAttackWarning();
            ApplyAttackWarning();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || Hp <= 0 || !_attackTimer.IsRunning || AttackWarning.IsRunning)
                return;

            if (_attackTimer.RemainingTicks(Runner) <= _attack.WindupTicks)
                AttackWarning = _attackTimer;
        }

        internal void ResolveAttack()
        {
            // The players have already simulated their dodge input for this tick.
            if (Hp > 0 && _attackTimer.Expired(Runner))
            {
                AttackClosestPlayer();
                ScheduleAttack();
            }
        }

        internal void StartRound()
        {
            Hp = _initialHp;
            ScheduleAttack();
        }

        internal void StopAttacks()
        {
            _attackTimer = default;
            AttackWarning = default;
        }

        private void ScheduleAttack()
        {
            _attackTimer = _attack != null ? TickTimer.CreateFromTicks(Runner, _attack.IntervalTicks) : default;
            AttackWarning = _attack != null && _attack.WindupTicks >= _attack.IntervalTicks ? _attackTimer : default;
        }

        private void ConfigureAttackWarning()
        {
            if (_attackWarning == null || _attack == null)
                return;

            _attackWarning.positionCount = WarningSegments;
            float angleStep = Mathf.PI * 2f / WarningSegments;
            for (int i = 0; i < WarningSegments; i++)
            {
                float angle = i * angleStep;
                _attackWarning.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _attack.Radius);
            }
        }

        private void ApplyAttackWarning()
        {
            if (_attackWarning != null)
                _attackWarning.enabled = AttackWarning.IsRunning;
        }

        private void AttackClosestPlayer()
        {
            Vector3 center = transform.position;
            int count = Runner.GetPhysicsScene().OverlapSphere(
                center, _attack.Radius, _nearbyPlayers, _playerMask, QueryTriggerInteraction.Ignore);
            NetworkPlayerHealth closest = null;
            float closestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _nearbyPlayers[i];
                if (!hit.TryGetComponent<NetworkPlayerHealth>(out var player) ||
                    player.Runner != Runner || player.IsDowned || player.EntryTick == Runner.Tick.Raw)
                    continue;

                float distanceSquared = (hit.bounds.center - center).sqrMagnitude;
                if (distanceSquared > closestDistanceSquared ||
                    (distanceSquared == closestDistanceSquared &&
                     player.Object.InputAuthority.AsIndex >= closest.Object.InputAuthority.AsIndex))
                    continue;

                closest = player;
                closestDistanceSquared = distanceSquared;
            }

            if (closest != null)
                closest.TakeEnemyHit(_attack.Damage);
        }

        public override void Render()
        {
            if (_hitstopUntil > 0 && Time.unscaledTimeAsDouble >= _hitstopUntil)
                RestoreVisual();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            RestoreVisual();
        }

        internal bool TryTakeHit(int damage)
        {
            if (!HasStateAuthority || Hp <= 0 || damage <= 0)
                return false;

            Hp = Mathf.Max(0, Hp - damage);
            if (Hp == 0)
                StopAttacks();
            return true;
        }

        private void ReportHp()
        {
            int hp = Hp;
            if (hp < _lastRenderedHp)
            {
                _visual.localScale = new Vector3(_restScale.x, _restScale.y * 0.85f, _restScale.z);
                _hitstopUntil = Time.unscaledTimeAsDouble + HitstopSeconds;
            }

            _lastRenderedHp = hp;
        }

        private void RestoreVisual()
        {
            if (_hitstopUntil == 0)
                return;

            _visual.localScale = _restScale;
            _hitstopUntil = 0;
        }
    }
}

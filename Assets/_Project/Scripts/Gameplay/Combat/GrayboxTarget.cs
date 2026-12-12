using Fusion;
using Game.Gameplay.Player;
using System;
using System.Collections.Generic;
using UnityEngine;
using Log = Game.Foundation.Log;

namespace Game.Gameplay.Combat
{
    public sealed class GrayboxTarget : NetworkBehaviour, IAfterTick
    {
        private const double HitstopSeconds = 0.065;
        private const int InitialHp = 2;
        private const int WarningSegments = 48;

        [SerializeField] private Transform _visual;
        [SerializeField] private GrayboxEnemyAttackDefinition _attack;
        [SerializeField] private LayerMask _playerMask;
        [SerializeField] private LineRenderer _attackWarning;

        [Networked, OnChangedRender(nameof(ReportHp))]
        public int Hp { get; private set; }

        [Networked, OnChangedRender(nameof(ReportResult))]
        public GrayboxRoundResult Result { get; private set; }

        [Networked, OnChangedRender(nameof(ApplyAttackWarning))]
        public TickTimer AttackWarning { get; private set; }
        public GrayboxRoundResult PresentedResult { get; private set; }
        public bool CanRetry => Object != null && Object.IsValid && Object.HasStateAuthority &&
                                Result == GrayboxRoundResult.Defeat && !_retryRequested;

        private readonly List<NetworkPlayerMotor> _players = new(4);
        private Vector3 _restScale;
        private readonly Collider[] _nearbyPlayers = new Collider[4];
        private TickTimer _attackTimer;
        private int _lastRenderedHp;
        private double _hitstopUntil;
        private bool _retryRequested;

        public event Action<GrayboxRoundResult> OnResultChanged;

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
                StartRound();

            _restScale = _visual.localScale;
            _lastRenderedHp = Hp;
            ConfigureAttackWarning();
            ApplyAttackWarning();
            ReportResult();
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || Result != GrayboxRoundResult.InProgress ||
                Hp <= 0 || !_attackTimer.IsRunning || AttackWarning.IsRunning)
                return;

            if (_attackTimer.RemainingTicks(Runner) <= _attack.WindupTicks)
                AttackWarning = _attackTimer;
        }

        internal void RegisterPlayer(NetworkPlayerMotor player) => _players.Add(player);

        internal void UnregisterPlayer(NetworkPlayerMotor player) => _players.Remove(player);

        public bool RequestRetry()
        {
            if (!CanRetry)
                return false;

            _retryRequested = true;
            return true;
        }

        void IAfterTick.AfterTick()
        {
            if (!Object.HasStateAuthority)
                return;

            if (_retryRequested && Result == GrayboxRoundResult.Defeat)
            {
                foreach (var player in _players)
                    player.ResetForRetry();

                StartRound();
                return;
            }

            if (Result != GrayboxRoundResult.InProgress)
                return;

            if (Hp == 0)
            {
                EndRound(GrayboxRoundResult.Victory);
                return;
            }

            // Players have consumed this tick's dodge input before a hit is resolved.
            if (_attackTimer.Expired(Runner))
            {
                AttackClosestPlayer();
                ScheduleAttack();
            }

            int tick = Runner.Tick.Raw;
            bool hasParticipants = false;
            foreach (var player in _players)
            {
                // A player spawned during this tick participates from the next tick.
                if (player.EncounterEntryTick == tick)
                    continue;

                if (!player.IsDowned)
                    return;

                hasParticipants = true;
            }

            if (hasParticipants)
                EndRound(GrayboxRoundResult.Defeat);
        }

        private void StartRound()
        {
            _retryRequested = false;
            Hp = InitialHp;
            ScheduleAttack();
            Result = GrayboxRoundResult.InProgress;
        }

        private void EndRound(GrayboxRoundResult result)
        {
            _attackTimer = default;
            AttackWarning = default;
            Result = result;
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
            NetworkPlayerMotor closest = null;
            float closestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _nearbyPlayers[i];
                if (!hit.TryGetComponent<NetworkPlayerMotor>(out var player) ||
                    player.Runner != Runner || player.IsDowned || player.EncounterEntryTick == Runner.Tick.Raw)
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
            _players.Clear();
        }

        internal bool TryTakeHit(int damage)
        {
            if (!Object.HasStateAuthority || Result != GrayboxRoundResult.InProgress || Hp <= 0)
                return false;

            Hp = Mathf.Max(0, Hp - damage);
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

        private void ReportResult()
        {
            if (PresentedResult == Result)
                return;

            PresentedResult = Result;
            if (PresentedResult == GrayboxRoundResult.InProgress)
                RestoreVisual();

            OnResultChanged?.Invoke(PresentedResult);
            Log.Info($"[M1 Result] {PresentedResult} id={Object.Id} authority={Object.HasStateAuthority}");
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

using System;
using System.Collections.Generic;
using Fusion;
using Game.Gameplay.Player;
using Game.Network;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    [RequireComponent(typeof(GrayboxTarget))]
    public sealed class GrayboxEncounter : NetworkBehaviour, IAfterTick
    {
        [Networked, OnChangedRender(nameof(ReportResult))]
        public GrayboxRoundResult Result { get; private set; }
        public GrayboxRoundResult PresentedResult { get; private set; }
        public bool CanRetry => Object != null && Object.IsValid && Object.HasStateAuthority &&
                                Result == GrayboxRoundResult.Defeat && !_retryRequested;
        public event Action<GrayboxRoundResult> OnResultChanged;

        private readonly Dictionary<PlayerRef, NetworkPlayerHealth> _members = new(4);
        private PlayerSpawner _spawner;
        private GrayboxTarget _target;
        private bool _arena;
        private bool _retryRequested;

        public override void Spawned()
        {
            _target = GetComponent<GrayboxTarget>();
            if (HasStateAuthority)
            {
                _arena = Array.IndexOf(Environment.GetCommandLineArgs(), "-m1-arena") >= 0;
                _spawner = Runner.GetComponent<PlayerSpawner>();
                _spawner.OnPlayerSpawned += OnPlayerSpawned;
                _spawner.OnPlayerRemoved += OnPlayerRemoved;
                foreach (var player in Runner.CommittedPlayers)
                    OnPlayerSpawned(player);
            }

            ReportResult();
        }

        private void OnPlayerSpawned(PlayerRef player)
        {
            if (!Runner.TryGetPlayerObject(player, out var avatar) ||
                !avatar.TryGetComponent<NetworkPlayerHealth>(out var health))
                return;

            _members[player] = health;
            health.SetRoundEnded(Result != GrayboxRoundResult.InProgress);
        }

        private void OnPlayerRemoved(PlayerRef player) => _members.Remove(player);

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
                _retryRequested = false;
                foreach (var health in _members.Values)
                    health.ResetForRetry();
                _target.StartRound();
                Result = GrayboxRoundResult.InProgress;
                return;
            }

            if (Result != GrayboxRoundResult.InProgress)
                return;

            _target.ResolveAttack();
            int participants = 0;
            bool anyStanding = false;
            foreach (var health in _members.Values)
            {
                if (health.EntryTick == Runner.Tick.Raw)
                    continue;

                participants++;
                if (!health.IsDowned)
                    anyStanding = true;
            }

            var result = CombatRules.TeamResult(_arena, _target.Hp, participants, anyStanding);
            if (result == GrayboxRoundResult.InProgress)
                return;

            _target.StopAttacks();
            Result = result;
            foreach (var health in _members.Values)
                health.SetRoundEnded(true);
        }

        private void ReportResult()
        {
            if (PresentedResult == Result)
                return;

            PresentedResult = Result;
            OnResultChanged?.Invoke(PresentedResult);
        }

        public override void Despawned(NetworkRunner runner, bool hasState) => Unsubscribe();

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_spawner != null)
            {
                _spawner.OnPlayerSpawned -= OnPlayerSpawned;
                _spawner.OnPlayerRemoved -= OnPlayerRemoved;
            }

            _spawner = null;
            _members.Clear();
        }
    }
}

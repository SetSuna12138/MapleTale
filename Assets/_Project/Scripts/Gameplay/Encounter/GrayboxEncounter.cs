using System;
using System.Collections.Generic;
using Fusion;
using Game.Gameplay.Player;
using Game.Network;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    [DisallowMultipleComponent]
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
        private NetworkMonster _target;
        [SerializeField] private NetworkObject _monsterPrefab;
        private MonsterPopulation _population;
        private List<NetworkMonster> _monsters;
        private bool _arena;
        private bool _retryRequested;

        public override void Spawned()
        {
            _target = GetComponent<NetworkMonster>();
            if (HasStateAuthority)
            {
                _arena = _target != null;
                if (_arena) _monsters = new List<NetworkMonster>(1) { _target };
                else
                {
                    _population = new MonsterPopulation(Runner, _monsterPrefab);
                    _monsters = _population.Active;
                }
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
                foreach (var monster in _monsters) monster.StartRound();
                Result = GrayboxRoundResult.InProgress;
                return;
            }

            if (Result != GrayboxRoundResult.InProgress)
                return;

            _population?.Tick();
            foreach (var monster in _monsters) ResolvePlayerSkills(monster);
            foreach (var monster in _monsters) monster.ResolveAttack();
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

            var result = CombatRules.TeamResult(_arena, _arena ? _target.Hp : 0, participants, anyStanding);
            if (result == GrayboxRoundResult.InProgress)
                return;

            foreach (var monster in _monsters) monster.StopAttacks();
            Result = result;
            foreach (var health in _members.Values)
                health.SetRoundEnded(true);
        }

        private void ResolvePlayerSkills(NetworkMonster target)
        {
            var collider = target.TargetCollider;
            if (target.Hp <= 0 || collider == null || !collider.enabled || collider.isTrigger)
                return;

            // 同一目标每个 tick 只遍历一次玩家，避免范围查询上限和同一目标重复结算。
            foreach (var health in _members.Values)
            {
                int damage = health.Combat.SkillDamageAt(collider, out bool critical);
                if (damage > 0)
                    target.TryTakeHit(health, damage, critical);
                if (target.Hp == 0) break;
            }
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

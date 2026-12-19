using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        private const int WorldMask = (1 << 0) | (1 << 12);
        [Networked] public int EnemyId { get; private set; }
        [Networked] public MonsterState State { get; private set; }
        [Networked] private Vector3 Position { get; set; }

        private BoxCollider _body;
        private MonsterBrain _brain;
        private NetworkPlayerHealth _victim;
        private Vector3 _home, _waypoint;
        private int _patrolIndex, _blocked, _deathTick;

        private void InitializeBrain()
        {
            _victim = null;
            Position = transform.position;
            _brain = null;
            if (_enemy.Rank == "训练") return;
            _navigation = NavigationService.For(Runner.SceneManager as Game.Network.CellSceneManager);
            _home = Position;
            _brain = new MonsterBrain(Mathf.CeilToInt(_enemy.IdleSeconds * Runner.TickRate),
                _attack.WindupTicks, _attack.CooldownTicks,
                Mathf.CeilToInt(_enemy.RespawnSeconds * Runner.TickRate));
        }

        private void ResetMonster()
        {
            StopAttacks();
            _brain.Reset();
            ClearRoute();
            _victim = null;
            _blocked = _patrolIndex = 0;
            Position = _home;
        }

        private void ApplyBody()
        {
            transform.position = Position;
            bool alive = Hp > 0;
            if (_body.enabled != alive) _body.enabled = alive;
            if (_visual.gameObject.activeSelf != alive) _visual.gameObject.SetActive(alive);
        }

        // Called by the encounter after player simulation and skill impacts, once per host tick.
        private void UpdateMonster()
        {
            if (State == MonsterState.Dead)
            {
                if (Runner.Tick.Raw == _deathTick) return;
                _brain.Tick(false, false, false);
                State = _brain.State;
            }
            if (State == MonsterState.Respawn)
            {
                if (Runner.GetPhysicsScene().OverlapSphere(_home, _safeRadius, _nearbyPlayers,
                        _playerMask, QueryTriggerInteraction.Ignore) == 0 &&
                    Runner.GetPhysicsScene().OverlapBox(_home, _body.size * 0.49f, _nearbyPlayers,
                        Quaternion.identity, (1 << 0) | (1 << 9), QueryTriggerInteraction.Ignore) == 0)
                    StartRound();
                return;
            }

            if (State == MonsterState.Dead) return;
            if (State == MonsterState.Idle || State == MonsterState.Patrol)
                _victim = FindVictim();
            else if (!Valid(_victim) || !InsideLeash(_victim.transform.position) || !InsideLeash(Position))
                _victim = null;

            bool inReach = _victim != null && Distance(Position, _victim.transform.position) <= _attack.Radius &&
                Mathf.Abs(_victim.transform.position.y - Position.y) < 1.5f && Visible(_victim);
            _brain.Tick(_victim != null, inReach, _enemy.MoveSpeed > 0 && _enemy.PatrolRadius > 0);
            if (_brain.State == MonsterState.Attack && _routing) ClearRoute();
            if (_brain.Strike) DealDamage(_victim);

            if (_brain.State != MonsterState.Attack) AttackWarning = default;
            else if (State != MonsterState.Attack)
                AttackWarning = TickTimer.CreateFromTicks(Runner, _brain.Remaining);

            switch (_brain.State)
            {
                case MonsterState.Patrol:
                    if (State != MonsterState.Patrol)
                    {
                        Vector3 dir = Quaternion.Euler(0, 90 * (_patrolIndex++ % 4), 0) * Vector3.right;
                        _waypoint = _home + dir * _enemy.PatrolRadius;
                    }
                    if (Distance(Position, _waypoint) < 0.05f || !Move(_waypoint, 0.5f))
                        _brain.PatrolComplete();
                    break;
                case MonsterState.Chase:
                    if (inReach) { ClearRoute(); _blocked = 0; }
                    else if (BlockedForTwoSeconds(_victim.transform.position, 1f))
                    {
                        _victim = null;
                        _brain.Disengage();
                        _blocked = 0;
                    }
                    break;
                case MonsterState.Return:
                    if (State != MonsterState.Return) _blocked = 0;
                    if (Distance(Position, _home) < 0.05f || BlockedForTwoSeconds(_home, 1.4f))
                    {
                        StartRound();
                        return;
                    }
                    break;
            }
            State = _brain.State;
        }

        private bool BlockedForTwoSeconds(Vector3 destination, float scale)
        {
            Vector3 before = Position;
            Move(destination, scale);
            if (Position == before) return ++_blocked >= Runner.TickRate * 2;
            _blocked = 0;
            return false;
        }
    }
}

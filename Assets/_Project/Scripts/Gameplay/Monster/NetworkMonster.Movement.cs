using Fusion;
using Game.World;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        private INavigationService _navigation;
        private NavigationResult _route;
        private bool _forceGrid;
        private Vector3 _routeGoal;
        private MonsterState _routeState;
        private int _corner, _retryTick, _searchTicks;
        private bool _routing;

        private static float Distance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        private void ClearRoute()
        {
            _routing = _forceGrid = false;
            _route?.Cancel();
            _retryTick = _searchTicks = _corner = 0;
        }

        private bool Move(Vector3 destination, float speedScale)
        {
            if (_routeState != _brain.State || State != _brain.State ||
                (_routing && (_route.Version != _navigation.Version || Distance(_routeGoal, destination) > 1.5f)))
                ClearRoute();

            if (!_routing)
            {
                if (StepTowards(destination, speedScale)) return true;
                if (Runner.Tick.Raw < _retryTick) return false;
                if (_navigation == null) return false;
                _route ??= new NavigationResult();
                _routeGoal = destination;
                _routeState = _brain.State;
                Vector3 feet = Vector3.up * (_body.size.y * .5f);
                Vector3 goal = _brain.State == MonsterState.Chase ? destination : destination - feet;
                _navigation.Submit(new NavigationRequest(Runner.GetPhysicsScene(), Position - feet, goal,
                    _body.size, WorldMask, 0, _home, _enemy.LeashRadius, _forceGrid), _route);
                _forceGrid = false;
                _routing = true;
                _corner = _searchTicks = 0;
            }

            if (_route.Status == RouteStatus.Searching && ++_searchTicks < Runner.TickRate)
                return true;
            if (_route.Status == RouteStatus.Found)
            {
                while (_corner < _route.Count && Distance(Position, _route.Point(_corner)) < .025f)
                    _corner++;
                if (_corner < _route.Count)
                {
                    if (StepTowards(_route.Point(_corner), speedScale)) return true;
                    _forceGrid = !_route.IsGrid;
                }
                else
                {
                    _routing = false;
                    if (StepTowards(destination, speedScale)) return true;
                }
            }
            _routing = false;
            _route.Cancel();
            _retryTick = Runner.Tick.Raw + (_forceGrid ? 1 : Runner.TickRate / 2);
            return false;
        }

        private bool StepTowards(Vector3 target, float scale)
        {
            target.y = Position.y;
            var next = Vector3.MoveTowards(Position, target, _enemy.MoveSpeed * scale * Runner.DeltaTime);
            var scene = Runner.GetPhysicsScene();
            if (next == Position || !InsideLeash(next) ||
                !GroundRoute.TryStand(scene, next, _body.size, WorldMask, _nearbyPlayers, out var ground, _playerMask.value))
                return false;
            Position = ground;
            transform.position = ground;
            return true;
        }
    }
}

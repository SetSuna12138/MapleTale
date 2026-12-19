using Game.Network;
using Game.World;
using UnityEngine;

namespace Game.Gameplay.Player
{
    internal static class MovementArbiter
    {
        internal static Vector3 Resolve(Vector3 manual, bool canMove, bool action, PathFollower follower,
            PhysicsScene scene, Vector3 feet)
        {
            if (!canMove || manual.sqrMagnitude > .0001f || action)
            {
                follower?.Stop();
                return canMove ? manual : Vector3.zero;
            }
            return follower != null && follower.Active ? follower.Next(scene, feet) : manual;
        }
    }

    internal sealed class PathFollower
    {
        private readonly CellSceneManager _cells;
        private readonly INavigationService _navigation;
        private readonly NavigationResult _result = new();
        private readonly Vector3 _body;
        private Vector3 _destination, _lastPosition, _leg;
        private int _corner, _retries, _open, _version;
        private float _radius, _lastProgress;
        private bool _intermediate, _npc, _waiting, _map;
        internal int RemainingCount => Active && !_waiting && _version == _navigation.Version
            ? Mathf.Max(0, _result.Count - _corner) : 0;
        internal Vector3 RemainingPoint(int index) => _result.Point(_corner + index);

        private bool HasEndpoint => _map && !_intermediate && _result.Count > 0;
        public Vector3 Target => HasEndpoint ? _result.Point(_result.Count - 1) : _destination;
        public bool Active { get; private set; }
        public string Message { get; private set; }

        internal PathFollower(CellSceneManager cells, CharacterController body)
        {
            _cells = cells;
            _navigation = NavigationService.For(cells);
            _body = new Vector3(body.radius * 2, body.height, body.radius * 2);
        }

        internal void Start(Vector3 destination, float radius, bool npc, bool map = false)
        {
            _destination = destination;
            _radius = radius;
            _npc = npc;
            _map = map;
            Active = true;
            Message = "正在规划路线";
            _retries = 0;
            _open = -1;
            _waiting = _intermediate = false;
            _result.Cancel();
            _lastProgress = Time.unscaledTime;
        }

        internal void Stop(string message = null)
        {
            Active = false;
            _result.Cancel();
            Message = message;
        }

        private static Vector3 Flat(Vector3 delta)
        {
            delta.y = 0;
            return delta;
        }

        private Vector3 Finish(string text)
        {
            Stop(text);
            return Vector3.zero;
        }

        internal Vector3 Next(PhysicsScene scene, Vector3 feet)
        {
            if (!_cells || _cells.HasFailed || _navigation == null)
                return Finish("导航已停止，地图不可用");
            var delta = _destination - feet;
            if (!_map && (_npc ? delta : Flat(delta)).sqrMagnitude <= _radius * _radius)
                return Finish(_npc ? "已到达，按 F 交谈" : "已到达任务区域");

            float now = Time.unscaledTime;
            if (now - _lastProgress > 30f) return Finish("导航超时，请重试");
            var state = _cells.State;
            int open = state && state.Object && state.Object.IsValid ? state.OpenThrough : 0;
            while (open > 0 && !_cells.IsReady(open)) open--;
            if (_open != open || _version != _navigation.Version)
            {
                _result.Cancel();
                _open = open;
                _version = _navigation.Version;
                _waiting = false;
                _retries = 0;
            }
            if (_intermediate && _waiting && Flat(_leg - feet).sqrMagnitude > 4)
            {
                _waiting = false;
                _result.Cancel();
            }
            if (_navigation.Building || _waiting)
            {
                Message = _waiting ? "等待前方区域开放" : "正在准备地图";
                return Vector3.zero;
            }
            if (_result.Status == RouteStatus.Idle)
            {
                _intermediate = WorldRoutePlanner.NextLeg(_cells.Route as ForestCellSeam, open,
                    _destination, out _leg);
                if (_map && !_intermediate)
                {
                    if (scene.Raycast(new Vector3(_leg.x, 193, _leg.z), Vector3.down, out var surface, 258,
                            WorldRoutePlanner.GroundMask, QueryTriggerInteraction.Ignore))
                        _leg.y = surface.point.y;
                }
                else if (_intermediate || !_npc)
                {
                    if (!scene.Raycast(_leg + Vector3.up * 8, Vector3.down, out var ground, 20,
                            WorldRoutePlanner.GroundMask, QueryTriggerInteraction.Ignore))
                        return Finish("目标附近没有可行走地面");
                    _leg.y = ground.point.y;
                }
                float tolerance = _intermediate ? 1f : Mathf.Max(.1f, _radius - .4f);
                _navigation.Submit(new NavigationRequest(scene, feet, _leg, _body,
                    WorldRoutePlanner.GroundMask, tolerance, gridOnly: _retries > 0 &&
                    Flat(_leg - feet).sqrMagnitude < 225f, allowPartial: _map), _result);
                _corner = 0;
                _lastPosition = feet;
                _lastProgress = now;
                Message = "正在规划路线";
                return Vector3.zero;
            }
            if (_result.Status == RouteStatus.Searching) return Vector3.zero;
            if (_result.Status != RouteStatus.Found) return Finish("无法到达目标，请检查路线");
            if (_map && _result.Count == 0) return Finish("已到达可通行的终点");
            if (_map && (!_intermediate || _result.Partial) && Flat(_result.Point(_result.Count - 1) - feet).sqrMagnitude <= .36f)
                return Finish(_result.Partial ? "已到达可通行的终点" : "已到达地图标记");
            if (_intermediate && !_result.Partial && Flat(_leg - feet).sqrMagnitude <= 1.44f)
            {
                _waiting = true;
                return Vector3.zero;
            }

            while (_corner < _result.Count && Flat(_result.Point(_corner) - feet).sqrMagnitude < .09f)
                _corner++;
            if (Flat(feet - _lastPosition).sqrMagnitude > .16f)
            {
                _lastPosition = feet;
                _lastProgress = now;
            }
            if (now - _lastProgress > 1.5f || _corner >= _result.Count)
            {
                if (++_retries > 2) return Finish("路线受阻，已停止导航");
                _result.Cancel();
                return Vector3.zero;
            }
            Message = _result.Partial ? "前往可通行的终点" : "自动前往中    移动可取消";
            return Flat(_result.Point(_corner) - feet).normalized;
        }
    }
}

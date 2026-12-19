using UnityEngine;

namespace Game.World
{
    // Positions are body centres. Each query belongs to one caller and one loaded physics scene.
    public sealed class GroundRoute
    {
        private const float Cell = 0.5f;
        private readonly GridSearch _search;
        private readonly GridSearch.Step _step;
        private readonly Collider[] _hits = new Collider[1];
        private PhysicsScene _scene;
        private Vector3 _origin, _size, _home;
        private float _leashSquared;
        private int _mask;

        public GroundRoute(int radiusCells = 32)
        {
            _search = new GridSearch(radiusCells);
            _step = CheckEdge;
        }

        public RouteStatus Status => _search.Status;
        internal bool TryFinishNearest() => _search.TryFinishNearest();
        public int Count => _search.Length;
        public RouteStatus Advance(int budget) => _search.Advance(budget, _step);

        public void Begin(PhysicsScene scene, Vector3 origin, Vector3 destination, Vector3 bodySize,
            int worldMask, float arrivalRadius = 0, Vector3 home = default, float leash = float.PositiveInfinity)
        {
            _scene = scene;
            _origin = origin;
            _size = bodySize;
            _mask = worldMask;
            _home = home;
            _leashSquared = leash * leash;
            Vector3 delta = (destination - origin) / Cell;
            _search.Begin(Mathf.RoundToInt(delta.x), Mathf.RoundToInt(delta.z),
                Mathf.FloorToInt(arrivalRadius / Cell), origin.y);
        }

        public Vector3 Point(int index)
        {
            _search.Point(index, out int x, out int z, out float y);
            return new Vector3(_origin.x + x * Cell, y, _origin.z + z * Cell);
        }

        private bool CheckEdge(int fromX, int fromZ, int x, int z, float fromHeight, out float height)
        {
            height = fromHeight;
            var point = new Vector3(_origin.x + x * Cell, fromHeight, _origin.z + z * Cell);
            var offset = point - _home;
            if (offset.x * offset.x + offset.z * offset.z > _leashSquared) return false;
            var mid = point + new Vector3(fromX - x, 0, fromZ - z) * (Cell * .5f);
            if (!TryStand(_scene, mid, _size, _mask, _hits, out var centre)) return false;
            point.y = centre.y;
            if (!TryStand(_scene, point, _size, _mask, _hits, out centre)) return false;
            height = centre.y;
            return true;
        }

        public static bool TryStand(PhysicsScene scene, Vector3 point, Vector3 size, int mask,
            Collider[] hits, out Vector3 centre, int extraBlockers = 0)
        {
            centre = point;
            float half = size.y * .5f;
            if (!scene.Raycast(point + Vector3.up * .4f, Vector3.down, out var hit,
                    half + .8f, mask, QueryTriggerInteraction.Ignore) || hit.normal.y < .7f) return false;
            centre.y = hit.point.y + half;
            return Mathf.Abs(centre.y - point.y) <= .35f &&
                scene.OverlapBox(centre + Vector3.up * .08f, size * .45f, hits,
                    Quaternion.identity, mask | extraBlockers, QueryTriggerInteraction.Ignore) == 0;
        }
    }
}

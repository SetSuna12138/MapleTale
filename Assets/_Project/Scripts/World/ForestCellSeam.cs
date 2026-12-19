using Game.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.World
{
    [CreateAssetMenu(menuName = "MapleTale/World/Forest Cell Seam")]
    public sealed class ForestCellSeam : ScriptableObject, ICellRoute
    {
        [SerializeField] private string[] _paths =
        {
            "Assets/_Project/Scenes/Cells/Cell_Hub_01.unity",
            "Assets/_Project/Scenes/Cells/Cell_Forest_01.unity",
            "Assets/_Project/Scenes/Cells/Cell_Forest_02.unity"
        };
        [SerializeField] private float[] _boundaries = { 256f, 768f };
        [SerializeField] private Vector3[] _spawnPoints =
        {
            new(-3f, 0.1f, 0f), new(0f, 0.1f, 0f), new(3f, 0.1f, 0f), new(6f, 0.1f, 0f)
        };
        [SerializeField, Min(0.1f)] private float _holdDistance = 0.6f;
        [SerializeField, Min(1f)] private float _prefetchDistance = 12f;
        [SerializeField, Min(1.01f)] private float _releaseMultiplier = 1.3f;
        [SerializeField] private Vector3 _landingOffset = new(0f, 2f, 4f);
        [SerializeField, Min(0.1f)] private float _sampleSpacing = 2f;
        [SerializeField, Min(0.1f)] private float _sampleDepth = 3f;
        [SerializeField] private Vector2 _forestLandingHeightRange = new(28f, 36f);
        [SerializeField] private LayerMask _groundMask = 4097;

        public int CellCount => _paths.Length;
        public string ScenePath(int cell) => _paths[cell];
        public int Capacity => _spawnPoints.Length;
        public Vector3 SpawnPoint(int slot) => _spawnPoints[slot];

        // A is cell zero. Each boundary is indexed by the cell it leads into.
        public float BoundaryZ(int cell) => _boundaries[cell - 1];
        public float HoldZ(int cell) => BoundaryZ(cell) - _holdDistance;
        public float PrefetchZ(int cell) => BoundaryZ(cell) - _prefetchDistance;
        public float ReleaseZ(int cell) => BoundaryZ(cell) - _prefetchDistance * _releaseMultiplier;

        public bool IsValid
        {
            get
            {
                if (_paths == null || CellCount != 3 || _boundaries == null || _boundaries.Length != CellCount - 1 ||
                    _spawnPoints == null || Capacity < 2 || Capacity > 4 ||
                    _holdDistance <= 0 || _prefetchDistance <= _holdDistance || _releaseMultiplier <= 1 ||
                    _landingOffset.z <= 0 || _sampleSpacing <= 0 || _sampleDepth <= 0 ||
                    !(_forestLandingHeightRange.x < _forestLandingHeightRange.y) || _groundMask.value == 0)
                    return false;

                for (int i = 0; i < CellCount; i++)
                {
                    if (string.IsNullOrWhiteSpace(_paths[i]))
                        return false;
                    for (int j = 0; j < i; j++)
                        if (_paths[i] == _paths[j])
                            return false;
                    if (i > 1 && (ReleaseZ(i) <= BoundaryZ(i - 1) ||
                                  BoundaryZ(i - 1) + _landingOffset.z >= BoundaryZ(i)))
                        return false;
                }

                for (int i = 0; i < Capacity; i++)
                {
                    if (_spawnPoints[i].z >= HoldZ(1))
                        return false;
                    for (int j = 0; j < i; j++)
                        if ((_spawnPoints[i] - _spawnPoints[j]).sqrMagnitude < 1f)
                            return false;
                }

                return true;
            }
        }

        public int CellAt(float z)
        {
            for (int i = CellCount - 1; i > 0; i--)
                if (z >= BoundaryZ(i))
                    return i;
            return 0;
        }

        public bool WantsCell(int cell, Vector3 position, Vector3 velocity, bool retained)
        {
            return retained
                ? position.z >= ReleaseZ(cell)
                : position.z >= PrefetchZ(cell) && (velocity.z > 0f || position.z >= HoldZ(cell));
        }

        public float LimitZ(int openThrough, float previousZ, float desiredZ)
        {
            int next = openThrough + 1;
            if (next >= CellCount || previousZ >= BoundaryZ(next) || desiredZ <= previousZ)
                return desiredZ;
            return Mathf.Min(desiredZ, HoldZ(next));
        }

        public bool HasLandingGround(int cell, Scene scene, RaycastHit[] hits)
        {
            var physics = scene.GetPhysicsScene();
            int count = cell == 0 ? Capacity : 3;
            float depth = cell == 0 ? _sampleDepth : _forestLandingHeightRange.y - _forestLandingHeightRange.x;
            for (int i = 0; i < count; i++)
            {
                Vector3 origin = cell == 0
                    ? SpawnPoint(i) + Vector3.up * _landingOffset.y
                    : new Vector3(_landingOffset.x + (i - 1) * _sampleSpacing,
                        _forestLandingHeightRange.y, BoundaryZ(cell) + _landingOffset.z);
                int found = physics.Raycast(origin, Vector3.down, hits, depth, _groundMask,
                    QueryTriggerInteraction.Ignore);
                bool safe = false;
                for (int hit = 0; hit < found; hit++)
                {
                    if (hits[hit].collider.gameObject.scene == scene && hits[hit].normal.y > 0.7f)
                    {
                        safe = true;
                        break;
                    }
                }
                if (!safe)
                    return false;
            }

            return true;
        }
    }
}

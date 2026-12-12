using Game.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.World
{
    [CreateAssetMenu(menuName = "MapleTale/World/Forest Cell Seam")]
    public sealed class ForestCellSeam : ScriptableObject, ICellRoute
    {
        [SerializeField, Min(1)] private int _startCellIndex = 1;
        [SerializeField] private string _nextCellPath = "Assets/_Project/Scenes/Cells/Cell_Forest_02.unity";
        [SerializeField] private Vector3[] _spawnPoints =
        {
            new(-3f, 0.1f, 0f), new(0f, 0.1f, 0f), new(3f, 0.1f, 0f), new(6f, 0.1f, 0f)
        };
        [SerializeField] private float _boundaryZ = 50f;
        [SerializeField, Min(0.1f)] private float _holdDistance = 0.6f;
        [SerializeField, Min(1f)] private float _prefetchDistance = 12f;
        [SerializeField, Min(1.01f)] private float _releaseMultiplier = 1.3f;
        [SerializeField] private Vector3 _landingOffset = new(0f, 2f, 4f);
        [SerializeField, Min(0.1f)] private float _sampleSpacing = 2f;
        [SerializeField, Min(0.1f)] private float _sampleDepth = 3f;
        [SerializeField] private LayerMask _groundMask = 1;

        public int StartCellIndex => _startCellIndex;
        public string NextCellPath => _nextCellPath;
        public int Capacity => _spawnPoints.Length;
        public float BoundaryZ => _boundaryZ;
        public float HoldZ => _boundaryZ - _holdDistance;
        public float PrefetchZ => _boundaryZ - _prefetchDistance;
        public float ReleaseZ => _boundaryZ - _prefetchDistance * _releaseMultiplier;
        public Vector3 SpawnPoint(int slot) => _spawnPoints[slot];

        public bool IsValid
        {
            get
            {
                if (_startCellIndex < 1 || string.IsNullOrWhiteSpace(_nextCellPath) ||
                    _spawnPoints == null || Capacity < 2 || Capacity > 4 ||
                    _holdDistance <= 0 || _prefetchDistance <= _holdDistance || _releaseMultiplier <= 1 ||
                    _landingOffset.z <= 0 || _sampleSpacing <= 0 || _sampleDepth <= 0 || _groundMask.value == 0)
                    return false;

                for (int i = 0; i < Capacity; i++)
                {
                    if (_spawnPoints[i].z >= HoldZ)
                        return false;
                    for (int j = 0; j < i; j++)
                        if ((_spawnPoints[i] - _spawnPoints[j]).sqrMagnitude < 1f)
                            return false;
                }

                return true;
            }
        }

        public bool WantsNextCell(Vector3 position, Vector3 velocity, bool retained)
        {
            return retained
                ? position.z >= ReleaseZ
                : position.z >= PrefetchZ && (velocity.z > 0f || position.z >= HoldZ);
        }

        public bool HasLandingGround(Scene scene, RaycastHit[] hits)
        {
            var physics = scene.GetPhysicsScene();
            for (int i = -1; i <= 1; i++)
            {
                Vector3 origin = _landingOffset + new Vector3(i * _sampleSpacing, 0f, BoundaryZ);
                int count = physics.Raycast(origin, Vector3.down, hits, _sampleDepth, _groundMask,
                    QueryTriggerInteraction.Ignore);
                bool found = false;
                for (int j = 0; j < count; j++)
                {
                    if (hits[j].collider.gameObject.scene == scene && hits[j].normal.y > 0.7f)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }

            return true;
        }
    }
}

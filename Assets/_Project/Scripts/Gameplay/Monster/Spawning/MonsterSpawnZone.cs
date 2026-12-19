using UnityEngine;

namespace Game.Gameplay.Combat
{
    [DisallowMultipleComponent]
    public sealed class MonsterSpawnZone : MonoBehaviour
    {
        [SerializeField, Min(1), Tooltip("对应 Spawn.xlsx 的 ZoneId。用 Transform 缩放设置宽、高、深，只绕 Y 轴旋转。")]
        private int _zoneId = 101;
        [SerializeField, Range(0, 32)] private int _requiredQuest;
        public int RequiredQuest => _requiredQuest;
        public int ZoneId => _zoneId;

        private void Reset() => transform.localScale = new Vector3(24, 20, 18);

        public bool Project(PhysicsScene physics, int index, out Vector3 point)
        {
            var size = transform.lossyScale;
            point = transform.position;
            if (size.x < 1.5f || size.z < 1.5f || size.y <= 0f || transform.up.y < 0.9999f) return false;
            var origin = transform.TransformPoint(new Vector3(
                ((float)SpawnRules.Sample(index, 2) - 0.5f) * (1f - 1.2f / size.x), 0.5f,
                ((float)SpawnRules.Sample(index, 3) - 0.5f) * (1f - 1.2f / size.z)));
            if (!physics.Raycast(origin, Vector3.down, out var hit, size.y, 1 << 12,
                QueryTriggerInteraction.Ignore) || hit.normal.y < 0.85f) return false;
            point = hit.point + Vector3.up * 0.5f;
            return true;
        }

        private void OnDrawGizmos()
        {
            var old = Gizmos.matrix;
            var color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.22f, 0.9f, 0.72f, 0.85f);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
            Gizmos.matrix = old;
            Gizmos.color = color;
        }
    }
}

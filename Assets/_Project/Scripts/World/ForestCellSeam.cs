using UnityEngine;

namespace Game.World
{
    public static class ForestCellSeam
    {
        public const float BoundaryZ = 50f;
        public const float HoldZ = BoundaryZ - 0.6f;
        private const float PrefetchDistance = 12f;
        private const float ReleaseDistance = PrefetchDistance * 1.3f;

        public static bool WantsNextCell(Vector3 position, Vector3 velocity, bool retained)
        {
            float remaining = BoundaryZ - position.z;
            return retained
                ? remaining <= ReleaseDistance
                : remaining <= PrefetchDistance && (velocity.z > 0f || position.z >= HoldZ);
        }
    }
}

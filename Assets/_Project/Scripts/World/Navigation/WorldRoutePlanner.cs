using UnityEngine;

namespace Game.World
{
    public static class WorldRoutePlanner
    {
        public const int GroundMask = (1 << 0) | (1 << 12);

        // The forest chain keeps the southern cells loaded. Approach the first closed seam
        // inside its prefetch band. CellSceneManager retains control of actual passage.
        public static bool NextLeg(ForestCellSeam route, int openThrough, Vector3 destination,
            out Vector3 target)
        {
            target = destination;
            if (route == null || route.CellAt(destination.z) <= openThrough) return false;
            int next = openThrough + 1;
            target = new Vector3(0, 32, (route.PrefetchZ(next) + route.HoldZ(next)) * .5f);
            return true;
        }
    }
}

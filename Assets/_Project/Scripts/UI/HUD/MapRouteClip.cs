using UnityEngine;

namespace Game.UI
{
    internal static class MapRouteClip
    {
        // Intersect the segment's parameter interval with each viewport slab.
        internal static bool TryClip(ref Vector2 start, ref Vector2 end, Vector2 extent)
        {
            if (extent.x <= 0 || extent.y <= 0) return false;
            var delta = end - start;
            float enter = 0, exit = 1;
            if (!Intersect(start.x, delta.x, extent.x, ref enter, ref exit) ||
                !Intersect(start.y, delta.y, extent.y, ref enter, ref exit)) return false;
            end = start + delta * exit;
            start += delta * enter;
            return (end - start).sqrMagnitude > .001f;
        }

        private static bool Intersect(float origin, float delta, float half, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < .00001f) return Mathf.Abs(origin) <= half;
            float a = (-half - origin) / delta;
            float b = (half - origin) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter < exit;
        }
    }
}

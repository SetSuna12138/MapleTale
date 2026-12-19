using UnityEngine;

namespace Game.UI
{
    // North is +Z. Bounds are half-open so a shared edge has one owner.
    public readonly struct MinimapRegion
    {
        public static readonly MinimapRegion Hub = new("Cell_Hub_01", "枫木村", 0, "Hub/Map_Hub");
        public static readonly MinimapRegion Forest = new("Cell_Forest_01", "巨树森林", 512, "Forest/Map_Forest_01");
        public readonly string SceneName;
        public readonly string Label;
        public readonly string AssetPath;
        public readonly Rect Bounds;

        private MinimapRegion(string sceneName, string label, float centreZ, string asset)
        {
            SceneName = sceneName;
            Label = label;
            AssetPath = "Assets/_Project/World/" + asset + ".png";
            Bounds = new Rect(-256, centreZ - 256, 512, 512);
        }

        public static bool ProjectQuest(Vector2 delta, Vector2 extent, bool focused, out Vector2 point)
        {
            point = delta;
            if (extent.x <= 0 || extent.y <= 0) return false;
            float ratio = Mathf.Max(Mathf.Abs(delta.x) / extent.x, Mathf.Abs(delta.y) / extent.y);
            if (ratio <= 1) return true;
            if (!focused) return false;
            point /= ratio;
            return true;
        }

        public bool Project(Rect view, out Rect anchors, out Rect uv)
        {
            anchors = uv = default;
            if (!Bounds.Overlaps(view)) return false;
            var min = Vector2.Max(view.min, Bounds.min);
            var max = Vector2.Min(view.max, Bounds.max);
            var size = max - min;
            anchors = new Rect((min - view.min) / view.size, size / view.size);
            uv = new Rect((min - Bounds.min) / Bounds.size, size / Bounds.size);
            return true;
        }
    }
}

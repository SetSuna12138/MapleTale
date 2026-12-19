using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class MinimapSymbols : MaskableGraphic
    {
        private readonly List<IMapPoint> _markers = new();
        private Vector2 _centre;
        private float _scale;
        private float _yaw;
        private static readonly Color32 Edge = new(38, 27, 26, 255);

        internal void Refresh(IMapPointRegistry registry)
        {
            _markers.Clear();
            if (registry != null)
                foreach (var p in registry.Points)
                    if (p.SceneName == "Cell_Hub_01" && p.ShowOnMiniMap)
                        _markers.Add(p);
            SetVerticesDirty();
        }

        internal void SetView(Vector2 centre, float scale, float yaw)
        {
            if (_centre == centre && _scale == scale && _yaw == yaw) return;
            _centre = centre;
            _scale = scale;
            _yaw = yaw;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var limit = rectTransform.rect.size * 0.5f - Vector2.one * 8;
            foreach (var marker in _markers)
            {
                var world = marker.Position;
                var p = (new Vector2(world.x, world.z) - _centre) * _scale;
                if (Mathf.Abs(p.x) > limit.x || Mathf.Abs(p.y) > limit.y) continue;
                Color32 fill = marker.Kind switch
                {
                    MapPointKind.Shop => new Color32(128, 249, 146, 255),
                    MapPointKind.Npc => new Color32(255, 220, 84, 255),
                    MapPointKind.MonsterZone => new Color32(255, 88, 73, 255),
                    MapPointKind.AreaEntrance or MapPointKind.Portal => new Color32(255, 151, 60, 255),
                    MapPointKind.Quest => new Color32(222, 141, 255, 255),
                    _ => new Color32(255, 249, 220, 255)
                };
                Diamond(vh, p, 7, Edge);
                Diamond(vh, p, 4.8f, fill);
            }
            float angle = _yaw * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Arrow(vh, forward, 12, Edge);
            Arrow(vh, forward, 8, new Color32(73, 222, 255, 255));
        }

        private static void Diamond(VertexHelper v, Vector2 p, float r, Color32 c)
        {
            int i = v.currentVertCount;
            v.AddVert(p + Vector2.up * r, c, Vector2.zero);
            v.AddVert(p + Vector2.right * r, c, Vector2.zero);
            v.AddVert(p + Vector2.down * r, c, Vector2.zero);
            v.AddVert(p + Vector2.left * r, c, Vector2.zero);
            v.AddTriangle(i, i+1, i+2);
            v.AddTriangle(i, i+2, i+3);
        }

        private static void Arrow(VertexHelper v, Vector2 dir, float r, Color32 c)
        {
            int i = v.currentVertCount;
            var side = new Vector2(dir.y, -dir.x);
            v.AddVert(dir * r, c, Vector2.zero);
            v.AddVert((side - dir) * (r * 0.72f), c, Vector2.zero);
            v.AddVert((-side - dir) * (r * 0.72f), c, Vector2.zero);
            v.AddTriangle(i, i+1, i+2);
        }
    }
}

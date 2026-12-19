using System.Collections.Generic;
using Game.Core;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class MinimapSymbols : MaskableGraphic
    {
        private readonly List<IMapPoint> _markers = new();
        private readonly List<Vector2> _route = new(128);
        private Vector2 _centre;
        private float _scale;
        private float _yaw;
        private Vector2 _player;
        private Vector2? _destination;
        private static readonly Color32 Edge = new(38, 27, 26, 255);

        internal void Refresh(IMapPointRegistry registry)
        {
            _markers.Clear();
            if (registry != null)
                foreach (var p in registry.Points)
                    if (p.ShowOnMiniMap && (p.SceneName == MinimapRegion.Hub.SceneName ||
                        p.SceneName == MinimapRegion.Forest.SceneName))
                        _markers.Add(p);
            SetVerticesDirty();
        }

        internal void SetView(Vector2 centre, float scale, float yaw, Vector2? player = null, NetworkPlayerMotor motor = null)
        {
            var destination = MinimapView.Destination(motor);
            int count = motor ? motor.NavigationPointCount : 0;
            bool changed = _route.Count != count;
            if (_route.Count > count) _route.RemoveRange(count, _route.Count - count);
            for (int i = 0; i < count; i++)
            {
                var point = motor.NavigationPoint(i);
                var xz = new Vector2(point.x, point.z);
                if (i == _route.Count) _route.Add(xz);
                else if (_route[i] != xz)
                {
                    changed = true;
                    _route[i] = xz;
                }
            }
            var offset = ((player ?? centre) - centre) * scale;
            if (!changed && _centre == centre && _scale == scale && _yaw == yaw && _player == offset && _destination == destination) return;
            _player = offset;
            _destination = destination;
            _centre = centre;
            _scale = scale;
            _yaw = yaw;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var limit = rectTransform.rect.size * 0.5f - Vector2.one * 8;
            if (_route.Count > 0)
            {
                // Draw the full outline first so adjacent corners share a continuous stroke.
                DrawRoute(vh, limit + Vector2.one * 4, 3.5f, Edge);
                DrawRoute(vh, limit + Vector2.one * 4, 2f, new Color32(255, 194, 66, 255));
            }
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
            if (_destination.HasValue && MinimapRegion.ProjectQuest((_destination.Value - _centre) * _scale,
                    limit - Vector2.one * 4, true, out var goal))
            {
                Diamond(vh, goal, 12, Edge);
                Diamond(vh, goal, 10, new Color32(255, 133, 41, 255));
                Diamond(vh, goal, 5, new Color32(255, 251, 214, 255));
            }
            if (Mathf.Abs(_player.x) > limit.x || Mathf.Abs(_player.y) > limit.y) return;
            float angle = _yaw * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Arrow(vh, forward, 12, Edge);
            Arrow(vh, forward, 8, new Color32(73, 222, 255, 255));
        }

        private void DrawRoute(VertexHelper vh, Vector2 extent, float halfWidth, Color32 color)
        {
            var previous = _player;
            for (int i = 0; i < _route.Count; i++)
            {
                var start = previous;
                previous = (_route[i] - _centre) * _scale;
                var end = previous;
                if (!MapRouteClip.TryClip(ref start, ref end, extent)) continue;
                var along = (end - start).normalized * halfWidth;
                var side = new Vector2(-along.y, along.x);
                start -= along * .5f;
                end += along * .5f;
                int first = vh.currentVertCount;
                vh.AddVert(start + side, color, Vector2.zero);
                vh.AddVert(end + side, color, Vector2.zero);
                vh.AddVert(end - side, color, Vector2.zero);
                vh.AddVert(start - side, color, Vector2.zero);
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }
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

        private void Arrow(VertexHelper v, Vector2 dir, float r, Color32 c)
        {
            int i = v.currentVertCount;
            var side = new Vector2(dir.y, -dir.x);
            v.AddVert(_player + dir * r, c, Vector2.zero);
            v.AddVert(_player + (side - dir) * (r * 0.72f), c, Vector2.zero);
            v.AddVert(_player + (-side - dir) * (r * 0.72f), c, Vector2.zero);
            v.AddTriangle(i, i+1, i+2);
        }
    }
}

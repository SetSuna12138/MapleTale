using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class RedDotGraphic : MaskableGraphic
    {
        private RedDotNode _node;

        internal static RedDotGraphic Attach(Transform owner, RedDotNode node, float size = 15f)
        {
            var go = new GameObject("Red dot", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = owner.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(owner, false);
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = new Vector2(-size * .6f, -size * .6f);
            go.SetActive(false);
            var dot = go.AddComponent<RedDotGraphic>();
            dot.raycastTarget = false;
            dot._node = node;
            go.SetActive(true);
            return dot;
        }

        internal void Bind(RedDotNode node)
        {
            if (_node == node) return;
            if (_node != null) _node.Changed -= Show;
            _node = node;
            if (isActiveAndEnabled && node != null) node.Changed += Show;
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_node == null) return;
            _node.Changed += Show;
            Show(_node.Visible);
        }

        protected override void OnDisable()
        {
            if (_node != null) _node.Changed -= Show;
            base.OnDisable();
        }

        private void Show(bool visible)
        {
            // Keep the behaviour subscribed while the indicator is hidden.
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_node == null || !_node.Visible) return;
            float r = rectTransform.rect.width * .5f;
            Disc(vh, Vector2.zero, r, new Color32(83, 30, 19, 255));
            Disc(vh, Vector2.zero, r * .82f, new Color32(246, 53, 50, 255));
            Disc(vh, new Vector2(-.24f, .28f) * r, r * .19f, new Color32(255, 194, 156, 255));
        }

        private static void Disc(VertexHelper vh, Vector2 centre, float radius, Color32 tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(centre, tint, Vector2.zero);
            for (int i = 0; i <= 20; i++)
            {
                float a = i * Mathf.PI / 10;
                vh.AddVert(centre + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius, tint, Vector2.zero);
                if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}

using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // Top-level navigation shows a count only when more than one entry needs attention.
    public sealed class RedDotView : MonoBehaviour
    {
        private RedDotNode _node;
        private Text _label;

        internal static void Attach(Transform owner, RedDotNode node)
        {
            var fontSource = owner.GetComponentInChildren<Text>(true);
            var dot = RedDotGraphic.Attach(owner, node, 24);
            if (!fontSource) return;
            var go = new GameObject("Count", typeof(RectTransform), typeof(Text));
            go.layer = owner.gameObject.layer;
            go.SetActive(false);
            var label = go.GetComponent<Text>();
            var rect = label.rectTransform;
            rect.SetParent(dot.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            label.font = fontSource.font;
            label.fontSize = 15;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var view = go.AddComponent<RedDotView>();
            view._node = node;
            view._label = label;
            go.SetActive(true);
        }

        private void OnEnable()
        {
            if (_node == null) return;
            _node.CountChanged += Refresh;
            Refresh(_node.Count);
        }

        private void OnDisable()
        {
            if (_node != null) _node.CountChanged -= Refresh;
        }

        private void Refresh(int count)
        {
            _label.fontSize = count > 99 ? 10 : 14;
            _label.text = count < 2 ? "" : count > 99 ? "99+" : count.ToString();
        }
    }
}

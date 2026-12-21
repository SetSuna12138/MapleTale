using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class ForestKingCaption
    {
        private readonly GameObject _root;
        private readonly CanvasGroup _group;
        private readonly Text _line;
        private readonly Text _speaker;

        public ForestKingCaption(Scene scene, Font font)
        {
            // 独立于演出隐藏的 Entry Canvas，不接收点击，也不创建 EventSystem。
            _root = new GameObject("Forest King Subtitles", typeof(RectTransform));
            _root.SetActive(false);
            SceneManager.MoveGameObjectToScene(_root, scene);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .75f;
            _group = _root.AddComponent<CanvasGroup>();
            _group.interactable = _group.blocksRaycasts = false;
            _speaker = Label("Speaker", font, 28, 197f);
            _line = Label("Voice", font, 43, 135f);
        }

        private Text Label(string name, Font font, int size, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_root.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, height);
            rect.sizeDelta = new Vector2(960, 80);
            var label = go.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(.015f, .045f, .035f, .96f);
            outline.effectDistance = new Vector2(2, -2);
            return label;
        }

        public void Present(float time)
        {
            bool dragon = time >= 32.4f;
            float start = dragon ? 32.4f : 27.94f;
            float end = dragon ? 34.85f : 32.1f;
            if (time < start || time >= end) { Hide(); return; }
            _speaker.text = dragon ? "古龙" : "森域之王";
            _speaker.color = dragon ? new Color(1f, .52f, .39f) : new Color(1f, .89f, .57f);
            _line.text = dragon ? "……找到你了。" : time < 29.45f ? "退下。" : "这里还轮不到你。";
            _group.alpha = Mathf.Clamp01(Mathf.Min((time - start) / .1f, (end - time) / .34f));
            if (!_root.activeSelf) _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root && _root.activeSelf) _root.SetActive(false);
        }

        public void Dispose()
        {
            if (_root) Object.Destroy(_root);
        }
    }
}

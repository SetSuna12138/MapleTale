using Game.Core;
using Game.Gameplay;
using Game.Gameplay.Player;
using Game.Gameplay.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class SessionLoadingView : MonoBehaviour
    {
        private readonly Image[] _diamonds = new Image[5];
        private CanvasGroup _group, _hudGroup;
        private GameObject _backdrop, _hud;
        private CharacterStats _stats;
        private Text _caption;
        private Button _back;
        private IInputContextStack _input;
        private InputContextHandle _block;
        private LocalPlayerAnchor _anchor;
        private Transform _target;
        private NetworkPlayerMotor _motor;
        private float _connectedAt, _stableTime;
        private bool _waiting;

        internal static SessionLoadingView Create(Transform parent, GameObject backdrop, GameObject hud, Font font, Button leave)
        {
            var root = new GameObject("Session Loading", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasGroup), typeof(GraphicRaycaster));
            root.SetActive(false);
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var canvas = root.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = (int)UILayer.System * 100 + 90;
            var view = root.AddComponent<SessionLoadingView>();
            view._group = root.GetComponent<CanvasGroup>();

            view._backdrop = backdrop;
            view._hud = hud;
            // Reuse the entry texture in a single tinted pass, without cloning the menu hierarchy.
            var source = backdrop.GetComponentInChildren<RawImage>(true);
            var art = Element<RawImage>(root.transform, "Forest");
            art.texture = source.texture;
            art.color = new Color32(118, 112, 104, 255);
            art.raycastTarget = true;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)source.texture.width / source.texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            view._caption = Label(root.transform, font, 28, 135);
            for (int i = 0; i < view._diamonds.Length; i++)
            {
                var gem = Element<Image>(root.transform, "Spark");
                Bottom(gem.rectTransform, 12, 12, 98);
                gem.rectTransform.anchoredPosition += new Vector2((i - 2) * 32, 0);
                gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                view._diamonds[i] = gem;
            }
            var back = Element<Image>(root.transform, "Return");
            Bottom(back.rectTransform, 200, 46, 40);
            back.color = new Color32(57, 36, 25, 245);
            view._back = WindowButton.Bind(back.transform, () =>
            {
                if (!leave.interactable) return;
                view._back.interactable = false;
                leave.onClick.Invoke();
            });
            var text = Label(back.transform, font, 20, 23);
            text.text = "返回房间选择";
            return view;
        }

        private static T Element<T>(Transform parent, string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private static void Bottom(RectTransform rect, float width, float height, float y)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, y);
        }

        private static Text Label(Transform parent, Font font, int size, float y)
        {
            var text = Element<Text>(parent, "Caption");
            Bottom(text.rectTransform, 540, 44, y);
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(255, 235, 190, 255);
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            return text;
        }

        internal void Show()
        {
            if (gameObject.activeSelf) return;
            _waiting = false;
            if (!_hud.TryGetComponent(out _hudGroup))
                _hudGroup = _hud.AddComponent<CanvasGroup>();
            _hudGroup.alpha = 0;
            _hudGroup.blocksRaycasts = false;
            _stableTime = 0;
            _target = null;
            _motor = null;
            _group.alpha = 1;
            _caption.text = "正在连接房间";
            _back.gameObject.SetActive(false);
            _back.interactable = true;
            _anchor = Services.Get<LocalPlayerAnchor>();
            _input = Services.Get<IInputContextStack>();
            _block = _input.Push(new InputContext(InputCapability.None, InputCapability.All, CursorPolicy.Visible));
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            _backdrop.SetActive(false);
        }

        internal void WaitForPlayer()
        {
            // GameplayCursor pushes its context when the HUD opens. Keep loading on top.
            _input.Remove(_block);
            _block = _input.Push(new InputContext(InputCapability.UIPointer,
                InputCapability.All & ~InputCapability.UIPointer, CursorPolicy.Visible));
            _stats = Services.Get<CharacterStats>();
            _connectedAt = Time.unscaledTime;
            _caption.text = "正在进入世界";
            _waiting = true;
        }

        internal void Hide()
        {
            if (!gameObject.activeSelf) return;
            _backdrop.SetActive(!_hud.activeSelf);
            _hudGroup.alpha = 1;
            _hudGroup.blocksRaycasts = true;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _input?.Remove(_block);
            _input = null;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _diamonds.Length; i++)
            {
                float pulse = .5f + .5f * Mathf.Cos(now * 5f - i * 1.15f);
                var gem = _diamonds[i];
                gem.color = new Color(1, .76f + .14f * pulse, .38f, .35f + .65f * pulse);
                gem.rectTransform.localScale = Vector3.one * (.7f + .55f * pulse);
            }
            if (!_waiting) return;
            var target = _anchor.Target;
            if (target != _target)
            {
                _target = target;
                _motor = target ? target.GetComponent<NetworkPlayerMotor>() : null;
            }
            if (!target || !_motor || !_motor.EntrySceneReady || !_stats.IsBound)
            {
                _stableTime = 0;
                _group.alpha = 1;
                _hudGroup.alpha = 0;
                if (now - _connectedAt > 15f && !_back.gameObject.activeSelf)
                {
                    _caption.text = "仍在等待地图和角色加载";
                    _back.gameObject.SetActive(true);
                }
                return;
            }

            if (_back.gameObject.activeSelf)
            {
                _back.gameObject.SetActive(false);
                _caption.text = "正在进入世界";
            }
            // Start the HUD behind the curtain and give its bindings a full frame.
            if (!_hud.activeSelf)
            {
                _hud.SetActive(true);
                return;
            }
            _stableTime += Mathf.Min(.05f, Time.unscaledDeltaTime);
            float fade = Mathf.InverseLerp(.08f, .32f, _stableTime);
            _group.alpha = 1 - Mathf.SmoothStep(0, 1, fade);
            _hudGroup.alpha = 1 - _group.alpha;
            if (fade >= 1) Hide();
        }
    }
}

using Game.Core;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class AreaMapView : MonoBehaviour, IPointerClickHandler, IScrollHandler, IDragHandler
    {
        private const float Size = 760;
        private RectTransform _rect;
        private RawImage _hub, _forest;
        private MinimapSymbols _symbols;
        private IMapPointRegistry _points;
        private NetworkPlayerMotor _motor;
        private Font _font;
        private Text _hint;
        private Vector2 _centre;
        private float _width;
        private float Scale => Size / _width;
        private const string Help = "点击前往    ·    滚轮缩放    ·    拖动地图    ·    橙色标记为目的地";

        internal static AreaMapView Create(Transform parent, Font font, Texture2D hub, Texture2D forest,
            IMapPointRegistry points)
        {
            var go = new GameObject("Area Map", typeof(RectTransform));
            go.SetActive(false);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.AddComponent<UIPanel>().ConfigureInventory();
            var map = go.AddComponent<AreaMapView>();
            map._rect = (RectTransform)go.transform;
            map._rect.sizeDelta = Vector2.one * Size;
            map._font = font;
            map._points = points;
            go.AddComponent<Image>().color = new Color(.09f, .13f, .13f);
            map._hub = map.Layer<RawImage>("Hub");
            map._hub.texture = hub;
            map._forest = map.Layer<RawImage>("Forest");
            map._forest.texture = forest;
            map._symbols = map.Layer<MinimapSymbols>("Markers");
            map.Bar("Header", 413, 66);
            map.Bar("Footer", -406, 52);
            map.Button("枫木村", -302, 128, () => map.Frame(MinimapRegion.Hub.Bounds.center, 512), UISound.Tab);
            map.Button("巨树森林", -158, 144, () => map.Frame(MinimapRegion.Forest.Bounds.center, 512), UISound.Tab);
            map.Button("定位自己", -6, 144, map.Focus, UISound.MapPin);
            map.Button("停止导航", 146, 144, () => { map._motor.CancelNavigation(); map.Close(); }, UISound.Cancel);
            map.Button("关闭", 296, 132, map.Close);
            map._hint = map.Label(go.transform, Help);
            map._hint.rectTransform.anchoredPosition = new Vector2(0, -406);
            map._hint.rectTransform.sizeDelta = new Vector2(748, 48);
            return map;
        }

        private T Layer<T>(string label) where T : Graphic
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private void Bar(string label, float y, float height)
        {
            var bar = Layer<Image>(label);
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = Vector2.one * .5f;
            bar.rectTransform.sizeDelta = new Vector2(Size, height);
            bar.rectTransform.anchoredPosition = new Vector2(0, y);
            bar.color = new Color(.13f, .10f, .09f, .99f);
            bar.raycastTarget = true;
        }

        private Text Label(Transform parent, string value)
        {
            var text = Layer<Text>("Label");
            text.transform.SetParent(parent, false);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = _font;
            text.fontSize = 20;
            text.color = new Color(1f, .85f, .58f);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            return text;
        }

        private void Button(string name, float x, float width, UnityEngine.Events.UnityAction click, UISound sound = UISound.Click)
        {
            var image = Layer<Image>(name);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(width, 44);
            rect.anchoredPosition = new Vector2(x, 413);
            image.color = new Color(.3f, .22f, .16f);
            Label(rect, name);
            WindowButton.Bind(rect, click, sound);
        }

        internal void Open(NetworkPlayerMotor motor)
        {
            _motor = motor;
            _hint.text = Help;
            Focus();
            gameObject.SetActive(true);
            GetComponent<UIPanel>().BringToFront();
        }

        internal void Close() => gameObject.SetActive(false);

        private void OnEnable()
        {
            _points.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => _points.Changed -= Refresh;
        private void Refresh() => _symbols.Refresh(_points);

        private void Focus()
        {
            var pos = _motor.transform.position;
            Frame(new Vector2(pos.x, pos.z), 160);
        }

        private void Frame(Vector2 centre, float width)
        {
            _width = Mathf.Clamp(width, 48, 512);
            float half = _width * .5f;
            _centre = new Vector2(Mathf.Clamp(centre.x, -256 + half, 256 - half),
                Mathf.Clamp(centre.y, -256 + half, 768 - half));
            var view = new Rect(_centre - Vector2.one * half, Vector2.one * _width);
            MinimapView.DrawRegion(_hub, MinimapRegion.Hub, view);
            MinimapView.DrawRegion(_forest, MinimapRegion.Forest, view);
        }

        private void LateUpdate()
        {
            if (!_motor) { Close(); return; }
            var size = ((RectTransform)_rect.parent).rect.size;
            _rect.localScale = Vector3.one * Mathf.Min(1, Mathf.Min(size.x / 800f, size.y / 930f));
            var pos = _motor.transform.position;
            _symbols.SetView(_centre, Scale, _motor.transform.eulerAngles.y, new Vector2(pos.x, pos.z),
                _motor);
        }

        private bool Local(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.position, e.pressEventCamera, out local)
            && _rect.rect.Contains(local);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || e.dragging || !_motor || !Local(e, out var local)) return;
            var point = _centre + local / Scale;
            if ((MinimapRegion.Hub.Bounds.Contains(point) && _hub.texture) ||
                (MinimapRegion.Forest.Bounds.Contains(point) && _forest.texture))
            {
                if (_motor.NavigateToMap(point))
                {
                    UISounds.Queue(UISound.MapPin);
                    Close();
                }
                else
                {
                    UISounds.Queue(UISound.Error);
                    _hint.text = "当前无法移动";
                }
            }
            else UISounds.Queue(UISound.Error);
        }

        public void OnDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            if (!Local(e, out var local) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rect, e.position - e.delta, e.pressEventCamera, out var previous)) return;
            Frame(_centre - (local - previous) / Scale, _width);
        }

        public void OnScroll(PointerEventData e)
        {
            if (!Local(e, out var local)) return;
            float width = Mathf.Clamp(_width * (e.scrollDelta.y > 0 ? .8f : 1.25f), 48, 512);
            Frame(_centre + local * ((_width - width) / Size), width);
        }
    }
}

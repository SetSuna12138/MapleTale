using Game.Core;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class MinimapView : MonoBehaviour
    {
        [SerializeField] private Texture2D _map;
        [SerializeField] private Text _message;
        [SerializeField] private Text _coordinates;
        [SerializeField] private Text _location;
        [SerializeField, Range(50, 200)] private float _widthMetres = 100;
        private LocalPlayerAnchor _local;
        private IMapPointRegistry _points;
        private RectTransform _slot;
        private RawImage _terrain;
        private MinimapSymbols _symbols;
        private Vector2Int _last;
        private string _title;

        private void Awake()
        {
            _title = _location.text;
            _slot = (RectTransform)transform;
            _terrain = Layer<RawImage>("Terrain");
            _terrain.texture = _map;
            _symbols = Layer<MinimapSymbols>("Map points and player");
            _coordinates.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -1);
            _coordinates.fontSize = 17;
        }

        private T Layer<T>(string label) where T : Graphic
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer));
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

        private void OnEnable()
        {
            _local = Services.Get<LocalPlayerAnchor>();
            _points = Services.Get<IMapPointRegistry>();
            _points.Changed += Refresh;
            Refresh();
            _last = new Vector2Int(int.MinValue, int.MinValue);
        }

        private void Refresh() => _symbols.Refresh(_points);

        private void OnDisable()
        {
            if (_points != null) _points.Changed -= Refresh;
            _symbols.Refresh(null);
        }

        private void LateUpdate()
        {
            var player = _local.Target;
            bool ready = player != null;
            var pos = ready ? player.position : Vector3.zero;
            var centre = new Vector2(pos.x, pos.z);
            bool inside = Mathf.Abs(pos.x) <= 256 && Mathf.Abs(pos.z) <= 256;
            bool visible = ready && inside && _map != null;
            _message.enabled = !visible;
            _coordinates.enabled = ready;
            _terrain.enabled = _symbols.enabled = visible;
            _location.text = inside ? _title : "主城外";
            if (!visible)
                _message.text = ready ? "暂无区域地图" : "等待角色进入";
            if (!ready) return;

            var cell = Vector2Int.RoundToInt(centre);
            if (cell != _last)
            {
                _last = cell;
                _coordinates.text = $"X {cell.x}   Z {cell.y}";
            }
            if (!visible || _slot.rect.width <= 0) return;

            float scale = _slot.rect.width / _widthMetres;
            var size = _slot.rect.size / scale;
            var view = new Rect(centre - size * 0.5f, size);
            var min = Vector2.Max(view.min, Vector2.one * -256f);
            var max = Vector2.Min(view.max, Vector2.one * 256f);
            var rect = _terrain.rectTransform;
            Vector2 bottomLeft = (min - view.min) * scale;
            Vector2 topRight = (max - view.max) * scale;
            if (rect.offsetMin != bottomLeft) rect.offsetMin = bottomLeft;
            if (rect.offsetMax != topRight) rect.offsetMax = topRight;
            _terrain.uvRect = new Rect(min / 512f + Vector2.one * 0.5f, (max - min) / 512f);
            _symbols.SetView(centre, scale, player.eulerAngles.y);
        }
    }
}

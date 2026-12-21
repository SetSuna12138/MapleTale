using System.Collections.Generic;
using Game.Core.Config;
using Game.Core;
using Game.Gameplay;
using Game.Gameplay.Player;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class MinimapView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Texture2D _map;
        [SerializeField] private Texture2D _forestMap;
        [SerializeField] private Text _message;
        [SerializeField] private Text _coordinates;
        [SerializeField] private Text _location;
        [SerializeField] private Image _weatherSun;
        [SerializeField] private RawImage _weatherIcon;
        [SerializeField] private Text _clock;

        public void SetClock(int minute) => _clock.text = $"{minute / 60:00}:{minute % 60:00}";

        public void SetWeather(string state)
        {
            // Normalized square crops in UI_Weather, with the origin at bottom left.
            var crop = state switch
            {
                "阴" => new Rect(.032f, .498f, .448f, .448f),
                "雨" => new Rect(.553f, .531f, .39f, .39f),
                "雾" => new Rect(.032f, .014f, .454f, .454f),
                "月" => new Rect(.532f, .047f, .41f, .41f),
                _ => default
            };
            _weatherSun.enabled = crop.width == 0;
            _weatherIcon.enabled = crop.width > 0;
            _weatherIcon.uvRect = crop;
        }
        [SerializeField, Range(50, 200)] private float _widthMetres = 100;
        private LocalPlayerAnchor _local;
        private AreaMapView _large;
        private Transform _tracked;
        private NetworkPlayerMotor _motor;

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !_motor ||
                !Services.Get<IInputContextStack>().IsAllowed(InputCapability.Shortcut)) return;
            if (!_large)
                _large = AreaMapView.Create(GetComponentInParent<Canvas>().rootCanvas.transform,
                    _coordinates.font, _map, _forestMap, _points);
            _large.Open(_motor);
        }

        internal static Vector2? Destination(NetworkPlayerMotor motor)
        {
            if (!motor || !motor.IsNavigating) return null;
            var p = motor.NavigationTarget;
            return new Vector2(p.x, p.z);
        }
        private IMapPointRegistry _points;
        private RectTransform _slot;
        private RawImage _terrain;
        private RawImage _forest;
        private MinimapSymbols _symbols;
        private Vector2Int _last;

        private readonly List<Text> _badges = new();
        private readonly List<Vector2> _targets = new();
        private int _focused = -1;

        internal void SetQuests(Dictionary<int, string> marks, int focus, Vector2? location)
        {
            _targets.Clear();
            _focused = -1;
            void Add(Vector2 position, string symbol, bool selected)
            {
                int index = _targets.Count;
                if (index == _badges.Count)
                {
                    var badge = Layer<Text>("Quest target");
                    badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = Vector2.one * .5f;
                    badge.rectTransform.sizeDelta = new Vector2(32, 36);
                    badge.font = _coordinates.font;
                    badge.fontStyle = FontStyle.Bold;
                    badge.alignment = TextAnchor.MiddleCenter;
                    badge.color = new Color(1, .86f, .24f);
                    badge.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
                    _badges.Add(badge);
                }
                var label = _badges[index];
                label.text = symbol;
                label.fontSize = selected ? 27 : 21;
                label.enabled = false;
                if (selected) _focused = index;
                _targets.Add(position);
            }
            foreach (var pair in marks)
            {
                var pos = Services.Get<IConfigService>().Tables.TbNpc.Get(pair.Key).Position;
                Add(new Vector2(pos.X, pos.Z), pair.Value, pair.Key == focus);
            }
            if (location.HasValue) Add(location.Value, "◎", true);
            for (int i = _targets.Count; i < _badges.Count; i++) _badges[i].enabled = false;
        }

        private void DrawQuests(Vector2 centre, float scale)
        {
            var extent = _slot.rect.size * .5f - new Vector2(14, 18);
            for (int i = 0; i < _targets.Count; i++)
            {
                var badge = _badges[i];
                badge.enabled = MinimapRegion.ProjectQuest((_targets[i] - centre) * scale,
                    extent, i == _focused, out var point);
                if (badge.enabled)
                {
                    point.y = Mathf.Min(extent.y, point.y + 13);
                    badge.rectTransform.anchoredPosition = point;
                }
            }
        }

        private void Awake()
        {
            _slot = (RectTransform)transform;
            _terrain = Layer<RawImage>("Terrain");
            _terrain.raycastTarget = true;
            _terrain.texture = _map;
            _forest = Layer<RawImage>("Forest 01");
            _forest.raycastTarget = true;
            _forest.texture = _forestMap;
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
            if (_large) _large.Close();
        }

        private void OnDestroy()
        {
            if (_large) Destroy(_large.gameObject);
        }

        private void LateUpdate()
        {
            var player = _local.Target;
            if (!ReferenceEquals(_tracked, player))
            {
                _tracked = player;
                _motor = player ? player.GetComponent<NetworkPlayerMotor>() : null;
            }
            bool ready = player != null;
            var pos = ready ? player.position : Vector3.zero;
            var centre = new Vector2(pos.x, pos.z);
            bool hub = MinimapRegion.Hub.Bounds.Contains(centre);
            bool forest = MinimapRegion.Forest.Bounds.Contains(centre);
            bool visible = ready && (hub && _map != null || forest && _forestMap != null);
            _message.enabled = !visible;
            _coordinates.enabled = ready;
            _symbols.enabled = visible;
            _location.text = !ready ? "定位中" : hub ? MinimapRegion.Hub.Label :
                forest ? MinimapRegion.Forest.Label : "未知区域";
            if (!visible)
            {
                _terrain.enabled = _forest.enabled = false;
                for (int i = 0; i < _targets.Count; i++) _badges[i].enabled = false;
                _message.text = ready ? "暂无区域地图" : "等待角色进入";
            }
            if (!ready) return;

            var cell = Vector2Int.RoundToInt(centre);
            if (cell != _last)
            {
                _last = cell;
                _coordinates.text = $"X {cell.x}   Z {cell.y}";
            }
            if (!visible || _slot.rect.width <= 0 || _slot.rect.height <= 0) return;

            float scale = _slot.rect.width / _widthMetres;
            var size = _slot.rect.size / scale;
            var view = new Rect(centre - size * 0.5f, size);
            DrawRegion(_terrain, MinimapRegion.Hub, view);
            DrawRegion(_forest, MinimapRegion.Forest, view);
            _symbols.SetView(centre, scale, player.eulerAngles.y, motor: _motor);
            DrawQuests(centre, scale);
        }
        internal static void DrawRegion(RawImage layer, MinimapRegion region, Rect view)
        {
            if (layer.texture == null || !region.Project(view, out var anchors, out var uv))
            {
                layer.enabled = false;
                return;
            }
            var rect = layer.rectTransform;
            rect.anchorMin = anchors.min;
            rect.anchorMax = anchors.max;
            layer.uvRect = uv;
            layer.enabled = true;
        }
    }
}

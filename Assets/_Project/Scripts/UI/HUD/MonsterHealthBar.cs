using Game.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Canvas))]
    [DefaultExecutionOrder(10000)]
    public sealed class MonsterHealthBar : MonoBehaviour
    {
        [SerializeField] private Text _name;
        [SerializeField] private Text _healthValue;
        [SerializeField] private RectTransform _fill;
        [SerializeField, Min(0)] private float _gap = 0.22f;

        private NetworkMonster _monster;
        private BoxCollider _body;
        private FieldMonsterSkin _skin;
        private Canvas _canvas;
        private int _lastHp = -1;
        private int _lastMax;
        private Vector3 _baseScale;

        private void Awake()
        {
            _monster = GetComponentInParent<NetworkMonster>();
            _canvas = GetComponent<Canvas>();
            _skin = GetComponentInParent<FieldMonsterSkin>();
            _baseScale = transform.localScale;
            if (_monster != null) _body = _monster.GetComponent<BoxCollider>();
            _canvas.enabled = false;
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (_monster == null || !_monster.isActiveAndEnabled || _body == null || !_body.enabled ||
                _monster.DisplayHp <= 0 || _monster.MaxHp <= 0 || camera == null ||
                _monster.SequenceActive)
            {
                if (_canvas.enabled) _canvas.enabled = false;
                return;
            }

            var bounds = _body.bounds;
            float height = _skin ? Mathf.Max(bounds.size.y, _skin.Height) : bounds.size.y;
            var head = bounds.center + Vector3.up * (height - bounds.extents.y + _gap);
            var view = camera.transform;
            // Canvas front faces local -Z. Match the local camera after Cinemachine updates.
            transform.SetPositionAndRotation(head, view.rotation);
            if (!camera.orthographic)
            {
                float depth = Vector3.Dot(head - view.position, view.forward);
                transform.localScale = _baseScale * Mathf.Clamp(depth / 9f, 0.7f, 2.2f);
            }

            if (_name.text != _monster.DisplayName) _name.text = _monster.DisplayName;
            if (_lastHp != _monster.DisplayHp || _lastMax != _monster.MaxHp)
            {
                _lastHp = _monster.DisplayHp;
                _lastMax = _monster.MaxHp;
                _healthValue.text = $"{_lastHp}/{_lastMax}";
                _fill.anchorMax = new Vector2(Mathf.Clamp01((float)_lastHp / _lastMax), 1f);
            }
            if (!_canvas.enabled) _canvas.enabled = true;
        }

        private void OnDisable()
        {
            if (_canvas != null) _canvas.enabled = false;
        }
    }
}

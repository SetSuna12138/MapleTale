using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay.Player
{
    [DefaultExecutionOrder(100)]
    public sealed class GroundShadow : MonoBehaviour
    {
        [SerializeField] private MeshRenderer _surface;
        [SerializeField] private LayerMask _ground = 4097;
        [SerializeField] private Vector2 _size = new(0.94f, 0.69f);
        [SerializeField, Min(0.1f)] private float _fadeHeight = 3f;
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
        private MaterialPropertyBlock _properties;
        private Transform _owner;

        private void Awake()
        {
            _owner = transform.parent;
            _properties = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_owner == null)
                return;

            var feet = _owner.position;
            var physics = gameObject.scene.GetPhysicsScene();
            if (!physics.Raycast(feet + Vector3.up * 0.4f, Vector3.down, out var hit,
                    _fadeHeight + 0.4f, _ground, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f)
            {
                _surface.enabled = false;
                return;
            }

            float lift = Mathf.Clamp01((feet.y - hit.point.y) / _fadeHeight);
            var up = Vector3.ProjectOnPlane(_owner.forward, hit.normal);
            transform.SetPositionAndRotation(hit.point + hit.normal * 0.012f,
                Quaternion.LookRotation(-hit.normal, up));
            float scale = 1f - lift * 0.55f;
            transform.localScale = new Vector3(_size.x * scale, _size.y * scale, 1f);
            _properties.SetFloat(Opacity, 1f - lift);
            _surface.SetPropertyBlock(_properties);
            _surface.enabled = true;
        }
    }
}

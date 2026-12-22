using Game.Core;
using UnityEngine;

namespace Game.World
{
    [DisallowMultipleComponent]
    public sealed class MapPoint : MonoBehaviour, IMapPoint
    {
        [SerializeField, Tooltip("全局唯一，例如 hub.market。复制点位后请修改。")]
        private string _id;
        [SerializeField] private string _label;
        [SerializeField] private MapPointKind _kind;
        [SerializeField, Min(0), Tooltip("关联配置编号，例如 NPC 或刷新区 ID。0 表示未绑定。")]
        private int _targetId;
        [SerializeField, Tooltip("留空时使用类型名作为图标键。")]
        private string _iconKey;
        [SerializeField] private bool _showOnMiniMap = true;

        private MapPointRegistry _registry;
        private string _registeredId;
        public string Id => _registeredId ?? _id?.Trim();
        public string Label => string.IsNullOrWhiteSpace(_label) ? gameObject.name : _label;
        public MapPointKind Kind => _kind;
        public string SceneName => gameObject.scene.name;
        public Vector3 Position => transform.position;
        public float Yaw => transform.eulerAngles.y;
        public int TargetId => _targetId;
        public string IconKey => string.IsNullOrWhiteSpace(_iconKey) ? _kind.ToString() : _iconKey;
        public bool ShowOnMiniMap => _showOnMiniMap;

        private void OnEnable()
        {
            if (!Services.TryGet<IMapPointRegistry>(out var service) || service is not MapPointRegistry registry)
                return;

            _registeredId = Id;
            _registry = registry;
            if (!registry.Register(this))
            {
                Debug.LogError($"MapPoint ID 为空或重复：{SceneName}/{name} [{Id}]", this);
                _registeredId = null;
                _registry = null;
            }
        }

        private void OnDisable()
        {
            _registry?.Remove(_registeredId, this);
            _registry = null;
            _registeredId = null;
        }
    }
}

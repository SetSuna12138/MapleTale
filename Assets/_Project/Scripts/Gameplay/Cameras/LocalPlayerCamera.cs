using Fusion;
using Game.Core;
using Game.Gameplay.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.Gameplay
{
    public sealed class LocalPlayerCamera : NetworkBehaviour
    {
        [SerializeField] private GameObject _localCamera;
        private PlayerInputReader _reader;
        private CinemachineInputAxisController _axes;

        public override void Spawned()
        {
            _localCamera.SetActive(Object.HasInputAuthority);
            if (!Object.HasInputAuthority || !_localCamera.TryGetComponent(out _axes))
                return;

            _reader = GetComponent<PlayerInputReader>();
            _reader.OnCapabilitiesChanged += RefreshAxes;
            RefreshAxes();
        }

        private void RefreshAxes()
        {
            // Cinemachine 直接读取转向和滚轮。关窗帧结束后才恢复读取。
            if (_axes != null)
                _axes.enabled = _reader.Allows(InputCapability.Look);
        }

        private void LateUpdate()
        {
            if (_axes != null && !_axes.enabled && _reader.LookAllowedNextFrame)
                _axes.enabled = true;
        }

        private void OnDisable()
        {
            if (_reader != null)
                _reader.OnCapabilitiesChanged -= RefreshAxes;
        }
    }
}

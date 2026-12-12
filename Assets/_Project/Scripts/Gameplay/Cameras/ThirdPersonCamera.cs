using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Cameras
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private PlayerInputReader _input;

        [Header("Orbit")]
        [SerializeField] private Vector3 _pivotOffset = new Vector3(0f, 1.4f, 0f);
        [SerializeField] private float _distance = 5f;
        [SerializeField] private float _lookSensitivity = 0.12f;
        [SerializeField] private float _minPitch = -30f;
        [SerializeField] private float _maxPitch = 70f;
        [SerializeField] private float _positionLerp = 20f;

        [Header("Collision")]
        [SerializeField] private LayerMask _collisionMask;
        [SerializeField] private float _collisionRadius = 0.25f;

        private float _yaw;
        private float _pitch = 15f;
        private bool _initialized;

        private void LateUpdate()
        {
            if (_target == null || _input == null)
            {
                return;
            }

            var look = _input.Look;
            _yaw += look.x * _lookSensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * _lookSensitivity, _minPitch, _maxPitch);

            var pivot = _target.position + _pivotOffset;
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var desiredPosition = pivot - rotation * Vector3.forward * _distance;

            var direction = desiredPosition - pivot;
            if (Physics.SphereCast(
                    pivot,
                    _collisionRadius,
                    direction.normalized,
                    out var hit,
                    _distance,
                    _collisionMask,
                    QueryTriggerInteraction.Ignore))
            {
                desiredPosition = pivot - direction.normalized * Mathf.Max(0.2f, hit.distance - 0.05f);
            }

            if (!_initialized)
            {
                transform.position = desiredPosition;
                _initialized = true;
            }
            else
            {
                var t = 1f - Mathf.Exp(-_positionLerp * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
            }

            transform.rotation = rotation;
        }
    }
}

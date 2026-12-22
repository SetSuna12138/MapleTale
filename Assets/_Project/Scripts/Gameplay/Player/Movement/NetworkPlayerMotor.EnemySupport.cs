using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerMotor
    {
        private int _enemyLayer;
        private bool _checkingFeet;
        private Collider _enemySupport;

        // Only use contacts from this simulation tick. A floor wins over a nearby wall.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_checkingFeet && hit.controller == _controller && hit.gameObject.layer == _enemyLayer)
            {
                if (hit.normal.y > 0.35f && hit.point.y < _controller.bounds.center.y)
                    _enemySupport = hit.collider;
                return;
            }
            if (!_recordSupport || hit.controller != _controller ||
                hit.normal.y <= _supportNormal.y || hit.point.y >= _controller.bounds.center.y)
                return;
            _supportNormal = hit.normal;
        }

        private void SlideOffEnemy(Vector3 previousPosition)
        {
            // Choose the closest box edge before input so holding inward cannot balance on top.
            var bounds = _enemySupport.bounds;
            var offset = previousPosition - bounds.center;
            bool alongX = bounds.extents.x - Mathf.Abs(offset.x) < bounds.extents.z - Mathf.Abs(offset.z);
            Vector3 outward = alongX ? Vector3.right * Mathf.Sign(offset.x) : Vector3.forward * Mathf.Sign(offset.z);
            float moved = Vector3.Dot(transform.position - previousPosition, outward);
            float remaining = 4f * Runner.DeltaTime - moved;
            if (remaining > 0f)
                _controller.Move(outward * remaining);

            // Keep the forced displacement out of next tick's input velocity.
            GroundGrace = default;
            _motor.Grounded = false;
            var velocity = _motor.Velocity;
            velocity.y = Mathf.Min(velocity.y, -2f);
            _motor.Velocity = velocity;
        }
    }
}

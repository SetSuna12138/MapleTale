using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        private static float Distance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        private bool Ground(Vector3 point, float depth, out Vector3 center)
        {
            center = point;
            if (!Runner.GetPhysicsScene().Raycast(point + Vector3.up * depth, Vector3.down, out var hit,
                    depth * 2 + 0.55f, WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f)
                return false;
            center.y = hit.point.y + _body.size.y * 0.5f;
            return true;
        }

        private bool Move(Vector3 destination, float speedScale)
        {
            destination.y = Position.y;
            var next = Vector3.MoveTowards(Position, destination, _enemy.MoveSpeed * speedScale * Runner.DeltaTime);
            if (next == Position || !Ground(next, 0.4f, out var ground) ||
                Mathf.Abs(ground.y - Position.y) > 0.35f) return false;
            var physics = Runner.GetPhysicsScene();
            if (physics.OverlapBox(ground + Vector3.up * 0.08f, _body.size * 0.45f, _nearbyPlayers,
                    Quaternion.identity, WorldMask | _playerMask.value, QueryTriggerInteraction.Ignore) > 0)
                return false;
            Position = ground;
            transform.position = ground;
            return true;
        }
    }
}

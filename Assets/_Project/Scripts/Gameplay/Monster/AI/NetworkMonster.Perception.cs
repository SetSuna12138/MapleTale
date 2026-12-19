using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        private bool Valid(NetworkPlayerHealth player) =>
            player != null && player.Object != null && player.Object.IsValid && player.Runner == Runner &&
            player.EntryTick != Runner.Tick.Raw && player.CanAct;

        private bool InsideLeash(Vector3 point) => Distance(_home, point) <= _enemy.LeashRadius;

        private bool Visible(NetworkPlayerHealth player)
        {
            Vector3 delta = player.transform.position + Vector3.up * 0.9f - Position;
            return !Runner.GetPhysicsScene().Raycast(Position, delta.normalized, out _, delta.magnitude,
                WorldMask, QueryTriggerInteraction.Ignore);
        }

        private NetworkPlayerHealth FindVictim()
        {
            int count = Runner.GetPhysicsScene().OverlapSphere(Position, _enemy.AggroRadius, _nearbyPlayers,
                _playerMask, QueryTriggerInteraction.Ignore);
            NetworkPlayerHealth best = null;
            float nearest = _enemy.AggroRadius;
            for (int i = 0; i < count; i++)
            {
                if (!_nearbyPlayers[i].TryGetComponent<NetworkPlayerHealth>(out var player) ||
                    !Valid(player) || !InsideLeash(player.transform.position)) continue;
                float distance = Distance(Position, player.transform.position);
                if (distance > nearest || !Visible(player)) continue;
                if (distance == nearest && best != null &&
                    player.Object.InputAuthority.AsIndex >= best.Object.InputAuthority.AsIndex) continue;
                best = player;
                nearest = distance;
            }
            return best;
        }
    }
}

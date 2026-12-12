using Fusion;
using Game.Gameplay.Combat;
using Game.Gameplay.player;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed class NetworkPlayerRevive : NetworkBehaviour
    {
        [Networked] public PlayerRef Rescuer { get; private set; }
        [Networked, OnChangedRender(nameof(ApplyRescueProgress))]
        public int RescueProgressTicks { get; private set; }
        private readonly Collider[] _rescueCandidates = new Collider[4];
        private int _playerMask;
        private PlayerPresentation _presentation;
        private NetworkPlayerHealth _activeRescuer;

        public override void Spawned()
        {
            _presentation = GetComponent<PlayerPresentation>();
            _playerMask = LayerMask.GetMask("Player");
            ApplyRescueProgress();
        }

        internal void Advance(NetworkPlayerHealth health)
        {
            if (health.RoundEnded)
            {
                if (Rescuer != PlayerRef.None)
                    Clear();
                return;
            }

            if (Rescuer == PlayerRef.None)
            {
                _activeRescuer = FindRescuer();
                if (_activeRescuer == null)
                    return;
                Rescuer = _activeRescuer.Object.InputAuthority;
            }
            else if (_activeRescuer == null || _activeRescuer.Object == null ||
                     !_activeRescuer.Object.IsValid || !CanRescue(_activeRescuer))
            {
                Clear();
                return;
            }

            RescueProgressTicks++;
            if (RescueProgressTicks >= CombatRules.RescueDurationTicks)
            {
                health.Revive();
                Clear();
            }
        }

        private NetworkPlayerHealth FindRescuer()
        {
            int count = Runner.GetPhysicsScene().OverlapSphere(
                transform.position + Vector3.up * 0.9f, CombatRules.RescueRange,
                _rescueCandidates, _playerMask, QueryTriggerInteraction.Ignore);
            NetworkPlayerHealth selected = null;
            for (int i = 0; i < count; i++)
            {
                if (!_rescueCandidates[i].TryGetComponent<NetworkPlayerHealth>(out var player) ||
                    !CanRescue(player))
                    continue;

                if (selected == null || player.Object.InputAuthority.AsIndex < selected.Object.InputAuthority.AsIndex)
                    selected = player;
            }

            return selected;
        }

        private bool CanRescue(NetworkPlayerHealth player)
        {
            if (player.Runner != Runner || !player.CanAct || player.EntryTick == Runner.Tick.Raw)
                return false;

            PlayerRef playerRef = player.Object.InputAuthority;
            return Runner.IsPlayerValid(playerRef) &&
                   Runner.TryGetInputForPlayer(playerRef, out PlayerTickInput input) &&
                   CombatRules.CanMaintainRescue(input.InteractHeld,
                       (player.transform.position - transform.position).sqrMagnitude);
        }

        internal void Clear()
        {
            _activeRescuer = null;
            Rescuer = PlayerRef.None;
            RescueProgressTicks = 0;
        }

        private void ApplyRescueProgress() =>
            _presentation.ApplyRescueProgress(RescueProgressTicks, CombatRules.RescueDurationTicks);
    }
}

using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    public sealed class NetworkPlayerInteraction : NetworkBehaviour
    {
        private readonly Collider[] _hits = new Collider[4];

        private PlayerInputReader _reader;
        private NetworkPlayerHealth _health;
        private int _interactableMask;

        public override void Spawned()
        {
            _health = GetComponent<NetworkPlayerHealth>();
            if (Object.HasInputAuthority)
            {
                _reader = GetComponent<PlayerInputReader>();
            }

            if (Object.HasStateAuthority)
            {
                _interactableMask = LayerMask.GetMask("Interactable");
            }
        }

        private void Update()
        {
            if (_reader != null && _health.CanAct && _reader.InteractPressedThisFrame)
            {
                RPC_RequestOpenDoor();
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestOpenDoor()
        {
            if (!_health.CanAct || !Runner.SceneManager.TryGetPhysicsScene3D(out var physicsScene))
            {
                return;
            }

            var center = transform.position + Vector3.up;
            var count = physicsScene.OverlapSphere(
                center, 2f, _hits, _interactableMask, QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                var door = _hits[i].GetComponentInParent<NetworkDoor>();
                if (door != null && door.TryOpen())
                {
                    return;
                }
            }
        }
    }
}

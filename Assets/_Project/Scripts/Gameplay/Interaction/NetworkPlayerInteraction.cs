using System.Collections.Generic;
using Game.Core;
using Game.Gameplay.Combat;
using Game.Gameplay.Inventory;
using Game.Gameplay.Loot;
using Fusion;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    public sealed class NetworkPlayerInteraction : NetworkBehaviour
    {
        private readonly Collider[] _hits = new Collider[4];

        private readonly List<NetworkPlayerHealth> _players = new(4);
        private NpcInteractions _npcs;
        private PlayerInputReader _reader;
        private NetworkPlayerHealth _health;
        private int _interactableMask;

        public override void Spawned()
        {
            _inventory = GetComponent<NetworkPlayerInventory>();
            _health = GetComponent<NetworkPlayerHealth>();
            if (Object.HasInputAuthority)
            {
                _npcs = Services.Get<NpcInteractions>();
                _localBag = Services.Get<IInventoryService>() as InventoryService;
                _reader = GetComponent<PlayerInputReader>();
            }

            if (Object.HasStateAuthority)
            {
                _interactableMask = LayerMask.GetMask("Interactable");
            }
        }

        private float _nextScan;
        private int _shownItem, _shownCount;
        private readonly List<NetworkLoot> _sources = new(8);
        private InventoryService _localBag;
        private NetworkPlayerInventory _inventory;

        private void Update()
        {
            if (_reader == null || Object == null || !Object.IsValid) return;
            bool pressed = _reader.InteractPressedThisFrame;
            if (!pressed && Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 0.1f;
            if (!_health.CanAct || !_reader.Allows(InputCapability.Interact))
            {
                _npcs.Clear();
                Show(default);
                return;
            }

            _sources.Clear();
            Runner.GetAllBehaviours(_sources);
            float best = DropRules.RangeSquared;
            GroundDrop nearest = default;
            NetworkLoot source = null;
            foreach (var candidate in _sources)
            {
                if (candidate.Object == null || !candidate.Object.IsValid ||
                    !candidate.FindNearest(transform.position, ref best, out var drop)) continue;
                source = candidate;
                nearest = drop;
            }

            Show(nearest);
            if (source != null)
            {
                _npcs.Clear();
                if (pressed) RPC_Pickup(source.Object.Id, nearest.Token);
                return;
            }

            // Leave held interaction available for rescuing a nearby teammate.
            if (_npcs.Actors.Count > 0)
            {
                _players.Clear();
                Runner.GetAllBehaviours(_players);
                foreach (var ally in _players)
                {
                    if (ally == _health || ally.Object == null || !ally.Object.IsValid || !ally.IsDowned) continue;
                    if (!CombatRules.CanMaintainRescue(true, (ally.transform.position - transform.position).sqrMagnitude)) continue;
                    _npcs.Clear();
                    return;
                }
            }
            if (!_npcs.Scan(transform.position, pressed) && pressed) RPC_RequestOpenDoor();
            else if (pressed && _npcs.Nearby && _inventory) _inventory.TalkedTo(_npcs.Nearby.Data.Id);
        }

        private void Show(GroundDrop drop)
        {
            if (_shownItem == drop.ItemId && _shownCount == drop.Count) return;
            _shownItem = drop.ItemId;
            _shownCount = drop.Count;
            _localBag?.ShowNearbyLoot(_shownItem, _shownCount);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Show(default);
            _npcs?.Clear();
            _npcs = null;
            _players.Clear();
            _reader = null;
            _localBag = null;
            _sources.Clear();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Pickup(NetworkId source, int token)
        {
            if (_health.CanAct && Runner.TryFindObject(source, out var obj) &&
                obj.TryGetComponent<NetworkLoot>(out var loot))
                loot.Claim(_inventory, token);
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

using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Network
{
    public sealed class PlayerSpawner : SimulationBehaviour, IPlayerJoined, IPlayerLeft
    {
        private NetworkObject _playerPrefab;
        private ICellRoute _route;
        private bool _cellReady;
        private readonly Dictionary<PlayerRef, NetworkCharacterController> _motors = new(4);
        private readonly PlayerRef[] _slots = new PlayerRef[4];

        public event Action<PlayerRef> OnPlayerSpawned;
        public event Action<PlayerRef> OnPlayerRemoved;
        public Dictionary<PlayerRef, NetworkCharacterController>.KeyCollection Players => _motors.Keys;
        public Dictionary<PlayerRef, NetworkCharacterController>.ValueCollection Motors => _motors.Values;

        public void Initialize(NetworkObject playerPrefab, ICellRoute route)
        {
            _playerPrefab = playerPrefab;
            _route = route;
        }

        public void PlayerJoined(PlayerRef player)
        {
            if (!Runner.IsServer || !_cellReady || Runner.TryGetPlayerObject(player, out _))
                return;

            int slot = Array.IndexOf(_slots, PlayerRef.None, 0, _route.Capacity);
            if (slot < 0)
                throw new InvalidOperationException("No free player spawn slot.");

            var avatar = Runner.Spawn(_playerPrefab, _route.SpawnPoint(slot), Quaternion.identity, player);
            Runner.SetPlayerObject(player, avatar);
            _slots[slot] = player;
            _motors.Add(player, avatar.GetComponent<NetworkCharacterController>());
            OnPlayerSpawned?.Invoke(player);
        }

        public void PlayerLeft(PlayerRef player)
        {
            if (!Runner.IsServer)
                return;

            int slot = Array.IndexOf(_slots, player);
            if (slot >= 0)
                _slots[slot] = PlayerRef.None;
            if (_motors.Remove(player))
                OnPlayerRemoved?.Invoke(player);
            if (Runner.SceneManager is CellSceneManager scenes && scenes.State != null)
                scenes.State.ForgetPlayer(player);

            if (Runner.TryGetPlayerObject(player, out var avatar))
                Runner.Despawn(avatar);
        }

        public void EnableSpawning()
        {
            _cellReady = true;
            foreach (var player in Runner.CommittedPlayers)
                PlayerJoined(player);
        }
    }
}

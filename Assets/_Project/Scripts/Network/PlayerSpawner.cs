using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Network
{
    public class PlayerSpawner : SimulationBehaviour, IPlayerJoined, IPlayerLeft
    {
        private NetworkObject _playerPrefab;
        private bool _cellReady;
        private readonly Dictionary<PlayerRef, NetworkCharacterController> _motors = new();

        public NetworkObject Encounter { get; private set; }
        public Dictionary<PlayerRef, NetworkCharacterController>.ValueCollection Motors => _motors.Values;

        public void Initialize(NetworkObject playerPrefab)
        {
            _playerPrefab = playerPrefab;
        }

        public void PlayerJoined(PlayerRef player)
        {
            if (!Runner.IsServer || !_cellReady || Runner.TryGetPlayerObject(player, out _))
            {
                return;
            }

            float x = (player.AsIndex % 3 - 1) * 3f;
            var position = new Vector3(x, 0.1f, 0f);
            var avatar = Runner.Spawn(_playerPrefab, position, Quaternion.identity, player);
            Runner.SetPlayerObject(player, avatar);
            _motors.Add(player, avatar.GetComponent<NetworkCharacterController>());
        }

        public void PlayerLeft(PlayerRef player)
        {
            if (!Runner.IsServer)
                return;

            _motors.Remove(player);
            if (Runner.SceneManager is CellSceneManager scenes && scenes.State != null)
                scenes.State.ForgetPlayer(player);

            if (Runner.TryGetPlayerObject(player, out var avatar))
                Runner.Despawn(avatar);
        }

        public void EnableSpawning(NetworkObject encounter)
        {
            Encounter = encounter;
            _cellReady = true;

            foreach (var player in Runner.CommittedPlayers)
            {
                PlayerJoined(player);
            }
        }
    }
}

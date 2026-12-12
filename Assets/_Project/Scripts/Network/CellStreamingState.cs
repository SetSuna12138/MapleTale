using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;
using Log = Game.Foundation.Log;

namespace Game.Network
{
    public sealed class CellStreamingState : NetworkBehaviour
    {
        private const int ReadyMessage = 0x43454C4C;
        private static readonly byte[] AcknowledgePayload = { 1 };

        [Networked] public int Revision { get; private set; }
        [Networked] public NetworkBool IsOpen { get; private set; }

        private readonly HashSet<PlayerRef> _acknowledged = new();
        private CellSceneManager _scenes;
        private PlayerSpawner _spawner;
        private NetworkEvents _events;
        private NetworkSceneAsyncOp _operation;
        private int _seenRevision;
        private int _sentRevision;
        private float _readyAt;
        private bool _operationFailed;

        public bool CanEnterNextCell => IsOpen && _scenes.IsNextCellReady;

        public override void Spawned()
        {
            _scenes = (CellSceneManager)Runner.SceneManager;
            _scenes.State = this;
            if (HasStateAuthority)
            {
                _spawner = Runner.GetComponent<PlayerSpawner>();
                _events = Runner.GetComponent<NetworkEvents>();
                _events.OnReliableData.AddListener(OnAcknowledged);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_scenes != null)
                _scenes.State = null;

            OnDisable();
        }

        public override void Render()
        {
            int revision = Revision;
            if (revision != _seenRevision)
            {
                _seenRevision = revision;
                _readyAt = -1f;
            }

            if (revision == 0 || revision == _sentRevision || _scenes.IsDraining)
                return;

            bool ready = revision > 0
                ? _scenes.IsNextCellReady
                : !SceneManager.GetSceneByPath(CellSceneManager.NextCellPath).isLoaded;
            if (!ready)
                return;

            if (_readyAt < 0f)
                _readyAt = Time.unscaledTime + (revision > 0 ? _scenes.ReadyDelay : 0f);
            if (Time.unscaledTime < _readyAt)
                return;

            _sentRevision = revision;
            Log.Info($"[Cells] Local B {(revision > 0 ? "ready" : "unloaded")}, revision {revision}");
            if (HasStateAuthority)
                _acknowledged.Add(Runner.LocalPlayer);
            else
                Runner.SendReliableDataToServer(ReliableKey.FromInts(ReadyMessage, revision, 0, 0), AcknowledgePayload);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !Runner.IsForward || _operationFailed)
                return;

            if (_operation.IsValid)
            {
                if (!_operation.IsDone)
                    return;

                if (_operation.Error != null)
                {
                    _operationFailed = true;
                    Log.Error($"[Cells] B operation failed at revision {Revision}: {_operation.Error}");
                    return;
                }

                _operation = default;
            }

            if (Revision > 0 && !IsOpen && AllPlayersAcknowledged())
            {
                IsOpen = true;
                Log.Info($"[Cells] B seam opened, revision {Revision}");
            }

            if (Revision > 0 && IsOpen && !HasDemand(retained: true))
            {
                IsOpen = false;
                Revision = -Revision;
                _acknowledged.Clear();
                _operation = Runner.UnloadScene(CellSceneManager.NextCell);
                Log.Info($"[Cells] B unloading, revision {Revision}");
            }
            else if (Revision <= 0 && (Revision == 0 || AllPlayersAcknowledged()) && HasDemand(retained: false))
            {
                Revision = -Revision + 1;
                _acknowledged.Clear();
                _operation = Runner.LoadScene(CellSceneManager.NextCell, LoadSceneMode.Additive);
                Log.Info($"[Cells] B loading, revision {Revision}");
            }
        }

        public void ForgetPlayer(PlayerRef player) => _acknowledged.Remove(player);

        private bool AllPlayersAcknowledged()
        {
            foreach (var player in Runner.CommittedPlayers)
            {
                if (!_acknowledged.Contains(player))
                    return false;
            }

            return _acknowledged.Contains(Runner.LocalPlayer);
        }

        private bool HasDemand(bool retained)
        {
            foreach (var motor in _spawner.Motors)
            {
                if (motor != null && _scenes.WantsNextCell(motor.transform.position, motor.Velocity, retained))
                    return true;
            }

            return false;
        }

        private void OnAcknowledged(NetworkRunner runner, PlayerRef player, ReliableKey key, byte[] data)
        {
            key.GetInts(out int message, out int revision, out _, out _);
            if (message != ReadyMessage || revision != Revision || !runner.IsPlayerValid(player))
                return;

            _acknowledged.Add(player);
            Log.Info($"[Cells] {player} acknowledged B revision {revision}");
        }

        private void OnDisable()
        {
            if (_events != null)
                _events.OnReliableData.RemoveListener(OnAcknowledged);
            _events = null;
        }
    }
}

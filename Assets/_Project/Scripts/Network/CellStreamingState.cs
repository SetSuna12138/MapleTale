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

        private readonly CellConfirmations _confirmations = new();
        private CellSceneManager _scenes;
        private PlayerSpawner _spawner;
        private NetworkEvents _events;
        private NetworkSceneAsyncOp _operation;
        private int _seenRevision;
        private int _sentRevision;
        private float _readyAt;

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
                : !SceneManager.GetSceneByPath(_scenes.Route.NextCellPath).isLoaded;
            if (!ready)
                return;

            if (_readyAt < 0f)
                _readyAt = Time.unscaledTime + (revision > 0 ? _scenes.ReadyDelay : 0f);
            if (Time.unscaledTime < _readyAt)
                return;

            _sentRevision = revision;
            Log.Info($"[Cells] Local B {(revision > 0 ? "ready" : "unloaded")}, revision {revision}");
            if (HasStateAuthority)
                _confirmations.Acknowledge(Runner.LocalPlayer, revision);
            else
                Runner.SendReliableDataToServer(ReliableKey.FromInts(ReadyMessage, revision, 0, 0), AcknowledgePayload);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !Runner.IsForward)
                return;

            if (_operation.IsValid)
            {
                if (!_operation.IsDone)
                    return;

                if (_operation.Error != null)
                {
                    _scenes.Fail($"B operation failed at revision {Revision}: {_operation.Error}");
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
                _confirmations.Begin(Revision);
                _operation = Runner.UnloadScene(_scenes.NextCell);
                Log.Info($"[Cells] B unloading, revision {Revision}");
            }
            else if (Revision <= 0 && (Revision == 0 || AllPlayersAcknowledged()) && HasDemand(retained: false))
            {
                Revision = -Revision + 1;
                _confirmations.Begin(Revision);
                _operation = Runner.LoadScene(_scenes.NextCell, LoadSceneMode.Additive);
                Log.Info($"[Cells] B loading, revision {Revision}");
            }
        }

        public void ForgetPlayer(PlayerRef player) => _confirmations.Forget(player);

        private bool AllPlayersAcknowledged()
        {
            bool ready = true;
            double now = Time.realtimeSinceStartupAsDouble;
            PlayerRef disconnect = PlayerRef.None;
            // Enumerating Fusion's CommittedPlayers allocates on each check after unloading.
            foreach (var player in _spawner.Players)
            {
                var status = _confirmations.Check(player, now);
                if (status == CellConfirmations.Status.Ready)
                    continue;

                ready = false;
                if (status == CellConfirmations.Status.Waiting)
                    continue;

                if (player == Runner.LocalPlayer || status == CellConfirmations.Status.Failed)
                {
                    _scenes.Fail($"Confirmation timed out for {player}, revision {Revision}.");
                    return false;
                }

                disconnect = player;
            }

            if (disconnect != PlayerRef.None)
            {
                _confirmations.MarkDisconnecting(disconnect, now);
                Log.Warn($"[Cells] {disconnect} did not confirm revision {Revision} in time.");
                Runner.Disconnect(disconnect);
            }

            return ready && _confirmations.IsReady(Runner.LocalPlayer);
        }

        private bool HasDemand(bool retained)
        {
            foreach (var motor in _spawner.Motors)
            {
                if (motor != null && _scenes.Route.WantsNextCell(motor.transform.position, motor.Velocity, retained))
                    return true;
            }

            return false;
        }

        private void OnAcknowledged(NetworkRunner runner, PlayerRef player, ReliableKey key, byte[] data)
        {
            key.GetInts(out int message, out int revision, out _, out _);
            if (message != ReadyMessage || revision != Revision || !runner.IsPlayerValid(player))
                return;

            _confirmations.Acknowledge(player, revision);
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

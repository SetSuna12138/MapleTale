using System;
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
        [Networked] public int OpenThrough { get; private set; }
        [Networked] public NetworkBool Transitioning { get; private set; }

        private readonly CellConfirmations _confirmations = new();
        private CellSceneManager _scenes;
        private PlayerSpawner _spawner;
        private NetworkEvents _events;
        private NetworkSceneAsyncOp _operation;
        private int _seenRevision;
        private int _sentRevision;
        private float _readyAt;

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

            if (!Transitioning || revision == _sentRevision || _scenes.IsDraining || _scenes.HasFailed)
                return;

            int cell = OpenThrough + 1;
            bool ready = revision > 0
                ? _scenes.IsReady(cell)
                : !SceneManager.GetSceneByPath(_scenes.Route.ScenePath(cell)).isLoaded;
            if (!ready)
                return;

            if (_readyAt < 0f)
                _readyAt = Time.unscaledTime + (revision > 0 ? _scenes.ReadyDelay : 0f);
            if (Time.unscaledTime < _readyAt)
                return;

            using var sample = CellProfiling.Confirm.Auto();
            _sentRevision = revision;
            Log.Info($"[Cells] Local {cell} {(revision > 0 ? "ready" : "unloaded")}, revision {revision}");
            if (HasStateAuthority)
                _confirmations.Acknowledge(Runner.LocalPlayer, revision);
            else
                Runner.SendReliableDataToServer(ReliableKey.FromInts(ReadyMessage, revision, cell, 0), AcknowledgePayload);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !Runner.IsForward || _scenes.HasFailed)
                return;

            if (_operation.IsValid)
            {
                if (!_operation.IsDone)
                    return;

                if (_operation.Error != null)
                {
                    _scenes.Fail($"Operation failed at revision {Revision}: {_operation.Error}");
                    return;
                }

                _operation = default;
            }

            if (Transitioning)
            {
                using var sample = CellProfiling.Complete.Auto();
                if (!AllPlayersAcknowledged())
                    return;

                Transitioning = false;
                if (Revision > 0)
                {
                    OpenThrough++;
                    Log.Info($"[Cells] Open through {OpenThrough}, revision {Revision}");
                }
                return;
            }

            int top = OpenThrough;
            if (top > 0 && !HasDemand(top, true) && !_scenes.HasActivity(top))
                BeginChange(top, false);
            else if (top + 1 < _scenes.Route.CellCount && HasDemand(top + 1, false))
                BeginChange(top + 1, true);
        }

        private void BeginChange(int cell, bool load)
        {
            using var sample = (load ? CellProfiling.Load : CellProfiling.Unload).Auto();
            int sequence = Math.Abs(Revision) + 1;
            Revision = load ? sequence : -sequence;
            Transitioning = true;
            _confirmations.Begin(Revision);
            if (load)
                _operation = Runner.LoadScene(_scenes.Cell(cell), LoadSceneMode.Additive);
            else
            {
                // Close the outgoing seam before unloading its collision.
                OpenThrough--;
                _operation = Runner.UnloadScene(_scenes.Cell(cell));
            }
            Log.Info($"[Cells] {(load ? "Loading" : "Unloading")} {cell}, revision {Revision}");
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

        private bool HasDemand(int cell, bool retained)
        {
            foreach (var motor in _spawner.Motors)
            {
                if (motor != null && _scenes.Route.WantsCell(cell, motor.transform.position, motor.Velocity, retained))
                    return true;
            }

            return false;
        }

        private void OnAcknowledged(NetworkRunner runner, PlayerRef player, ReliableKey key, byte[] data)
        {
            key.GetInts(out int message, out int revision, out int cell, out _);
            if (!Transitioning || message != ReadyMessage || cell != OpenThrough + 1 ||
                revision != Revision || !runner.IsPlayerValid(player))
                return;

            _confirmations.Acknowledge(player, revision);
            Log.Info($"[Cells] {player} acknowledged {cell} revision {revision}");
        }

        private void OnDisable()
        {
            if (_events != null)
                _events.OnReliableData.RemoveListener(OnAcknowledged);
            _events = null;
        }
    }
}

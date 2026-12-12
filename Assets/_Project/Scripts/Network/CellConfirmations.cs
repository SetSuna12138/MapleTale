using System.Collections.Generic;
using Fusion;

namespace Game.Network
{
    public sealed class CellConfirmations
    {
        public enum Status { Waiting, Ready, TimedOut, Failed }

        private const double ReadySeconds = 45;
        private const double DisconnectSeconds = 10;
        private readonly Dictionary<PlayerRef, double> _deadlines = new(4);
        private readonly HashSet<PlayerRef> _ready = new(4);
        private readonly HashSet<PlayerRef> _disconnecting = new(4);
        private int _revision;

        public void Begin(int revision)
        {
            _revision = revision;
            _deadlines.Clear();
            _ready.Clear();
            _disconnecting.Clear();
        }

        public void Forget(PlayerRef player)
        {
            _deadlines.Remove(player);
            _ready.Remove(player);
            _disconnecting.Remove(player);
        }

        public void Acknowledge(PlayerRef player, int revision)
        {
            if (revision == _revision && revision != 0 && !_disconnecting.Contains(player))
                _ready.Add(player);
        }

        public bool IsReady(PlayerRef player) => _ready.Contains(player);

        public Status Check(PlayerRef player, double now)
        {
            if (IsReady(player))
                return Status.Ready;

            if (!_deadlines.TryGetValue(player, out double deadline))
            {
                _deadlines.Add(player, now + ReadySeconds);
                return Status.Waiting;
            }

            if (now < deadline)
                return Status.Waiting;

            return _disconnecting.Contains(player) ? Status.Failed : Status.TimedOut;
        }

        public void MarkDisconnecting(PlayerRef player, double now)
        {
            _disconnecting.Add(player);
            _deadlines[player] = now + DisconnectSeconds;
        }
    }
}

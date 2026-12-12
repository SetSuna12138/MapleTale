using System;
using Fusion;

namespace Game.Network
{
    public sealed class CellConfirmations
    {
        public enum Status { Waiting, Ready, TimedOut, Failed }

        private struct Entry
        {
            public PlayerRef Player;
            public double Deadline;
            public bool Ready;
            public bool Disconnecting;
        }

        private const double ReadySeconds = 45;
        private const double DisconnectSeconds = 10;
        private readonly Entry[] _entries = new Entry[4];
        private int _revision;

        public void Begin(int revision)
        {
            _revision = revision;
            Array.Clear(_entries, 0, _entries.Length);
        }

        public void Forget(PlayerRef player)
        {
            int slot = Find(player);
            if (slot >= 0)
                _entries[slot] = default;
        }

        public void Acknowledge(PlayerRef player, int revision)
        {
            if (revision != _revision || revision == 0 || player == PlayerRef.None)
                return;

            int slot = FindOrAdd(player);
            if (slot >= 0 && !_entries[slot].Disconnecting)
                _entries[slot].Ready = true;
        }

        public bool IsReady(PlayerRef player)
        {
            int slot = Find(player);
            return slot >= 0 && _entries[slot].Ready;
        }

        public Status Check(PlayerRef player, double now)
        {
            int slot = FindOrAdd(player);
            if (slot < 0)
                return Status.Failed;

            ref Entry entry = ref _entries[slot];
            if (entry.Ready)
                return Status.Ready;
            if (entry.Deadline == 0)
                entry.Deadline = now + ReadySeconds;
            if (now < entry.Deadline)
                return Status.Waiting;

            return entry.Disconnecting ? Status.Failed : Status.TimedOut;
        }

        public void MarkDisconnecting(PlayerRef player, double now)
        {
            int slot = Find(player);
            if (slot < 0)
                return;

            _entries[slot].Disconnecting = true;
            _entries[slot].Deadline = now + DisconnectSeconds;
        }

        private int FindOrAdd(PlayerRef player)
        {
            if (player == PlayerRef.None)
                return -1;
            int slot = Find(player);
            if (slot >= 0)
                return slot;

            slot = Find(PlayerRef.None);
            if (slot >= 0)
                _entries[slot].Player = player;
            return slot;
        }

        private int Find(PlayerRef player)
        {
            for (int i = 0; i < _entries.Length; i++)
                if (_entries[i].Player == player)
                    return i;
            return -1;
        }
    }
}

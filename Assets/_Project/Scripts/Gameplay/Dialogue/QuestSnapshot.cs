using System;

namespace Game.Gameplay.Dialogue
{
    public sealed class QuestSnapshot
    {
        public ulong States { get; private set; }
        public event Action<ulong> Changed;

        internal void Sync(ulong states)
        {
            if (States == states) return;
            States = states;
            Changed?.Invoke(states);
        }
    }
}

namespace Game.Core
{
    public readonly struct AudioHandle
    {
        public readonly int Slot;
        public readonly ulong Generation;

        public AudioHandle(int slot, ulong generation)
        {
            Slot = slot;
            Generation = generation;
        }
    }
}

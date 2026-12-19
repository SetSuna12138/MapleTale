namespace Game.Core
{
    public readonly struct InputContextHandle
    {
        internal InputContextStack Owner { get; }
        internal long Id { get; }

        internal InputContextHandle(InputContextStack owner, long id)
        {
            Owner = owner;
            Id = id;
        }
    }
}

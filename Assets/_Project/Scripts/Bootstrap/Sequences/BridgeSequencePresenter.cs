using Game.Gameplay;
using Game.Network;
using UnityEngine;

namespace Game.Bootstrap
{
    internal sealed class BridgeSequencePresenter
    {
        private readonly BridgeDragon _dragon;
        private readonly ForestWard _ward;

        internal BridgeSequenceController Controller { get; } = new();

        internal BridgeSequencePresenter(BridgeDragon dragon, ForestWard ward)
        {
            _dragon = dragon;
            _ward = ward;
        }

        internal void Present(CellStreamingState state, GameObject canvas)
        {
            Controller.Present(state, canvas);
            _dragon.Present(Controller);
            _ward.Present(Controller);
        }

        internal void Restore()
        {
            Controller.Restore();
            _dragon.Hide();
            _ward.Hide();
        }

        internal void Dispose() => _ward.Dispose();
    }
}

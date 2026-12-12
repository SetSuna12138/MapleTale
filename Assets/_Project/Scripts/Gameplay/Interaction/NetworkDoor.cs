using Fusion;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    public sealed class NetworkDoor : NetworkBehaviour
    {
        [SerializeField] private GameObject _closedPanel;

        [Networked, OnChangedRender(nameof(ApplyState))]
        public bool IsOpen { get; private set; }

        public override void Spawned() => ApplyState();

        internal bool TryOpen()
        {
            if (!Object.HasStateAuthority || IsOpen)
            {
                return false;
            }

            IsOpen = true;
            ApplyState();
            return true;
        }

        private void ApplyState() => _closedPanel.SetActive(!IsOpen);
    }
}
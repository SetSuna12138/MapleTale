using Fusion;
using Game.Network;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    public sealed class NetworkDoor : NetworkBehaviour
    {
        [SerializeField] private GameObject _closedPanel;
        private CellSceneManager _scenes;
        private int _cell;

        [Networked, OnChangedRender(nameof(ApplyState))]
        public bool IsOpen { get; private set; }

        public override void Spawned()
        {
            _scenes = (CellSceneManager)Runner.SceneManager;
            _cell = _scenes.Route.CellAt(_closedPanel.transform.position.z);
            _scenes.OnCellReadinessChanged += OnCellReadinessChanged;
            ApplyState();
        }

        internal bool TryOpen()
        {
            if (!Object.HasStateAuthority || IsOpen || !_scenes.IsReady(_cell))
                return false;

            IsOpen = true;
            ApplyState();
            return true;
        }

        private void OnCellReadinessChanged(int cell, bool ready)
        {
            if (cell == _cell)
                _closedPanel.SetActive(ready && !IsOpen);
        }

        private void ApplyState() => _closedPanel.SetActive(_scenes.IsReady(_cell) && !IsOpen);

        public override void Despawned(NetworkRunner runner, bool hasState) => Unsubscribe();

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_scenes != null)
                _scenes.OnCellReadinessChanged -= OnCellReadinessChanged;
            _scenes = null;
        }
    }
}

using Fusion;
using UnityEngine;

namespace Game.Gameplay
{
    public sealed class LocalPlayerCamera : NetworkBehaviour
    {
        [SerializeField] private GameObject _localCamera;

        public override void Spawned()
        {
            _localCamera.SetActive(Object.HasInputAuthority);
        }
    }
}

using UnityEngine;

namespace Game.Gameplay
{
    public sealed class LocalPlayerAnchor
    {
        public Transform Target { get; private set; }

        internal void Bind(Transform target) => Target = target;

        internal void Unbind(Transform target)
        {
            if (Target == target)
                Target = null;
        }
    }
}

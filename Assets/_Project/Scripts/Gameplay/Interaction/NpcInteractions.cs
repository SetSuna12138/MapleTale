using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    public sealed class NpcInteractions
    {
        private readonly List<NpcActor> _actors = new();
        public IReadOnlyList<NpcActor> Actors => _actors;
        public NpcActor Nearby { get; private set; }
        public event Action<NpcActor> Requested;

        internal void Add(NpcActor actor) => _actors.Add(actor);
        internal void Remove(NpcActor actor)
        {
            _actors.Remove(actor);
            if (Nearby == actor) Clear();
        }

        internal void Clear() => Nearby = null;

        internal bool Scan(Vector3 player, bool pressed)
        {
            Nearby = null;
            float best = float.PositiveInfinity;
            foreach (var actor in _actors)
            {
                float distance = (actor.transform.position - player).sqrMagnitude;
                float range = actor.Data.InteractionRange;
                if (distance > range * range || distance >= best) continue;
                best = distance;
                Nearby = actor;
            }
            if (Nearby == null) return false;
            if (pressed) Requested?.Invoke(Nearby);
            return true;
        }
    }
}

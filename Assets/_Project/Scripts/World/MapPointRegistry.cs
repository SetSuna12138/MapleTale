using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.World
{
    public sealed class MapPointRegistry : IMapPointRegistry
    {
        private readonly Dictionary<string, IMapPoint> _points = new(StringComparer.Ordinal);
        public event Action Changed;
        public IReadOnlyCollection<IMapPoint> Points => _points.Values;

        public bool TryGet(string id, out IMapPoint point)
        {
            point = null;
            return id != null && _points.TryGetValue(id, out point);
        }

        internal bool Register(IMapPoint point)
        {
            if (string.IsNullOrWhiteSpace(point.Id) || !_points.TryAdd(point.Id, point))
                return false;
            Changed?.Invoke();
            return true;
        }

        internal void Remove(string id, IMapPoint owner)
        {
            if (!TryGet(id, out var current) || !ReferenceEquals(current, owner))
                return;
            _points.Remove(id);
            Changed?.Invoke();
        }
    }
}

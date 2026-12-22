using System;

namespace Game.World
{
    public enum RouteStatus { Idle, Searching, Found, Unreachable, LimitReached }

    // Four-way A*. The caller supplies edge checks and a per-tick expansion budget.
    public sealed class GridSearch
    {
        public delegate bool Step(int fromX, int fromZ, int x, int z, float fromHeight, out float height);
        private struct Node
        {
            public int Cost, Parent, HeapIndex, Estimate, Stamp;
            public float Height;
        }

        private readonly int _radius, _side;
        private readonly Node[] _nodes;
        private readonly int[] _heap, _route;
        private int _stamp, _count, _goalX, _goalZ, _range;
        private bool _boundary;
        private int _nearest, _nearestDistance;
        public RouteStatus Status { get; private set; }
        public int Length { get; private set; }

        public GridSearch(int radius)
        {
            if (radius < 1 || radius > 512) throw new ArgumentOutOfRangeException(nameof(radius));
            _radius = radius;
            _side = 2 * radius + 1;
            _nodes = new Node[_side * _side];
            _heap = new int[_nodes.Length];
            _route = new int[_nodes.Length];
        }

        public void Begin(int x, int z, int range, float height)
        {
            if (range < 0) throw new ArgumentOutOfRangeException(nameof(range));
            if (++_stamp == int.MaxValue)
            {
                Array.Clear(_nodes, 0, _nodes.Length);
                _stamp = 1;
            }
            _goalX = x;
            _goalZ = z;
            _range = range;
            _boundary = false;
            _count = Length = 0;
            Status = RouteStatus.Searching;
            _nearest = _nodes.Length / 2;
            _nearestDistance = Distance(0, 0);
            Push(_nearest, -1, 0, height, _nearestDistance);
        }

        private int Distance(int x, int z) => Math.Abs(x - _goalX) + Math.Abs(z - _goalZ);

        public RouteStatus Advance(int budget, Step step)
        {
            while (Status == RouteStatus.Searching && budget-- > 0)
            {
                int current = Pop();
                int x = current % _side - _radius;
                int z = current / _side - _radius;
                int distance = Distance(x, z);
                if (distance <= _range) return Trace(current);
                if (distance < _nearestDistance)
                {
                    _nearest = current;
                    _nearestDistance = distance;
                }
                Visit(current, x + 1, z, step);
                Visit(current, x - 1, z, step);
                Visit(current, x, z + 1, step);
                Visit(current, x, z - 1, step);
                if (_count == 0) Status = _boundary ? RouteStatus.LimitReached : RouteStatus.Unreachable;
            }
            return Status;
        }

        // Only map commands may explicitly accept a reachable prefix.
        public bool TryFinishNearest()
        {
            if (Status == RouteStatus.Idle || Status == RouteStatus.Found || _nodes[_nearest].Parent < 0)
                return false;
            Trace(_nearest);
            return true;
        }

        private RouteStatus Trace(int current)
        {
            while (_nodes[current].Parent >= 0)
            {
                _route[Length++] = current;
                current = _nodes[current].Parent;
            }
            return Status = RouteStatus.Found;
        }

        public void Point(int index, out int x, out int z, out float height)
        {
            if (index < 0 || index >= Length) throw new ArgumentOutOfRangeException(nameof(index));
            int id = _route[Length - index - 1];
            x = id % _side - _radius;
            z = id / _side - _radius;
            height = _nodes[id].Height;
        }

        private void Visit(int parent, int x, int z, Step step)
        {
            if (Math.Abs(x) > _radius || Math.Abs(z) > _radius)
            {
                _boundary = true;
                return;
            }
            int id = (z + _radius) * _side + x + _radius;
            ref Node node = ref _nodes[id];
            int cost = _nodes[parent].Cost + 1;
            if (node.Stamp == _stamp && (node.HeapIndex < 0 || node.Cost <= cost)) return;
            if (step(parent % _side - _radius, parent / _side - _radius, x, z, _nodes[parent].Height, out float height))
                Push(id, parent, cost, height, cost + Distance(x, z));
        }

        private bool Before(int a, int b) => _nodes[a].Estimate == _nodes[b].Estimate
            ? _nodes[a].Cost > _nodes[b].Cost : _nodes[a].Estimate < _nodes[b].Estimate;

        private void Set(int slot, int id)
        {
            _heap[slot] = id;
            _nodes[id].HeapIndex = slot;
        }

        private void Push(int id, int parent, int cost, float height, int estimate)
        {
            ref Node node = ref _nodes[id];
            int slot = node.Stamp == _stamp ? node.HeapIndex : _count++;
            node.Stamp = _stamp;
            node.Parent = parent;
            node.Height = height;
            node.Cost = cost;
            node.Estimate = estimate;
            while (slot > 0 && Before(id, _heap[(slot - 1) / 2]))
            {
                Set(slot, _heap[(slot - 1) / 2]);
                slot = (slot - 1) / 2;
            }
            Set(slot, id);
        }

        private int Pop()
        {
            int first = _heap[0], last = _heap[--_count];
            _nodes[first].HeapIndex = -1;
            if (_count == 0) return first;
            int slot = 0;
            while (slot * 2 + 1 < _count)
            {
                int child = slot * 2 + 1;
                if (child + 1 < _count && Before(_heap[child + 1], _heap[child])) child++;
                if (!Before(_heap[child], last)) break;
                Set(slot, _heap[child]);
                slot = child;
            }
            Set(slot, last);
            return first;
        }
    }
}

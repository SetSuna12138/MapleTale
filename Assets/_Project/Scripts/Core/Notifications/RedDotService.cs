using System;
using System.Collections.Generic;

namespace Game.Core
{
    public interface IRedDotService
    {
        IEnumerable<RedDotNode> Nodes { get; }
        RedDotNode Register(string path);
        RedDotNode Find(string path);
        int GetCount(string path);
        void SetCount(string path, int count, string reason);
        void Remove(string path);
        IDisposable Batch();
    }

    internal sealed class RedDotTree
    {
        internal readonly Dictionary<string, RedDotNode> Index = new(StringComparer.Ordinal);
        internal RedDotNode Register(string path)
        {
            if (Index.TryGetValue(path, out var node)) return node;
            int split = path.LastIndexOf('/');
            if (split == path.Length - 1 || split == 0 || (split < 0 && path != RedDotKeys.Root))
                throw new ArgumentException("Invalid notification path: " + path);
            var parent = split < 0 ? null : Register(path.Substring(0, split));
            if (parent != null && parent.IsLeaf && parent.Visible)
                throw new InvalidOperationException("Cannot add children to a populated leaf.");
            return Index[path] = new RedDotNode(path, parent);
        }
    }

    public sealed class RedDotService : IRedDotService
    {
        private readonly RedDotTree _tree = new();
        private readonly Queue<RedDotNode> _pending = new();
        private readonly HashSet<RedDotNode> _dirty = new();
        private int _depth;
        private bool _publishing;
        public IEnumerable<RedDotNode> Nodes => _tree.Index.Values;
        public RedDotNode Register(string path) => _tree.Register(path);
        public RedDotNode Find(string path) => _tree.Index.TryGetValue(path, out var node) ? node : null;
        public int GetCount(string path) => Find(path)?.Count ?? 0;

        public void SetCount(string path, int count, string reason)
        {
            var node = Register(path);
            if (!node.IsLeaf) throw new InvalidOperationException("Only leaves can be updated: " + path);
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            int delta = count - node.Count;
            if (delta == 0) return;
            if (delta > int.MaxValue - _tree.Index[RedDotKeys.Root].Count) throw new OverflowException();
            var now = DateTime.UtcNow;
            for (var current = node; current != null; current = current.Parent)
            {
                current.Count += delta;
                current.Reason = reason;
                current.Updated = now;
                if (_dirty.Add(current)) _pending.Enqueue(current);
            }
            Flush();
        }

        public void Remove(string path)
        {
            var node = Find(path);
            if (node == null) return;
            if (node.Parent == null) throw new InvalidOperationException("Cannot remove root.");
            using (Batch()) RemoveBranch(node);
        }

        private void RemoveBranch(RedDotNode node)
        {
            while (!node.IsLeaf) RemoveBranch(node.Children[node.Children.Count - 1]);
            SetCount(node.Key, 0, "移除节点");
            node.Parent.Children.Remove(node);
            _tree.Index.Remove(node.Key);
        }

        public IDisposable Batch() => new Scope(this);
        private sealed class Scope : IDisposable
        {
            private RedDotService _owner;
            internal Scope(RedDotService owner) { _owner = owner; owner._depth++; }
            public void Dispose()
            {
                var owner = _owner;
                if (owner == null) return;
                _owner = null;
                owner._depth--;
                owner.Flush();
            }
        }

        private void Flush()
        {
            if (_depth != 0 || _publishing) return;
            _publishing = true;
            try
            {
                while (_pending.Count > 0)
                {
                    var node = _pending.Dequeue();
                    _dirty.Remove(node);
                    node.Publish();
                }
            }
            finally { _publishing = false; }
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Core
{
    public sealed class RedDotNode
    {
        public string Key { get; }
        public RedDotNode Parent { get; }
        public int Count { get; internal set; }
        public bool Visible => Count > 0;
        public string Reason { get; internal set; }
        public DateTime Updated { get; internal set; }
        public event Action<bool> Changed;
        public event Action<int> CountChanged;
        internal int Published;
        internal readonly List<RedDotNode> Children = new();
        public bool IsLeaf => Children.Count == 0;

        internal RedDotNode(string key, RedDotNode parent)
        {
            Key = key;
            Parent = parent;
            parent?.Children.Add(this);
        }

        internal void Publish()
        {
            if (Published == Count) return;
            bool toggle = (Published == 0) != (Count == 0);
            Published = Count;
            if (toggle) Changed?.Invoke(Visible);
            CountChanged?.Invoke(Count);
        }
    }
}

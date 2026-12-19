using System;
using System.Collections.Generic;

namespace Game.UI
{
    public sealed class UIStack : IUIStack
    {
        private sealed class Entry
        {
            public readonly UIHandle Handle = new();
            public IUIView View;
            public UILayer Layer;
            public bool CoversBelow;
            public bool Covered;
        }

        private readonly List<Entry> _entries = new();

        public UIHandle Push(IUIView view, UILayer layer, bool coversBelow = false)
        {
            if (view == null)
                throw new ArgumentNullException(nameof(view));

            foreach (var open in _entries)
            {
                if (ReferenceEquals(open.View, view))
                    return open.Handle;
            }

            var entry = new Entry { View = view, Layer = layer, CoversBelow = coversBelow };
            Insert(entry);
            view.OnOpen();
            Refresh();
            return entry.Handle;
        }

        private void Insert(Entry entry)
        {
            int index = _entries.Count;
            while (index > 0 && _entries[index - 1].Layer > entry.Layer)
                index--;
            _entries.Insert(index, entry);
        }

        public bool Close(UIHandle handle)
        {
            int index = Find(handle);
            if (index < 0)
                return false;

            var entry = _entries[index];
            _entries.RemoveAt(index);
            entry.View.OnClose();
            Refresh();
            return true;
        }

        public bool BringToFront(UIHandle handle)
        {
            int index = Find(handle);
            if (index < 0)
                return false;

            var entry = _entries[index];
            _entries.RemoveAt(index);
            Insert(entry);
            Refresh();
            return true;
        }

        private int Find(UIHandle handle)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].Handle == handle)
                    return i;
            return -1;
        }

        private Entry Top(UILayer layer)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].Layer == layer)
                    return _entries[i];
            return null;
        }

        public bool IsOpen(UIHandle handle) => Find(handle) >= 0;
        public IUIView Peek(UILayer layer) => Top(layer)?.View;
        public bool Pop(UILayer layer) => Close(Top(layer)?.Handle);

        private void Refresh()
        {
            bool covered = false;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                entry.View.SetOrder((int)entry.Layer * 100 + i);
                if (entry.Covered != covered)
                {
                    entry.Covered = covered;
                    if (covered)
                        entry.View.OnCovered();
                    else
                        entry.View.OnRevealed();
                }
                covered |= entry.CoversBelow;
            }
        }
    }
}

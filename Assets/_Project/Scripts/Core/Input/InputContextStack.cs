using System;
using System.Collections.Generic;

namespace Game.Core
{
    public sealed class InputContextStack : IInputContextStack
    {
        private readonly List<(long Id, InputContext Context)> _entries = new(8);
        private long _version;

        public event Action OnChanged;
        public InputCapability EffectiveCapabilities { get; private set; } = InputCapability.All;
        public CursorPolicy Cursor { get; private set; } = CursorPolicy.Inherit;

        public InputContextHandle Push(InputContext context)
        {
            var handle = new InputContextHandle(this, ++_version);
            _entries.Add((handle.Id, context));
            Refresh();
            return handle;
        }

        public bool Remove(InputContextHandle handle)
        {
            if (handle.Owner != this)
                return false;

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Id != handle.Id)
                    continue;

                _entries.RemoveAt(i);
                _version++;
                Refresh();
                return true;
            }

            return false;
        }

        public bool IsAllowed(InputCapability capability)
        {
            return (EffectiveCapabilities & capability) == capability;
        }

        public bool TryCancel()
        {
            if (!IsAllowed(InputCapability.Cancel))
                return false;

            long version = _version;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                InputContext context = _entries[i].Context;
                if ((context.Block & InputCapability.Cancel) != 0)
                    return false;

                if (context.Cancel == null)
                    continue;

                // 回调可能关闭窗口或打开确认框，同一次取消不能再传给变化后的栈。
                if (context.Cancel() || version != _version)
                    return true;
            }

            return false;
        }

        private void Refresh()
        {
            // 仅栈变化时重算，未声明的能力沿用下层，同层禁止优先。
            InputCapability allowed = InputCapability.All;
            CursorPolicy cursor = CursorPolicy.Inherit;
            for (int i = 0; i < _entries.Count; i++)
            {
                InputContext context = _entries[i].Context;
                allowed = (allowed | context.Allow) & ~context.Block;
                if (context.Cursor != CursorPolicy.Inherit)
                    cursor = context.Cursor;
            }

            EffectiveCapabilities = allowed;
            Cursor = cursor;
            OnChanged?.Invoke();
        }
    }
}

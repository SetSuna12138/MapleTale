using System;

namespace Game.Core
{
    public readonly struct InputContext
    {
        public InputCapability Allow { get; }
        public InputCapability Block { get; }
        public CursorPolicy Cursor { get; }
        public Func<bool> Cancel { get; }

        public InputContext(InputCapability allow, InputCapability block, CursorPolicy cursor, Func<bool> cancel = null)
        {
            Allow = allow;
            Block = block;
            Cursor = cursor;
            Cancel = cancel;
        }
    }
}

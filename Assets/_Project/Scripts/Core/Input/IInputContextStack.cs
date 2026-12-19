using System;

namespace Game.Core
{
    public interface IInputContextStack
    {
        event Action OnChanged;
        InputCapability EffectiveCapabilities { get; }
        CursorPolicy Cursor { get; }
        InputContextHandle Push(InputContext context);
        bool Remove(InputContextHandle handle);
        bool IsAllowed(InputCapability capability);
        bool TryCancel();
    }
}

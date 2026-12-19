using Game.Core;
using System;

namespace Game.UI
{
    public static class UIInputContexts
    {
        private const InputCapability WindowBlock = InputCapability.Look | InputCapability.Attack |
            InputCapability.Skill | InputCapability.Dodge | InputCapability.Interact | InputCapability.ToggleCursor;

        public static InputContext Gameplay() =>
            new(InputCapability.None, InputCapability.None, CursorPolicy.Locked);

        public static InputContext FreeCursor() =>
            new(InputCapability.None, InputCapability.Look | InputCapability.Attack, CursorPolicy.Visible);

        public static InputContext Inventory(Func<bool> cancel) =>
            new(cancel == null ? InputCapability.None : InputCapability.Cancel, WindowBlock, CursorPolicy.Visible, cancel);

        public static InputContext Modal(Func<bool> cancel = null) =>
            new(cancel == null ? InputCapability.None : InputCapability.Cancel, WindowBlock | InputCapability.Move | InputCapability.Sprint |
                InputCapability.Jump | InputCapability.Shortcut |
                (cancel == null ? InputCapability.Cancel : InputCapability.None), CursorPolicy.Visible, cancel);
    }
}

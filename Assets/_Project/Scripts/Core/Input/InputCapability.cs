using System;

namespace Game.Core
{
    [Flags]
    public enum InputCapability
    {
        None = 0,
        Move = 1 << 0,
        Look = 1 << 1,
        Jump = 1 << 2,
        Sprint = 1 << 3,
        Attack = 1 << 4,
        Skill = 1 << 5,
        Dodge = 1 << 6,
        Interact = 1 << 7,
        UIPointer = 1 << 8,
        Navigate = 1 << 9,
        Submit = 1 << 10,
        Cancel = 1 << 11,
        Shortcut = 1 << 12,
        ToggleCursor = 1 << 13,
        All = Move | Look | Jump | Sprint | Attack | Skill | Dodge | Interact |
              UIPointer | Navigate | Submit | Cancel | Shortcut | ToggleCursor
    }
}

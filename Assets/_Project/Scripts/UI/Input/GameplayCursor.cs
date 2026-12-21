using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    [DefaultExecutionOrder(-450)]
    public sealed class GameplayCursor : MonoBehaviour
    {
        private IInputContextStack _input;
        private InputContextHandle _gameplay;
        private InputContextHandle _pointer;
        private bool _free;

        private void OnEnable()
        {
            _input = Services.Get<IInputContextStack>();
            _gameplay = _input.Push(UIInputContexts.Gameplay());
        }

        private void Update()
        {
            if (!Application.isFocused || !_input.IsAllowed(InputCapability.ToggleCursor))
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame && !keyboard.altKey.isPressed)
            {
                if (_free)
                {
                    _free = false;
                    _input.Remove(_pointer);
                }
                else
                    Release();
            }
            else if (_input.Cursor == CursorPolicy.Locked && Cursor.lockState != CursorLockMode.Locked)
            {
                // The editor can release the pointer independently of the stack.
                Release();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _input?.Cursor == CursorPolicy.Locked && _input.IsAllowed(InputCapability.ToggleCursor))
                Release();
        }

        private void Release()
        {
            if (_free)
                return;
            _free = true;
            _pointer = _input.Push(UIInputContexts.FreeCursor());
        }

        private void OnDisable()
        {
            _input.Remove(_gameplay);
            if (_free)
                _input.Remove(_pointer);
            _free = false;
            _input = null;
        }
    }
}

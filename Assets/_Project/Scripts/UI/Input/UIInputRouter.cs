using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Game.UI
{
    [DefaultExecutionOrder(-500)]
    public sealed class UIInputRouter : MonoBehaviour
    {
        private IInputContextStack _input;
        private CursorLockMode _originalLock;
        private bool _originalVisible;
        private InputSystemUIInputModule _module;
        private InputCapability _disabled;
        private bool _restoreNavigation;
        private EventSystem _events;

        private void OnEnable()
        {
            _input = Services.Get<IInputContextStack>();
            _originalLock = Cursor.lockState;
            _originalVisible = Cursor.visible;
            _input.OnChanged += Apply;
            Apply();
        }

        private InputCapability DisabledActions => (InputCapability.All & ~_input.EffectiveCapabilities) |
            (_input.Cursor == CursorPolicy.Locked ? InputCapability.UIPointer : InputCapability.None);

        private void Apply()
        {
            var policy = _input.Cursor;
            Cursor.lockState = policy == CursorPolicy.Inherit ? _originalLock :
                policy == CursorPolicy.Locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = policy == CursorPolicy.Inherit ? _originalVisible : policy == CursorPolicy.Visible;
            ApplyActions(DisabledActions);
        }

        private void Update()
        {
            var events = EventSystem.current;
            var module = events != null ? events.currentInputModule as InputSystemUIInputModule : null;
            if (module != _module)
            {
                ApplyActions(InputCapability.None);
                _module = module;
                _disabled = InputCapability.None;
                ApplyActions(DisabledActions);
            }

            if (module == null || module.cancel?.action?.WasPressedThisFrame() != true)
                return;
            if (_input.TryCancel() && events.sendNavigationEvents)
            {
                // 本次取消已消费，避免同一帧再次派发给新选中的控件。
                _events = events;
                _restoreNavigation = true;
                events.sendNavigationEvents = false;
            }
        }

        private void ApplyActions(InputCapability disabled)
        {
            if (_module == null)
                return;
            var changed = disabled ^ _disabled;
            _disabled = disabled;
            if ((changed & InputCapability.UIPointer) != 0)
            {
                bool enable = (disabled & InputCapability.UIPointer) == 0;
                Toggle(_module.point, enable);
                Toggle(_module.leftClick, enable);
                Toggle(_module.rightClick, enable);
                Toggle(_module.middleClick, enable);
                Toggle(_module.scrollWheel, enable);
            }
            if ((changed & InputCapability.Navigate) != 0)
                Toggle(_module.move, (disabled & InputCapability.Navigate) == 0);
            if ((changed & InputCapability.Submit) != 0)
                Toggle(_module.submit, (disabled & InputCapability.Submit) == 0);
            if ((changed & InputCapability.Cancel) != 0)
                Toggle(_module.cancel, (disabled & InputCapability.Cancel) == 0);
        }

        private static void Toggle(InputActionReference reference, bool enable)
        {
            if (reference == null || reference.action == null)
                return;
            if (enable)
                reference.action.Enable();
            else
                reference.action.Disable();
        }

        private void LateUpdate()
        {
            if (_restoreNavigation && _events != null)
                _events.sendNavigationEvents = true;
            _restoreNavigation = false;
        }

        private void OnDisable()
        {
            _input.OnChanged -= Apply;
            LateUpdate();
            ApplyActions(InputCapability.None);
            Cursor.lockState = _originalLock;
            Cursor.visible = _originalVisible;
        }
    }
}

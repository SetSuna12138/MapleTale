using System;
using UnityEngine;
using UnityEngine.InputSystem;

using Game.Core;
using Game.Foundation;

namespace Game.Gameplay.Player
{
    /// <summary>
    /// Reads and exposes player input for gameplay components.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        private static Func<Vector2, bool> _mouseAttackFilter;

        [SerializeField] private InputActionAsset _action;
        [SerializeField] private string _actionMapName = "Player";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _attack;
        private InputAction _skill;
        private InputAction _slam;
        private InputAction _dodge;
        private InputAction _interact;
        private int _attackFrame = -1;

        private IInputContextStack _contexts;
        private InputCapability _allowed;
        private InputCapability _blockedThisFrame;
        private int _blockedFrame = -1;

        internal event Action OnCapabilitiesChanged;

        public Vector2 Move => Allows(InputCapability.Move) ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => Allows(InputCapability.Look) ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpPressedThisFrame => Allows(InputCapability.Jump) && _jump.WasPressedThisFrame();
        public bool SprintHeld => Allows(InputCapability.Sprint) && _sprint.IsPressed();
        public bool AttackPressedThisFrame => Allows(InputCapability.Attack) && _attackFrame == Time.frameCount;
        public bool SkillPressedThisFrame => Allows(InputCapability.Skill) && _skill.WasPressedThisFrame();
        public bool SlamPressedThisFrame => Allows(InputCapability.Skill) && _slam.WasPressedThisFrame();
        public bool DodgePressedThisFrame => Allows(InputCapability.Dodge) && _dodge.WasPressedThisFrame();
        public bool InteractPressedThisFrame => Allows(InputCapability.Interact) && _interact.WasPressedThisFrame();
        public bool InteractHeld => Allows(InputCapability.Interact) && _interact.IsPressed();

        internal bool LookAllowedNextFrame => (_allowed & InputCapability.Look) != 0;

        internal bool Allows(InputCapability capability) =>
            (_allowed & capability) == capability &&
            (_blockedFrame != Time.frameCount || (_blockedThisFrame & capability) == 0);

        private void RefreshCapabilities()
        {
            // Input System 的按下状态在关窗后仍会保留到本帧结束。
            int frame = Time.frameCount;
            if (_blockedFrame != frame)
            {
                _blockedFrame = frame;
                _blockedThisFrame = InputCapability.None;
            }

            _blockedThisFrame |= InputCapability.All & ~_allowed;
            _allowed = _contexts.EffectiveCapabilities;
            if (!Allows(InputCapability.Attack))
                _attackFrame = -1;

            OnCapabilitiesChanged?.Invoke();
        }

        // The active HUD returns true for a press it consumes.
        public static void RegisterMouseAttackFilter(Func<Vector2, bool> filter)
        {
            _mouseAttackFilter = filter;
        }

        public static void UnregisterMouseAttackFilter(Func<Vector2, bool> filter)
        {
            if (_mouseAttackFilter == filter)
                _mouseAttackFilter = null;
        }

        public void Awake()
        {
            if(_action == null)
            {
                Log.Error("PlayerInputReader: No InputActionAsset assigned.");
                enabled = false;
                return;
            }

            _map = _action.FindActionMap(_actionMapName, true);
            _move = _map.FindAction("Move", true);
            _look = _map.FindAction("Look", true);
            _jump = _map.FindAction("Jump", true);
            _sprint = _map.FindAction("Sprint", true);
            _attack = _map.FindAction("Attack", true);
            _skill = _map.FindAction("Skill", true);
            _slam = _map.FindAction("Slam", true);
            _dodge = _map.FindAction("Dodge", true);
            _interact = _map.FindAction("Interact", true);
        }

        private void OnEnable()
        {
            if (_map == null)
                return;

            _allowed = InputCapability.All;
            if (Services.TryGet<IInputContextStack>(out _contexts))
            {
                _contexts.OnChanged += RefreshCapabilities;
                RefreshCapabilities();
            }

            _attack.performed += HandleAttack;
            _map.Enable();
        }

        private void OnDisable()
        {
            if (_map == null)
                return;

            if (_contexts != null)
            {
                _contexts.OnChanged -= RefreshCapabilities;
                _contexts = null;
            }

            _allowed = InputCapability.None;
            OnCapabilitiesChanged?.Invoke();
            _attack.performed -= HandleAttack;
            _attackFrame = -1;
            _map.Disable();
        }

        private void HandleAttack(InputAction.CallbackContext context)
        {
            if (!Allows(InputCapability.Attack))
                return;

            // Mouse position and activeControl can change before Update, even on a short click.
            if (context.control.device is Mouse mouse && _mouseAttackFilter?.Invoke(mouse.position.ReadValue()) == true)
                return;

            _attackFrame = Time.frameCount;
        }
    }
}

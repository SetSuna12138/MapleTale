using UnityEngine;
using UnityEngine.InputSystem;

using Game.Foundation;

namespace Game.Gameplay.Player
{
    /// <summary>
    /// Reads and exposes player input for gameplay components.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _action;
        [SerializeField] private string _actionMapName = "Player";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _attack;
        private InputAction _skill;
        private InputAction _dodge;
        private InputAction _interact;

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 Look => _look.ReadValue<Vector2>();
        public bool JumpPressedThisFrame => _jump.WasPressedThisFrame();
        public bool SprintHeld => _sprint.IsPressed();
        public bool AttackPressedThisFrame => _attack.WasPressedThisFrame();
        public bool SkillPressedThisFrame => _skill.WasPressedThisFrame();
        public bool DodgePressedThisFrame => _dodge.WasPressedThisFrame();
        public bool InteractPressedThisFrame => _interact.WasPressedThisFrame();
        public bool InteractHeld => _interact.IsPressed();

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
            _dodge = _map.FindAction("Dodge", true);
            _interact = _map.FindAction("Interact", true);
        }

        private void OnEnable()
        {
            _map?.Enable();
        }

        private void OnDisable()
        {
            _map?.Disable();
        }
    }
}

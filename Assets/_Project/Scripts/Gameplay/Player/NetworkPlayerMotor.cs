using Fusion;
using Game.Gameplay.Combat;
using Game.Gameplay.player;
using Game.Network;
using UnityEngine;

namespace Game.Gameplay.Player
{
    [RequireComponent(typeof(NetworkCharacterController), typeof(PlayerInputReader), typeof(NetworkPlayerCombat))]
    [RequireComponent(typeof(NetworkPlayerHealth), typeof(NetworkPlayerRevive), typeof(PlayerPresentation))]
    public sealed class NetworkPlayerMotor : NetworkBehaviour, ICellActivity
    {
        [SerializeField] private Transform _view;
        [SerializeField] private float _walkSpeed = 6f;
        [SerializeField] private float _sprintSpeed = 9f;
        [Networked] private int LastJumpSequence { get; set; }
        [Networked] private TickTimer JumpBuffer { get; set; }
        [Networked] private TickTimer GroundGrace { get; set; }

        public int RetainedCell { get; private set; }
        private NetworkPlayerHealth _health;
        private NetworkPlayerRevive _revive;
        private NetworkCharacterController _motor;
        private CharacterController _controller;
        private CellSceneManager _cells;
        private NetworkPlayerCombat _combat;
        private PlayerInputReader _reader;
        private NetworkEvents _events;
        private int _jumpSequence;
        private int _attackSequence;
        private int _skillSequence;
        private int _dodgeSequence;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        public override void Spawned()
        {
            _motor = GetComponent<NetworkCharacterController>();
            _controller = GetComponent<CharacterController>();
            _cells = Runner.SceneManager as CellSceneManager;
            _combat = GetComponent<NetworkPlayerCombat>();
            _health = GetComponent<NetworkPlayerHealth>();
            _revive = GetComponent<NetworkPlayerRevive>();
            if (Object.HasStateAuthority)
            {
                _cells?.RegisterActivity(this);
                _spawnPosition = transform.position;
                _spawnRotation = transform.rotation;
            }

            if (!Object.HasInputAuthority)
                return;

            _reader = GetComponent<PlayerInputReader>();
            _reader.enabled = true;
            _events = Runner.GetComponent<NetworkEvents>();
            _events.OnInput.AddListener(CollectInput);
        }

        private void Update()
        {
            if (_reader == null)
                return;

            if (_reader.JumpPressedThisFrame)
                _jumpSequence++;

            if (_reader.AttackPressedThisFrame)
                _attackSequence++;

            if (_reader.SkillPressedThisFrame)
                _skillSequence++;

            if (_reader.DodgePressedThisFrame)
                _dodgeSequence++;
        }

        private void CollectInput(NetworkRunner runner, NetworkInput input)
        {
            var forward = Vector3.ProjectOnPlane(_view.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var stick = _reader.Move;
            var direction = Vector3.ClampMagnitude(forward * stick.y + right * stick.x, 1f);

            input.Set(new PlayerTickInput
            {
                WorldMove = new Vector2(direction.x, direction.z),
                Sprint = _reader.SprintHeld,
                JumpSequence = _jumpSequence,
                AttackSequence = _attackSequence,
                SkillSequence = _skillSequence,
                DodgeSequence = _dodgeSequence,
                InteractHeld = _reader.InteractHeld
            });
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority && !Object.HasInputAuthority)
                return;

            bool hasInput = GetInput(out PlayerTickInput input);
            _combat.Simulate(_health.CanAct, hasInput, input);

            if (HasStateAuthority && _cells != null)
            {
                bool pending = _health.IsDowned || _combat.CurrentAction == PlayerCombatAction.BasicAttack ||
                               _combat.CurrentAction == PlayerCombatAction.Skill;
                RetainedCell = pending ? Mathf.Max(RetainedCell, _cells.Route.CellAt(transform.position.z)) : 0;
            }

            if (_health.IsDowned)
            {
                if (hasInput)
                    LastJumpSequence = input.JumpSequence;

                StopHorizontalMovement();
                Move(Vector3.zero);

                if (Object.HasStateAuthority)
                    _revive.Advance(_health);

                return;
            }

            bool dodging = _combat.CurrentAction == PlayerCombatAction.Dodge;
            if (!hasInput && !dodging)
                return;

            if (_motor.Grounded)
                GroundGrace = TickTimer.CreateFromSeconds(Runner, 0.1f);

            if (hasInput && input.JumpSequence != LastJumpSequence)
            {
                LastJumpSequence = input.JumpSequence;
                JumpBuffer = TickTimer.CreateFromSeconds(Runner, 0.12f);
            }

            if (dodging)
            {
                Vector3 velocity = _combat.GetDodgeVelocity();
                _motor.Velocity = new Vector3(velocity.x, _motor.Velocity.y, velocity.z);
                _motor.maxSpeed = _combat.DodgeSpeed;
                Move(velocity);
                return;
            }

            if (!JumpBuffer.ExpiredOrNotRunning(Runner) &&
                !GroundGrace.ExpiredOrNotRunning(Runner))
            {
                _motor.Jump(ignoreGrounded: true);
                JumpBuffer = default;
                GroundGrace = default;
            }

            _motor.maxSpeed = input.Sprint ? _sprintSpeed : _walkSpeed;
            Move(new Vector3(input.WorldMove.x, 0f, input.WorldMove.y));
        }

        private void Move(Vector3 direction)
        {
            float previousZ = transform.position.z;
            _motor.Move(direction);

            if (_cells == null)
                return;

            var position = transform.position;
            float limited = _cells.LimitZ(previousZ, position.z);
            if (limited >= position.z)
                return;

            position.z = limited;
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            var velocity = _motor.Velocity;
            velocity.z = 0f;
            _motor.Velocity = velocity;
        }

        internal void StopOnDowned()
        {
            _combat.Interrupt();
            JumpBuffer = default;
            GroundGrace = default;
            StopHorizontalMovement();
        }

        internal void ResetForRetry()
        {
            if (!Object.HasStateAuthority)
                return;

            bool hasInput = GetInput(out PlayerTickInput input);
            if (hasInput)
                LastJumpSequence = input.JumpSequence;

            _combat.ResetForRetry(hasInput, input);
            _revive.Clear();
            RetainedCell = 0;
            JumpBuffer = default;
            GroundGrace = default;
            _motor.Velocity = Vector3.zero;
            _motor.Grounded = false;
            _motor.maxSpeed = _walkSpeed;
            _motor.Teleport(_spawnPosition, _spawnRotation);
        }

        private void StopHorizontalMovement() => _motor.Velocity = new Vector3(0, _motor.Velocity.y, 0);

        private void OnDisable()
        {
            if (_cells != null)
                _cells.UnregisterActivity(this);
            if (_events != null)
                _events.OnInput.RemoveListener(CollectInput);
        }
    }
}

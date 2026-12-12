using Fusion;
using Game.Gameplay.Combat;
using Game.Gameplay.player;
using Game.Network;
using Game.World;
using UnityEngine;

namespace Game.Gameplay.Player
{
    [RequireComponent(typeof(NetworkCharacterController), typeof(PlayerInputReader), typeof(NetworkPlayerCombat))]
    public sealed class NetworkPlayerMotor : NetworkBehaviour
    {
        private const int RescueDurationTicks = 120;
        private const float RescueRange = 2f;
        private const float RescueBarWidth = 0.9f;

        [SerializeField] private Transform _view;
        [SerializeField] private float _walkSpeed = 6f;
        [SerializeField] private float _sprintSpeed = 9f;
        [SerializeField, Min(1)] private int _maxHp = 2;
        [SerializeField] private Transform _visual;
        [SerializeField] private Transform _rescueBar;

        [Networked, OnChangedRender(nameof(ApplyDownedPose))]
        public int Hp { get; private set; }
        public bool IsDowned => Hp == 0;
        internal int EncounterEntryTick { get; private set; }

        [Networked] public PlayerRef Rescuer { get; private set; }
        [Networked, OnChangedRender(nameof(ApplyRescueProgress))]
        public int RescueProgressTicks { get; private set; }

        [Networked] private int LastJumpSequence { get; set; }
        [Networked] private NetworkId EncounterId { get; set; }
        [Networked] private TickTimer JumpBuffer { get; set; }
        [Networked] private TickTimer GroundGrace { get; set; }

        private readonly Collider[] _rescueCandidates = new Collider[4];
        private int _playerMask;
        private NetworkCharacterController _motor;
        private CharacterController _controller;
        private CellSceneManager _cells;
        private NetworkPlayerCombat _combat;
        private PlayerInputReader _reader;
        private NetworkEvents _events;
        private GrayboxTarget _encounter;
        private int _jumpSequence;
        private int _attackSequence;
        private int _skillSequence;
        private int _dodgeSequence;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _standingPosition;
        private Quaternion _standingRotation;

        private void Awake()
        {
            _standingPosition = _visual.localPosition;
            _standingRotation = _visual.localRotation;
        }

        public override void Spawned()
        {
            _motor = GetComponent<NetworkCharacterController>();
            _controller = GetComponent<CharacterController>();
            _cells = Runner.SceneManager as CellSceneManager;
            _combat = GetComponent<NetworkPlayerCombat>();
            if (Object.HasStateAuthority)
            {
                Hp = _maxHp;
                _spawnPosition = transform.position;
                _spawnRotation = transform.rotation;
                _playerMask = LayerMask.GetMask("Player");
                EncounterEntryTick = Runner.Tick.Raw;
                if (Runner.TryGetComponent<PlayerSpawner>(out var spawner) && spawner.Encounter != null &&
                    spawner.Encounter.TryGetComponent(out _encounter))
                {
                    EncounterId = _encounter.Object.Id;
                    _encounter.RegisterPlayer(this);
                }
            }

            ApplyDownedPose();
            ApplyRescueProgress();

            if (!Object.HasInputAuthority)
                return;

            _reader = GetComponent<PlayerInputReader>();
            _reader.enabled = true;
            _events = Runner.GetComponent<NetworkEvents>();
            _events.OnInput.AddListener(CollectInput);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (runner.IsServer && _encounter != null)
                _encounter.UnregisterPlayer(this);

            _encounter = null;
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
            bool encounterOpen = IsEncounterOpen();
            _combat.Simulate(!IsDowned && encounterOpen, hasInput, input);

            if (IsDowned)
            {
                if (hasInput)
                    LastJumpSequence = input.JumpSequence;

                StopHorizontalMovement();
                Move(Vector3.zero);

                if (Object.HasStateAuthority)
                {
                    if (encounterOpen)
                        AdvanceRescue();
                    else if (Rescuer != PlayerRef.None)
                        ClearRescue();
                }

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

            if (_cells == null || previousZ >= ForestCellSeam.BoundaryZ ||
                transform.position.z <= ForestCellSeam.HoldZ ||
                (_cells.State != null && _cells.State.CanEnterNextCell))
                return;

            var position = transform.position;
            position.z = ForestCellSeam.HoldZ;
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
            var velocity = _motor.Velocity;
            velocity.z = 0f;
            _motor.Velocity = velocity;
        }

        private bool IsEncounterOpen()
        {
            if (!EncounterId.IsValid)
                return true;

            if (_encounter == null && Runner.TryFindObject(EncounterId, out var encounter))
                encounter.TryGetComponent(out _encounter);

            return _encounter != null && _encounter.Result == GrayboxRoundResult.InProgress;
        }

        internal void TakeEnemyHit(int damage)
        {
            if (!Object.HasStateAuthority || IsDowned || _combat.IsInvulnerable)
                return;

            Hp = Mathf.Max(0, Hp - damage);
            if (!IsDowned)
                return;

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
            ClearRescue();
            JumpBuffer = default;
            GroundGrace = default;
            _motor.Velocity = Vector3.zero;
            _motor.Grounded = false;
            _motor.maxSpeed = _walkSpeed;
            _motor.Teleport(_spawnPosition, _spawnRotation);
            Hp = _maxHp;
        }

        private void StopHorizontalMovement() => _motor.Velocity = new Vector3(0, _motor.Velocity.y, 0);

        private void AdvanceRescue()
        {
            if (Rescuer == PlayerRef.None)
            {
                Rescuer = FindRescuer();
                if (Rescuer == PlayerRef.None)
                    return;
            }
            else if (!Runner.TryGetPlayerObject(Rescuer, out var avatar) ||
                     !avatar.TryGetComponent<NetworkPlayerMotor>(out var player) ||
                     !CanRescue(player))
            {
                ClearRescue();
                return;
            }

            RescueProgressTicks++;
            if (RescueProgressTicks >= RescueDurationTicks)
            {
                Hp = 1;
                ClearRescue();
            }
        }

        private PlayerRef FindRescuer()
        {
            int count = Runner.GetPhysicsScene().OverlapSphere(
                transform.position + Vector3.up * 0.9f, RescueRange,
                _rescueCandidates, _playerMask, QueryTriggerInteraction.Ignore);
            PlayerRef selected = PlayerRef.None;
            for (int i = 0; i < count; i++)
            {
                if (!_rescueCandidates[i].TryGetComponent<NetworkPlayerMotor>(out var player) ||
                    !CanRescue(player))
                    continue;

                PlayerRef candidate = player.Object.InputAuthority;
                if (selected == PlayerRef.None || candidate.AsIndex < selected.AsIndex)
                    selected = candidate;
            }

            return selected;
        }

        private bool CanRescue(NetworkPlayerMotor player)
        {
            if (player.Runner != Runner || player.IsDowned || player.EncounterEntryTick == Runner.Tick.Raw ||
                (player.transform.position - transform.position).sqrMagnitude > RescueRange * RescueRange)
                return false;

            PlayerRef playerRef = player.Object.InputAuthority;
            return Runner.IsPlayerValid(playerRef) &&
                   Runner.TryGetInputForPlayer(playerRef, out PlayerTickInput input) && input.InteractHeld;
        }

        private void ClearRescue()
        {
            Rescuer = PlayerRef.None;
            RescueProgressTicks = 0;
        }

        private void ApplyRescueProgress()
        {
            int ticks = RescueProgressTicks;
            if (ticks > 0)
            {
                float width = RescueBarWidth * ticks / RescueDurationTicks;
                Vector3 offset = _rescueBar.localPosition;
                offset.x = (width - RescueBarWidth) * 0.5f;
                Vector3 scale = _rescueBar.localScale;
                scale.x = width;
                _rescueBar.localPosition = offset;
                _rescueBar.localScale = scale;
            }

            _rescueBar.gameObject.SetActive(ticks > 0);
        }

        private void ApplyDownedPose()
        {
            Vector3 position = _standingPosition;
            Quaternion rotation = _standingRotation;
            if (IsDowned)
            {
                position.y *= 0.4f;
                rotation *= Quaternion.Euler(0, 0, 90);
            }

            _visual.SetLocalPositionAndRotation(position, rotation);
        }

        private void OnDisable()
        {
            if (_events != null)
                _events.OnInput.RemoveListener(CollectInput);
        }
    }
}

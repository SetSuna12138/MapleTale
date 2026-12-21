using Fusion;
using Game.Core;
using Game.Gameplay.Attributes;
using Game.Network;
using Game.Gameplay.Dialogue;
using UnityEngine;

namespace Game.Gameplay.Player
{
    [RequireComponent(typeof(NetworkCharacterController), typeof(PlayerInputReader), typeof(NetworkPlayerCombat))]
    [RequireComponent(typeof(NetworkPlayerHealth), typeof(NetworkPlayerRevive), typeof(PlayerPresentation))]
    public sealed class NetworkPlayerMotor : NetworkBehaviour, ICellActivity
    {
        [SerializeField] private Transform _view;
        [SerializeField] private int _profileId = 1;
        // Fusion may spawn Health or Combat before this component.
        internal MapleConfig.CharacterConfig.Character Profile =>
            Services.Get<Game.Core.Config.IConfigService>().Tables.TbCharacter.Get(_profileId);
        private MapleConfig.CharacterConfig.Character _profile;
        [Networked] private int LastJumpSequence { get; set; }
        [Networked] private TickTimer JumpBuffer { get; set; }
        [Networked] private TickTimer GroundGrace { get; set; }

        public int RetainedCell { get; private set; }
        public PlayerState PresentedState { get; private set; }
        private CharacterStats _stats;
        private NetworkPlayerHealth _health;
        private NetworkPlayerRevive _revive;
        private PlayerAnimation _animation;
        private PlayerMotionAudio _motionAudio;
        private NetworkCharacterController _motor;
        private CharacterController _controller;
        private CellSceneManager _cells;
        public bool EntrySceneReady => _cells && _cells.IsReady(0);
        private NetworkPlayerCombat _combat;
        private PlayerInputReader _reader;
        private NetworkEvents _events;
        private PlayerTickInput _submitted;
        private int _jumpSequence;
        private int _attackSequence;
        private int _skillSequence;
        private int _slamSequence;
        private int _dodgeSequence;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        private LocalPlayerAnchor _localAnchor;

        private PathFollower _follower;
        private NetworkPlayerInventory _quests;
        private int _questId;
        private QuestStage _stage;
        private bool _doingObjective;

        public string NavigationMessage => _follower?.Message;
        public int NavigatingQuest => _follower != null && _follower.Active ? _questId : 0;

        public void CancelNavigation() => _follower?.Stop();

        public int NavigationPointCount => _follower?.RemainingCount ?? 0;
        public Vector3 NavigationPoint(int index) => _follower.RemainingPoint(index);

        public bool IsNavigating => _follower != null && _follower.Active;
        public Vector3 NavigationTarget => IsNavigating ? _follower.Target : transform.position;

        public bool NavigateToMap(Vector2 point)
        {
            if (_follower == null || !_health.CanAct || !_reader.Allows(InputCapability.Move)) return false;
            _questId = 0;
            _doingObjective = false;
            _follower.Start(new Vector3(point.x, transform.position.y, point.y), .6f, false, true);
            return true;
        }

        public bool NavigateToQuest(int id)
        {
            if (_follower == null || !_health.CanAct || !_quests || !_quests.QuestReady ||
                !_reader.Allows(InputCapability.Move)) return false;
            var tables = Services.Get<Game.Core.Config.IConfigService>().Tables;
            var q = tables.TbQuest.GetOrDefault(id);
            if (q is null || !QuestRules.Unlocked(_quests.QuestStates, q.PreviousId)) return false;
            var stage = QuestRules.Read(_quests.QuestStates, id);
            if (stage == QuestStage.Rewarded) return false;
            _questId = id;
            _stage = stage;
            _doingObjective = stage == QuestStage.Active && !_quests.CanSubmit(id);
            if (_doingObjective && q.Objective != "Talk")
            {
                float range = q.Objective == "Reach" ? q.Radius * .85f : 2f;
                _follower.Start(new Vector3(q.X, 0, q.Z), range, false);
                return true;
            }
            int npcId = _doingObjective ? q.TargetId :
                QuestRules.Target(stage, q.AcceptNpc, q.SubmitNpc, q.RewardNpc);
            var npc = tables.TbNpc.Get(npcId);
            var p = npc.Position;
            _follower.Start(new Vector3(p.X, p.Y, p.Z), npc.InteractionRange * .8f, true);
            return true;
        }

        public override void Spawned()
        {
            _motor = GetComponent<NetworkCharacterController>();
            _profile = Profile;
            CharacterStatSource.Apply(_profile, _motor);
            _controller = GetComponent<CharacterController>();
            _cells = Runner.SceneManager as CellSceneManager;
            _combat = GetComponent<NetworkPlayerCombat>();
            _health = GetComponent<NetworkPlayerHealth>();
            _revive = GetComponent<NetworkPlayerRevive>();
            TryGetComponent(out _animation);
            if (Services.TryGet<PlayerActionBank>(out var bank))
                _motionAudio = new PlayerMotionAudio(bank, _animation, GetComponent<NetworkPlayerInventory>(),
                    Object.HasInputAuthority, Object.InputAuthority.PlayerId);
            PresentedState = default;
            if (Object.HasStateAuthority)
            {
                _cells?.RegisterActivity(this);
                _spawnPosition = transform.position;
                _spawnRotation = transform.rotation;
            }

            if (!Object.HasInputAuthority)
                return;

            Services.TryGet(out _localAnchor);
            _localAnchor?.Bind(transform);
            Services.TryGet(out _stats);

            _quests = GetComponent<NetworkPlayerInventory>();
            if (_cells) _follower = new PathFollower(_cells, _controller);
            _reader = GetComponent<PlayerInputReader>();
            _reader.OnCapabilitiesChanged += DiscardBlockedPresses;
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

            if (_reader.SlamPressedThisFrame)
                _slamSequence++;

            if (_reader.DodgePressedThisFrame)
                _dodgeSequence++;
        }

        private void DiscardBlockedPresses()
        {
            // 只撤销 Update 已记录但 Fusion 还没采集的按下。清零已发送序号会被识别成新动作。
            if (!_reader.Allows(InputCapability.Jump))
                _jumpSequence = _submitted.JumpSequence;
            if (!_reader.Allows(InputCapability.Attack))
                _attackSequence = _submitted.AttackSequence;
            if (!_reader.Allows(InputCapability.Skill))
            {
                _skillSequence = _submitted.SkillSequence;
                _slamSequence = _submitted.SlamSequence;
            }
            if (!_reader.Allows(InputCapability.Dodge))
                _dodgeSequence = _submitted.DodgeSequence;
        }

        private void CollectInput(NetworkRunner runner, NetworkInput input)
        {
            var forward = Vector3.ProjectOnPlane(_view.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var stick = _reader.Move;
            var direction = Vector3.ClampMagnitude(forward * stick.y + right * stick.x, 1f);

            if (_follower != null && _follower.Active)
            {
                bool action = _submitted.JumpSequence != _jumpSequence || _submitted.DodgeSequence != _dodgeSequence ||
                    _submitted.AttackSequence != _attackSequence || _submitted.SkillSequence != _skillSequence ||
                    _submitted.SlamSequence != _slamSequence || _reader.InteractHeld;
                if (_questId != 0 && (!_quests.QuestReady || QuestRules.Read(_quests.QuestStates, _questId) != _stage ||
                    (_doingObjective && _quests.CanSubmit(_questId))))
                    _follower.Stop("任务进度已更新");
                else
                    direction = MovementArbiter.Resolve(direction, _health.CanAct && _reader.Allows(InputCapability.Move),
                        action, _follower, runner.GetPhysicsScene(), transform.position);
            }

            _submitted = new PlayerTickInput
            {
                WorldMove = new Vector2(direction.x, direction.z),
                Sprint = _reader.SprintHeld,
                JumpSequence = _jumpSequence,
                AttackSequence = _attackSequence,
                SkillSequence = _skillSequence,
                SlamSequence = _slamSequence,
                DodgeSequence = _dodgeSequence,
                InteractHeld = _reader.InteractHeld
            };
            input.Set(_submitted);
        }

        private PlayerState ReadState(PlayerMovementState previous = PlayerMovementState.Idle) =>
            PlayerStateMachine.Resolve(_health.Life, _health.ActionsBlocked, _combat.CurrentAction,
                _motor.Grounded, _motor.Velocity, (_health.Stats.WalkSpeed + _health.Stats.SprintSpeed) * 0.5f, previous);

        public override void Render()
        {
            if (_stats != null)
            {
                _health.PresentEffects(_stats);
                _stats.SyncCooldowns(Mathf.CeilToInt(_combat.SkillCooldown.RemainingTime(Runner) ?? 0f),
                    Mathf.CeilToInt(_combat.SlamCooldown.RemainingTime(Runner) ?? 0f));
            }
            _stats?.Sync(_health.Stats, _health.Hp, _health.Mp, _health.Experience);
            PresentedState = ReadState(PresentedState.Movement);
            if (_animation != null && _animation.isActiveAndEnabled)
                _animation.Apply(PresentedState, _combat);
            _motionAudio?.Present(PresentedState, transform.position, _motor.Velocity.y,
                _combat.CurrentActionStartTick, Runner.GetPhysicsScene());
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority && !Object.HasInputAuthority)
                return;
            if (HasStateAuthority) _health.TickEffects();
            bool hasInput = GetInput(out PlayerTickInput input);
            _combat.Simulate(_health.CanAct, _motor.Grounded, hasInput, input);
            // 预测重演只读本 tick 的数据，不能依赖渲染帧历史。
            var state = ReadState();

            if (HasStateAuthority && _cells != null)
                RetainedCell = state.RetainsCell ? Mathf.Max(RetainedCell, _cells.Route.CellAt(transform.position.z)) : 0;

            if (state.CanAct && (hasInput || state.IsDodging) && _motor.Grounded)
                GroundGrace = TickTimer.CreateFromSeconds(Runner, 0.1f);
            if (hasInput && input.JumpSequence != LastJumpSequence)
            {
                LastJumpSequence = input.JumpSequence;
                if (state.CanAct)
                    JumpBuffer = TickTimer.CreateFromSeconds(Runner, 0.12f);
            }

            if (_combat.HoldsPositionForSkill)
            {
                StopMovement();
                Move(Vector3.zero);
                return;
            }

            var step = PlayerStateMachine.StepMovement(state, hasInput, input.Sprint,
                !JumpBuffer.ExpiredOrNotRunning(Runner), !GroundGrace.ExpiredOrNotRunning(Runner));
            switch (step.Command)
            {
                case PlayerMotorCommand.WaitForInput:
                    return;
                case PlayerMotorCommand.Stop:
                    StopMovement();
                    if (!_health.IsSequenceActive) Move(Vector3.zero);
                    if (HasStateAuthority && state.IsDowned)
                        _revive.Advance(_health);
                    return;
                case PlayerMotorCommand.Dodge:
                    Vector3 velocity = _combat.GetDodgeVelocity();
                    _motor.Velocity = new Vector3(velocity.x, _motor.Velocity.y, velocity.z);
                    _motor.maxSpeed = _combat.DodgeSpeed;
                    Move(velocity);
                    return;
                case PlayerMotorCommand.Slam:
                    MoveSlam();
                    return;
                case PlayerMotorCommand.BasicAttack:
                    MoveBasicAttack();
                    return;

                case PlayerMotorCommand.Walk:
                case PlayerMotorCommand.Sprint:
                    _motor.maxSpeed = step.Command == PlayerMotorCommand.Sprint ? _health.Stats.SprintSpeed : _health.Stats.WalkSpeed;
                    break;
            }

            if (step.Jump)
            {
                _motor.Jump(ignoreGrounded: true);
                JumpBuffer = default;
                GroundGrace = default;
            }

            Vector3 direction = new Vector3(input.WorldMove.x, 0f, input.WorldMove.y);
            // KCC 仍负责加速和限速，先清掉换向时残留的旧方向分量。
            _motor.Velocity = PlayerStateMachine.AlignLocomotionVelocity(_motor.Velocity, direction);
            Move(direction, !step.Jump);
        }

        private void MoveBasicAttack()
        {
            float speed = _combat.BasicAttackStepSpeed;
            Vector3 direction = speed > 0f ? Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized : Vector3.zero;
            Vector3 planar = direction * speed;
            _motor.Velocity = new Vector3(planar.x, _motor.Velocity.y, planar.z);
            _motor.maxSpeed = speed;
            Move(direction);
        }

        private void MoveSlam()
        {
            Vector2 input = _combat.SlamDirection;
            Vector3 direction = _combat.IsTravelingSlam ? new Vector3(input.x, 0f, input.y) : Vector3.zero;
            float vertical = _motor.Velocity.y;
            if (_combat.IsStartingSlam)
            {
                // KCC 先积分重力再移动，同高度的短跃按计划 tick 落地。
                vertical = _combat.SlamStartedInAir ? Mathf.Min(vertical, -_profile.SlamId_Ref.FallSpeed) :
                    -_motor.gravity * Runner.DeltaTime * (_combat.SlamLeapTicks + 1) * 0.5f;
                if (direction != Vector3.zero)
                    transform.rotation = Quaternion.LookRotation(direction);

                JumpBuffer = default;
                GroundGrace = default;
            }

            Vector3 planar = direction * _profile.SlamId_Ref.LeapSpeed;
            _motor.Velocity = new Vector3(planar.x, vertical, planar.z);
            _motor.maxSpeed = _profile.SlamId_Ref.LeapSpeed;
            Move(direction);
            if (!_combat.SlamHasLanded && _motor.Grounded)
                _combat.LandSlam();
        }

        private void Move(Vector3 direction, bool snapToGround = false)
        {
            var previousPosition = transform.position;
            bool wasGrounded = snapToGround && _motor.Grounded && _motor.Velocity.y <= 0f;

            float previousZ = transform.position.z;
            _supportNormal = Vector3.zero;
            _recordSupport = snapToGround && _motor.Velocity.y <= 0f;
            _motor.Move(direction);
            _recordSupport = false;
            bool supportedAfterMove = _motor.Grounded;
            if (wasGrounded && !supportedAfterMove) SnapToWalkableGround(previousPosition);
            if ((supportedAfterMove || !_motor.Grounded) && _supportNormal.y > 0f)
                SlideOnSteepSurface(previousPosition);

            // Fusion derives velocity from displacement, including the rise of a ramp.
            // Never carry that rise into the next tick as a jump impulse.
            var measured = _motor.Velocity;
            if (measured.y > 0f) _motor.Velocity = PlayerStateMachine.CarryVelocity(_motor.Grounded, measured);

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

        internal void StopActions()
        {
            _combat.Interrupt();
            StopMovement();
        }

        private void StopMovement()
        {
            JumpBuffer = default;
            GroundGrace = default;
            _motor.Velocity = new Vector3(0f, _motor.Velocity.y, 0f);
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
            _motor.maxSpeed = _health.Stats.WalkSpeed;
            _motor.Teleport(_spawnPosition, _spawnRotation);
        }

        private void OnDisable()
        {
            _motionAudio?.Stop();
            _motionAudio = null;
            _follower?.Stop();
            _follower = null;
            _localAnchor?.Unbind(transform);
            _localAnchor = null;
            _stats?.Unbind();
            _stats = null;
            if (_cells != null)
                _cells.UnregisterActivity(this);
            if (_reader != null)
                _reader.OnCapabilitiesChanged -= DiscardBlockedPresses;
            if (_events != null)
                _events.OnInput.RemoveListener(CollectInput);
        }

        private readonly RaycastHit[] _groundHits = new RaycastHit[16];
        private const float WallAngle = 70f;
        private const float MinimumSlideSpeed = 2f;
        private bool _recordSupport;
        private Vector3 _supportNormal;

        // Only use contacts from this simulation tick. A floor wins over a nearby wall.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_recordSupport || hit.controller != _controller ||
                hit.normal.y <= _supportNormal.y || hit.point.y >= _controller.bounds.center.y)
                return;
            _supportNormal = hit.normal;
        }

        private void SlideOnSteepSurface(Vector3 previousPosition)
        {
            float walkable = Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad);
            if (_supportNormal.y >= walkable ||
                _supportNormal.y <= Mathf.Cos(WallAngle * Mathf.Deg2Rad)) return;

            // Preserve motion along the contour. Only supplement downhill motion
            // when the controller has not already slid under gravity.
            var downhill = Vector3.ProjectOnPlane(Vector3.down, _supportNormal).normalized;
            float moved = Vector3.Dot(transform.position - previousPosition, downhill);
            float remaining = MinimumSlideSpeed * Runner.DeltaTime - moved;
            if (remaining <= 0f) return;
            _controller.Move(downhill * remaining);
            _motor.Grounded = _controller.isGrounded;
            _motor.Velocity = (transform.position - previousPosition) / Runner.DeltaTime;
        }

        private void SnapToWalkableGround(Vector3 previousPosition)
        {
            Vector3 delta = transform.position - previousPosition;
            float travel = new Vector2(delta.x, delta.z).magnitude;
            if (travel < 0.001f) return;
            Vector3 scale = transform.lossyScale;
            float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float radius = _controller.radius * horizontalScale;
            float height = Mathf.Max(_controller.height * Mathf.Abs(scale.y), radius * 2f);
            float skin = _controller.skinWidth * horizontalScale;
            float angle = Mathf.Clamp(_controller.slopeLimit, 0f, WallAngle) * Mathf.Deg2Rad;
            float maxSnap = Mathf.Min(0.3f, travel * Mathf.Tan(angle) + skin + 0.01f);
            float probeRadius = Mathf.Max(0.01f, radius - skin);
            float lift = radius + skin + 0.02f;
            float minNormal = Mathf.Cos(angle);
            Vector3 origin = transform.TransformPoint(_controller.center) + Vector3.down * (height * 0.5f - radius) + Vector3.up * lift;
            float distance = lift + maxSnap + (radius - probeRadius) / minNormal;
            var physics = Runner.GetPhysicsScene();
            int count = physics.SphereCast(origin, probeRadius, Vector3.down, _groundHits,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // A full buffer may omit the closest supporting surface.
            if (count == _groundHits.Length) return;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.distance <= 0f || hit.normal.y < minNormal || !CanStandOn(hit.collider))
                    continue;
                float gap = hit.distance - lift - (radius - probeRadius) / hit.normal.y;
                if (gap < -skin - 0.02f || gap > maxSnap) continue;
                closest = Mathf.Min(closest, gap);
            }
            if (float.IsPositiveInfinity(closest)) return;
            float snap = Mathf.Clamp(closest + skin + 0.01f, 0f, maxSnap);
            if (snap <= 0f) return;
            _controller.Move(Vector3.down * snap);
            _motor.Grounded = _controller.isGrounded;
            _motor.Velocity = (transform.position - previousPosition) / Runner.DeltaTime;

        }

        private bool CanStandOn(Collider other)
        {
            return other && other != _controller && !other.transform.IsChildOf(transform) &&
                !Physics.GetIgnoreLayerCollision(_controller.gameObject.layer, other.gameObject.layer) &&
                !Physics.GetIgnoreCollision(_controller, other);
        }
    }
}

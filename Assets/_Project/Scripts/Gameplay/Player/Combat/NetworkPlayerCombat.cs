using Fusion;
using Game.Gameplay.Attributes;
using SkillConfig = MapleConfig.CombatConfig.Skill;
using Game.Gameplay.Combat;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerCombat : NetworkBehaviour
    {
        private const int SkillCueSegments = 32;

        private NetworkPlayerHealth _health;
        private SkillConfig _basicAttack;
        // Host-only damage snapshots, independent of subsequent level or equipment changes.
        private AttackSnapshot _cast, _impact;
        private SkillConfig _skill;
        private SkillConfig _slam;
        private SkillConfig _dodge;
        private bool HasSlam => !ReferenceEquals(_slam, null);
        [SerializeField] private LayerMask _attackTargetMask;
        [SerializeField] private LineRenderer _skillCue;
        [SerializeField] private Animator _skillEffect;
        [SerializeField] private Animator _slamEffect;

        [Networked] public PlayerCombatAction CurrentAction { get; private set; }
        [Networked] public TickTimer SkillCooldown { get; private set; }
        [Networked] public TickTimer SlamCooldown { get; private set; }
        [Networked] private int ActionStartTick { get; set; }
        [Networked] private PlayerCombatAction BufferedAction { get; set; }
        [Networked] private TickTimer InputBuffer { get; set; }
        [Networked] private int LastAttackSequence { get; set; }
        [Networked] private int LastSkillSequence { get; set; }
        [Networked] private int LastSlamSequence { get; set; }
        [Networked] private int LastDodgeSequence { get; set; }
        [Networked] private Vector2 BufferedDirection { get; set; }
        [Networked] private Vector2 DodgeDirection { get; set; }
        [Networked] internal Vector2 SlamDirection { get; private set; }
        [Networked] internal NetworkBool SlamStartedInAir { get; private set; }
        [Networked] internal NetworkBool SlamHasLanded { get; private set; }
        [Networked] private int SlamImpactTick { get; set; }
        [Networked] private PlayerCombatAction SkillImpactAction { get; set; }
        [Networked] private int SkillImpactTick { get; set; }
        [Networked] private Vector3 SkillImpactPosition { get; set; }
        [Networked] public int AttackVariant { get; private set; }
        [Networked] private int LastBasicAttackTick { get; set; }

        private readonly Collider[] _attackHits = new Collider[4];
        private bool _hitThisAction;

        private int ActionElapsedTicks => Runner.Tick.Raw - ActionStartTick;
        internal int CurrentActionStartTick => ActionStartTick;
        internal bool IsStartingSlam => ActionElapsedTicks == 0;
        internal bool IsTravelingSlam => !SlamHasLanded && ActionElapsedTicks < SlamLeapTicks;
        internal int SlamLeapTicks => _slam.WindupTicks;
        internal bool HoldsPositionForSkill => HasSlam && CurrentAction == PlayerCombatAction.Skill;
        private int AttackWindowTicks => Mathf.RoundToInt(_basicAttack.AnimationWindowSeconds * Runner.TickRate);
        internal bool InAttackWindow => AttackVariant > 0 && Runner.Tick.Raw - LastBasicAttackTick <= AttackWindowTicks;

        internal float GetRenderActionTime()
        {
            var action = CurrentAction;
            if (action == PlayerCombatAction.None)
                return 0f;

            // 使用当前对象的插值时间，避免晚收到动作的远端角色从头补播。
            float elapsed = RenderTickOffset(ActionStartTick);
            if (action != PlayerCombatAction.Slam)
                return Mathf.Clamp01(elapsed / DurationTicks(action));

            int planned = SlamStartedInAir ? CombatRules.AirSlamImpactFrame : _slam.WindupTicks;
            return CombatRules.SlamAnimationProgress(elapsed, planned, _slam.RecoveryTicks,
                SlamStartedInAir, SlamHasLanded, SlamImpactTick - ActionStartTick);
        }

        private float RenderTickOffset(int startTick)
        {
            if (TryGetSnapshotsBuffers(out var from, out var to, out float alpha))
                return (from.Tick.Raw - startTick) + (to.Tick.Raw - from.Tick.Raw) * alpha;
            return Runner.Tick.Raw - startTick;
        }

        private int DurationTicks(PlayerCombatAction action) => action switch
        {
            PlayerCombatAction.BasicAttack => _basicAttack.WindupTicks + _basicAttack.ActiveTicks + _basicAttack.RecoveryTicks,
            PlayerCombatAction.Skill => _skill.WindupTicks + _skill.ActiveTicks + _skill.RecoveryTicks,
            PlayerCombatAction.Dodge => Mathf.Max(_dodge.TravelTicks + _dodge.RecoveryTicks, _dodge.InvulnerableTicks),
            PlayerCombatAction.Slam => SlamHasLanded ? SlamImpactTick - ActionStartTick + _slam.RecoveryTicks : int.MaxValue,
            _ => 0
        };

        internal bool IsInvulnerable =>
            CombatRules.IsInvulnerable(CurrentAction, ActionElapsedTicks, _dodge.InvulnerableTicks);

        internal float DodgeSpeed => _health.Stats.DodgeSpeed;
        internal float BasicAttackStepSpeed => CombatRules.AttackStepSpeed(ActionElapsedTicks,
            _basicAttack.ForwardStepTicks, _basicAttack.WindupTicks, _basicAttack.ForwardStepSpeed);

        internal Vector3 GetDodgeVelocity()
        {
            if (ActionElapsedTicks >= _dodge.TravelTicks)
                return Vector3.zero;

            Vector2 direction = DodgeDirection;
            return new Vector3(direction.x, 0f, direction.y) * _health.Stats.DodgeSpeed;
        }

        public override void Spawned()
        {
            _health = GetComponent<NetworkPlayerHealth>();
            var profile = GetComponent<NetworkPlayerMotor>().Profile;
            _basicAttack = profile.BasicId_Ref;
            _skill = profile.SkillId_Ref;
            _slam = profile.SlamId == 0 ? null : profile.SlamId_Ref;
            _dodge = profile.DodgeId_Ref;
            InitializeEffects();
        }

        internal void Simulate(bool canAct, bool grounded, bool hasInput, in PlayerTickInput input)
        {
            if (!canAct)
            {
                Interrupt();
                if (hasInput)
                    ConsumeSequences(input);

                return;
            }

            var current = CurrentAction;
            int elapsed = ActionElapsedTicks;
            if (current != PlayerCombatAction.None) ResolveHit(current, elapsed);
            var stats = _health.Stats;
            int cooldown = stats.ActiveRank.AvailableIn(_health.Mp, SkillCooldown.RemainingTicks(Runner) ?? 0);
            int slamCooldown = stats.SlamRank.AvailableIn(_health.Mp, SlamCooldown.RemainingTicks(Runner) ?? 0);
            if ((BufferedAction == PlayerCombatAction.Skill && cooldown == int.MaxValue) ||
                (BufferedAction == PlayerCombatAction.Slam && slamCooldown == int.MaxValue))
                ClearBuffer();
            var request = hasInput ? ReadRequest(input, cooldown, slamCooldown) : PlayerCombatAction.None;
            if (current == PlayerCombatAction.None && BufferedAction == PlayerCombatAction.None &&
                request == PlayerCombatAction.None)
                return;

            var step = PlayerStateMachine.StepAction(current, elapsed, DurationTicks(current),
                BufferedAction, InputBuffer.RemainingTicks(Runner) ?? 0, request, cooldown, slamCooldown);

            var requestedDirection = request switch
            {
                PlayerCombatAction.Dodge => GetDodgeDirection(input.WorldMove),
                PlayerCombatAction.Slam => ReadDirection(input.WorldMove),
                _ => BufferedDirection
            };

            if (current != step.Action)
                CurrentAction = step.Action;
            if (step.Started)
            {
                ActionStartTick = Runner.Tick.Raw;
                _hitThisAction = false;
                // 只在动作实际开始时推进。缓冲中的按键、渲染帧和命中次数都不计数。
                if (step.Action == PlayerCombatAction.BasicAttack)
                {
                    AttackVariant = CombatRules.NextAttackVariant(AttackVariant,
                        ActionStartTick - LastBasicAttackTick, AttackWindowTicks);
                    LastBasicAttackTick = ActionStartTick;
                }
                if (step.Action == PlayerCombatAction.Skill)
                {
                    SkillCooldown = TickTimer.CreateFromTicks(Runner, stats.ActiveRank.CooldownTicks);
                    if (HasStateAuthority)
                    {
                        _health.SpendMana(stats.ActiveRank);
                        _health.ApplySkillEffects(_skill.Id);
                        _cast = new AttackSnapshot(_health, _health.Stats.SkillPower);
                    }
                }
                if (step.Action == PlayerCombatAction.Dodge)
                    DodgeDirection = requestedDirection;
                if (step.Action == PlayerCombatAction.Slam)
                {
                    SlamCooldown = TickTimer.CreateFromTicks(Runner, stats.SlamRank.CooldownTicks);
                    if (HasStateAuthority)
                    {
                        _health.SpendMana(stats.SlamRank);
                        _health.ApplySkillEffects(_slam.Id);
                        _cast = new AttackSnapshot(_health, _health.Stats.SlamPower);
                    }
                    SlamStartedInAir = !grounded;
                    SlamHasLanded = false;
                    SlamDirection = grounded ? requestedDirection : default;
                }
            }

            if (hasInput && step.Action == PlayerCombatAction.BasicAttack &&
                CombatRules.CanTurnBasic(ActionElapsedTicks, _basicAttack.WindupTicks, _basicAttack.ActiveTicks))
            {
                Vector2 facing = ReadDirection(input.WorldMove);
                if (facing != Vector2.zero)
                    transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y));
            }

            if (current == PlayerCombatAction.Dodge && step.Action != PlayerCombatAction.Dodge)
                DodgeDirection = default;

            if (step.Buffered == PlayerCombatAction.None)
            {
                if (BufferedAction != PlayerCombatAction.None)
                    ClearBuffer();
            }
            else if (request != PlayerCombatAction.None)
            {
                BufferedAction = step.Buffered;
                BufferedDirection = requestedDirection;
                InputBuffer = TickTimer.CreateFromTicks(Runner, PlayerStateMachine.ActionBufferTicks);
            }
        }

        internal void Interrupt()
        {
            CurrentAction = PlayerCombatAction.None;
            ActionStartTick = 0;
            AttackVariant = 0;
            LastBasicAttackTick = 0;
            DodgeDirection = default;
            ClearBuffer();
        }

        internal void ResetForRetry(bool hasInput, in PlayerTickInput input)
        {
            Interrupt();
            SkillCooldown = default;
            SlamCooldown = default;
            SkillImpactAction = PlayerCombatAction.None;
            if (hasInput)
                ConsumeSequences(input);
        }

        private void ConsumeSequences(in PlayerTickInput input)
        {
            LastAttackSequence = input.AttackSequence;
            LastSkillSequence = input.SkillSequence;
            LastSlamSequence = input.SlamSequence;
            LastDodgeSequence = input.DodgeSequence;
        }

        private PlayerCombatAction ReadRequest(in PlayerTickInput input, int cooldown, int slamCooldown)
        {
            bool skillPressed = input.SkillSequence != LastSkillSequence;
            bool slamPressed = input.SlamSequence != LastSlamSequence;
            bool attackPressed = input.AttackSequence != LastAttackSequence;
            bool dodgePressed = input.DodgeSequence != LastDodgeSequence;
            ConsumeSequences(input);

            return PlayerStateMachine.SelectRequest(dodgePressed,
                HasSlam ? skillPressed : slamPressed,
                attackPressed, cooldown, slamPressed && HasSlam, slamCooldown);
        }

        private static Vector2 ReadDirection(Vector2 movement)
        {
            float magnitude = movement.sqrMagnitude;
            return magnitude > 0.01f && float.IsFinite(magnitude) ? movement.normalized : default;
        }

        private Vector2 GetDodgeDirection(Vector2 movement)
        {
            Vector2 direction = ReadDirection(movement);
            if (direction != default)
                return direction;

            Vector3 forward = transform.forward;
            return new Vector2(forward.x, forward.z).normalized;
        }

        private void ClearBuffer()
        {
            BufferedAction = PlayerCombatAction.None;
            InputBuffer = default;
            BufferedDirection = default;
        }
    }
}

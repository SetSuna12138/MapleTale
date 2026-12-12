using Fusion;
using Game.Gameplay.Combat;
using Game.Gameplay.player;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed class NetworkPlayerCombat : NetworkBehaviour
    {
        private const int InputBufferTicks = 8;
        private const int SkillCueSegments = 32;

        [SerializeField] private BasicAttackDefinition _basicAttack;
        [SerializeField] private ActiveSkillDefinition _skill;
        [SerializeField] private DodgeDefinition _dodge;
        [SerializeField] private LayerMask _attackTargetMask;
        [SerializeField] private LineRenderer _skillCue;

        [Networked] public PlayerCombatAction CurrentAction { get; private set; }
        [Networked] public TickTimer SkillCooldown { get; private set; }
        [Networked] private int ActionStartTick { get; set; }
        [Networked] private PlayerCombatAction BufferedAction { get; set; }
        [Networked] private TickTimer InputBuffer { get; set; }
        [Networked] private int LastAttackSequence { get; set; }
        [Networked] private int LastSkillSequence { get; set; }
        [Networked] private int LastDodgeSequence { get; set; }
        [Networked] private Vector2 BufferedDodgeDirection { get; set; }
        [Networked] private Vector2 DodgeDirection { get; set; }

        private readonly Collider[] _attackHits = new Collider[4];
        private bool _hitThisAction;

        private int ActionElapsedTicks => Runner.Tick.Raw - ActionStartTick;
        internal bool IsInvulnerable => _dodge != null &&
            CombatRules.IsInvulnerable(CurrentAction, ActionElapsedTicks, _dodge.InvulnerableTicks);

        internal float DodgeSpeed => _dodge.Speed;

        internal Vector3 GetDodgeVelocity()
        {
            if (ActionElapsedTicks >= _dodge.TravelTicks)
                return Vector3.zero;

            Vector2 direction = DodgeDirection;
            return new Vector3(direction.x, 0f, direction.y) * _dodge.Speed;
        }

        public override void Spawned()
        {
            if (_skillCue == null || _skill == null)
                return;

            _skillCue.positionCount = SkillCueSegments;
            float angleStep = Mathf.PI * 2f / SkillCueSegments;
            for (int i = 0; i < SkillCueSegments; i++)
            {
                float angle = i * angleStep;
                _skillCue.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _skill.Radius);
            }

            ApplySkillCue();
        }

        public override void Render() => ApplySkillCue();

        internal void Simulate(bool canAct, bool hasInput, in PlayerTickInput input)
        {
            if (!canAct)
            {
                Interrupt();
                if (hasInput)
                    ConsumeSequences(input);

                return;
            }

            if (CurrentAction != PlayerCombatAction.None)
                AdvanceAction();

            if (hasInput)
                BufferInput(input);

            StartBufferedAction();
        }

        internal void Interrupt()
        {
            CurrentAction = PlayerCombatAction.None;
            ActionStartTick = 0;
            DodgeDirection = default;
            ClearBuffer();
        }

        internal void ResetForRetry(bool hasInput, in PlayerTickInput input)
        {
            Interrupt();
            SkillCooldown = default;
            if (hasInput)
                ConsumeSequences(input);
        }

        private void ConsumeSequences(in PlayerTickInput input)
        {
            LastAttackSequence = input.AttackSequence;
            LastSkillSequence = input.SkillSequence;
            LastDodgeSequence = input.DodgeSequence;
        }

        private void BufferInput(in PlayerTickInput input)
        {
            bool skillPressed = input.SkillSequence != LastSkillSequence;
            bool attackPressed = input.AttackSequence != LastAttackSequence;
            bool dodgePressed = input.DodgeSequence != LastDodgeSequence;
            ConsumeSequences(input);

            // Allow an early skill press only when the cooldown can end within the buffer.
            if (dodgePressed && _dodge != null)
            {
                BufferedAction = PlayerCombatAction.Dodge;
                float moveMagnitude = input.WorldMove.sqrMagnitude;
                Vector3 forward = transform.forward;
                BufferedDodgeDirection = moveMagnitude > 0.01f && float.IsFinite(moveMagnitude)
                    ? input.WorldMove.normalized : new Vector2(forward.x, forward.z).normalized;
            }
            else if (skillPressed && _skill != null && (SkillCooldown.ExpiredOrNotRunning(Runner) ||
                                                       SkillCooldown.RemainingTicks(Runner) < InputBufferTicks))
                BufferedAction = PlayerCombatAction.Skill;
            else if (attackPressed && _basicAttack != null)
                BufferedAction = PlayerCombatAction.BasicAttack;
            else
                return;

            InputBuffer = TickTimer.CreateFromTicks(Runner, InputBufferTicks);
        }

        private void StartBufferedAction()
        {
            if (BufferedAction == PlayerCombatAction.None)
                return;

            if (InputBuffer.Expired(Runner))
            {
                ClearBuffer();
                return;
            }

            if (CurrentAction != PlayerCombatAction.None ||
                (BufferedAction == PlayerCombatAction.Skill && !SkillCooldown.ExpiredOrNotRunning(Runner)))
                return;

            CurrentAction = BufferedAction;
            ActionStartTick = Runner.Tick.Raw;
            _hitThisAction = false;
            if (CurrentAction == PlayerCombatAction.Skill)
                SkillCooldown = TickTimer.CreateFromTicks(Runner, _skill.CooldownTicks);
            else if (CurrentAction == PlayerCombatAction.Dodge)
                DodgeDirection = BufferedDodgeDirection;

            ClearBuffer();
        }

        private void ClearBuffer()
        {
            BufferedAction = PlayerCombatAction.None;
            InputBuffer = default;
            BufferedDodgeDirection = default;
        }

        private void AdvanceAction()
        {
            int elapsed = ActionElapsedTicks;
            if (CurrentAction == PlayerCombatAction.Dodge)
            {
                int duration = Mathf.Max(_dodge.TravelTicks + _dodge.RecoveryTicks, _dodge.InvulnerableTicks);
                if (elapsed >= duration)
                {
                    CurrentAction = PlayerCombatAction.None;
                    DodgeDirection = default;
                }

                return;
            }

            if (CurrentAction == PlayerCombatAction.Skill)
            {
                if (Object.HasStateAuthority && elapsed == _skill.WindupTicks)
                    TryHitTarget(_skill.Damage, _skill.Radius);

                if (elapsed >= _skill.WindupTicks + 1 + _skill.RecoveryTicks)
                    CurrentAction = PlayerCombatAction.None;

                return;
            }

            int closeTick = _basicAttack.WindupTicks + _basicAttack.ActiveTicks;
            if (Object.HasStateAuthority && !_hitThisAction &&
                CombatRules.InHitWindow(elapsed, _basicAttack.WindupTicks, _basicAttack.ActiveTicks))
                _hitThisAction = TryHitTarget(1, 1.5f);

            if (elapsed >= closeTick + _basicAttack.RecoveryTicks)
                CurrentAction = PlayerCombatAction.None;
        }

        private bool TryHitTarget(int damage, float radius)
        {
            Vector3 center = transform.position + Vector3.up * 0.9f;
            int hitCount = Runner.GetPhysicsScene().OverlapSphere(
                center, radius, _attackHits, _attackTargetMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                if (_attackHits[i].TryGetComponent<GrayboxTarget>(out var target) &&
                    target.Runner == Runner && target.TryTakeHit(damage))
                    return true;
            }

            return false;
        }

        private void ApplySkillCue()
        {
            bool show = CurrentAction == PlayerCombatAction.Skill;
            if (_skillCue != null && _skillCue.enabled != show)
                _skillCue.enabled = show;
        }
    }
}

using Game.Gameplay.Combat;
using UnityEngine;

namespace Game.Gameplay.Player
{
    // 由当前 Fusion 快照推导。只有落地表现需要上一次观察到的移动状态。
    public static class PlayerStateMachine
    {
        private const float IdleSpeed = 0.1f;
        public const int ActionBufferTicks = 8;

        public static PlayerLifeState LifeFromHp(int hp) =>
            hp > 0 ? PlayerLifeState.Alive : PlayerLifeState.Downed;

        public static bool CanAct(PlayerLifeState life, bool roundEnded) =>
            life == PlayerLifeState.Alive && !roundEnded;

        public static Vector3 CarryVelocity(bool grounded, Vector3 measured)
        {
            if (grounded && measured.y > 0f) measured.y = 0f;
            return measured;
        }

        public static PlayerState Resolve(PlayerLifeState life, bool roundEnded, PlayerCombatAction action,
            bool grounded, Vector3 velocity, float runThreshold,
            PlayerMovementState previous = PlayerMovementState.Idle)
        {
            if (!CanAct(life, roundEnded))
                return new PlayerState(life, false, PlayerMovementState.Idle, PlayerMovementState.Idle,
                    PlayerCombatAction.None);

            float speedSquared = velocity.x * velocity.x + velocity.z * velocity.z;
            // Only presentation supplies a previous gait. Simulation uses the nominal threshold.
            if (previous == PlayerMovementState.Run) runThreshold *= 0.95f;
            else if (previous == PlayerMovementState.Walk) runThreshold *= 1.05f;
            var horizontal = PlayerMovementState.Idle;
            if (speedSquared >= IdleSpeed * IdleSpeed)
                horizontal = speedSquared >= runThreshold * runThreshold
                    ? PlayerMovementState.Run : PlayerMovementState.Walk;

            var movement = horizontal;
            if (!grounded)
                movement = velocity.y > 0f ? PlayerMovementState.Jump : PlayerMovementState.Fall;
            else if (previous == PlayerMovementState.Jump || previous == PlayerMovementState.Fall)
                movement = PlayerMovementState.Land;

            return new PlayerState(life, true, movement, horizontal, action);
        }

        public static (PlayerMotorCommand Command, bool Jump) StepMovement(in PlayerState state,
            bool hasInput, bool sprint, bool jumpBuffered, bool withinGroundGrace)
        {
            if (!state.CanAct)
                return (PlayerMotorCommand.Stop, false);
            if (state.IsDodging)
                return (PlayerMotorCommand.Dodge, false);
            if (state.IsSlamming)
                return (PlayerMotorCommand.Slam, false);
            if (state.IsBasicAttacking)
                return (PlayerMotorCommand.BasicAttack, false);
            if (!hasInput)
                return (PlayerMotorCommand.WaitForInput, false);

            return (sprint ? PlayerMotorCommand.Sprint : PlayerMotorCommand.Walk,
                state.CanJump(jumpBuffered, withinGroundGrace));
        }

        public static Vector3 AlignLocomotionVelocity(Vector3 velocity, Vector3 direction)
        {
            Vector3 heading = direction.normalized;
            if (heading == Vector3.zero)
                return velocity;

            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            return new Vector3(heading.x * speed, velocity.y, heading.z * speed);
        }

        public static PlayerCombatAction SelectRequest(bool dodge, bool skill, bool attack, int skillCooldownTicks = 0,
            bool slam = false, int slamCooldownTicks = 0)
        {
            if (dodge)
                return PlayerCombatAction.Dodge;
            if (slam && slamCooldownTicks < ActionBufferTicks)
                return PlayerCombatAction.Slam;
            // 冷却恰好在缓冲过期时结束，技能已来不及执行，给普攻让位。
            if (skill && skillCooldownTicks < ActionBufferTicks)
                return PlayerCombatAction.Skill;
            return attack ? PlayerCombatAction.BasicAttack : PlayerCombatAction.None;
        }

        public static bool CanStartAction(PlayerCombatAction current, PlayerCombatAction requested, bool skillReady,
            bool slamReady = true) =>
            current == PlayerCombatAction.None && requested != PlayerCombatAction.None &&
            (requested != PlayerCombatAction.Skill || skillReady) && (requested != PlayerCombatAction.Slam || slamReady);

        public static (PlayerCombatAction Action, PlayerCombatAction Buffered, bool Started) StepAction(
            PlayerCombatAction current, int elapsedTicks, int durationTicks, PlayerCombatAction buffered,
            int bufferTicksLeft, PlayerCombatAction request, int skillCooldownTicks, int slamCooldownTicks = 0)
        {
            if (current != PlayerCombatAction.None && elapsedTicks >= durationTicks)
                current = PlayerCombatAction.None;

            if (request != PlayerCombatAction.None)
                buffered = request;
            else if (bufferTicksLeft <= 0)
                buffered = PlayerCombatAction.None;

            // 连续两次同类动作也要通知调用方重置起手 tick 和命中标记。
            if (CanStartAction(current, buffered, skillCooldownTicks <= 0, slamCooldownTicks <= 0))
                return (buffered, PlayerCombatAction.None, true);

            return (current, buffered, false);
        }
    }
}

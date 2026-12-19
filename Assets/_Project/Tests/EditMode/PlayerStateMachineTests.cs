using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class PlayerStateMachineTests
    {
        private const float RunThreshold = 7.5f;

        [TestCase(0.05f, PlayerMovementState.Idle)]
        [TestCase(6f, PlayerMovementState.Walk)]
        [TestCase(7.5f, PlayerMovementState.Run)]
        [TestCase(9f, PlayerMovementState.Run)]
        public void AttackingDoesNotReplaceGroundMovement(float speed, PlayerMovementState expected)
        {
            var state = PlayerStateMachine.Resolve(PlayerLifeState.Alive, false, PlayerCombatAction.BasicAttack,
                true, new Vector3(0f, -2f, speed), RunThreshold);
            Assert.That(state.Movement, Is.EqualTo(expected));
            Assert.That(state.Action, Is.EqualTo(PlayerCombatAction.BasicAttack));
            Assert.That(state.RetainsCell, Is.True);
        }

        [Test]
        public void LandingLastsOneObservationAndDoesNotLockInput()
        {
            var jump = Step(false, 5f, PlayerMovementState.Run);
            var fall = Step(false, -1f, jump.Movement);
            var land = Step(true, 0f, fall.Movement);
            var run = Step(true, 0f, land.Movement);
            Assert.That(jump.Movement, Is.EqualTo(PlayerMovementState.Jump));
            Assert.That(fall.Movement, Is.EqualTo(PlayerMovementState.Fall));
            Assert.That(fall.HorizontalMovement, Is.EqualTo(PlayerMovementState.Run));
            Assert.That(land.Movement, Is.EqualTo(PlayerMovementState.Land));
            Assert.That(land.CanJump(true, true), Is.True);
            Assert.That(run.Movement, Is.EqualTo(PlayerMovementState.Run));
        }

        private static PlayerState Step(bool grounded, float verticalSpeed, PlayerMovementState previous) =>
            PlayerStateMachine.Resolve(PlayerLifeState.Alive, false, PlayerCombatAction.None, grounded,
                new Vector3(9f, verticalSpeed, 0f), RunThreshold, previous);

        [TestCase(0, false, PlayerLifeState.Downed)]
        [TestCase(0, true, PlayerLifeState.Downed)]
        [TestCase(2, true, PlayerLifeState.Alive)]
        public void LossOfControlSuppressesMovementAndActions(int hp, bool ended, PlayerLifeState expected)
        {
            var state = PlayerStateMachine.Resolve(PlayerStateMachine.LifeFromHp(hp), ended, PlayerCombatAction.Skill,
                false, Vector3.up, RunThreshold, PlayerMovementState.Jump);
            Assert.That(state.Life, Is.EqualTo(expected));
            Assert.That(state.Movement, Is.EqualTo(PlayerMovementState.Idle));
            Assert.That(state.Action, Is.EqualTo(PlayerCombatAction.None));
            Assert.That(state.CanAct, Is.False);
            Assert.That(state.CanJump(true, true), Is.False);
            Assert.That(state.RetainsCell, Is.EqualTo(hp == 0));
        }

        [Test]
        public void RevivedPlayerCanActAndDodgeTakesMovementPriority()
        {
            var life = PlayerStateMachine.LifeFromHp(1);
            var state = PlayerStateMachine.Resolve(life, false, PlayerCombatAction.Dodge, true, Vector3.zero, RunThreshold);
            Assert.That(state.CanAct, Is.True);
            Assert.That(state.IsDodging, Is.True);
            Assert.That(state.CanJump(true, true), Is.False);
            Assert.That(state.RetainsCell, Is.False);
        }

        [Test]
        public void JumpNeedsBothBufferAndGrace()
        {
            var state = Step(false, -1f, PlayerMovementState.Walk);
            Assert.That(state.CanJump(true, true), Is.True);
            Assert.That(state.CanJump(false, true), Is.False);
            Assert.That(state.CanJump(true, false), Is.False);
        }

        [TestCase(true, true, true, PlayerCombatAction.Dodge)]
        [TestCase(false, true, true, PlayerCombatAction.Skill)]
        [TestCase(false, false, true, PlayerCombatAction.BasicAttack)]
        [TestCase(false, false, false, PlayerCombatAction.None)]
        public void RequestsRespectPriority(bool dodge, bool skill, bool attack, PlayerCombatAction expected)
        {
            Assert.That(PlayerStateMachine.SelectRequest(dodge, skill, attack), Is.EqualTo(expected));
        }

        [Test]
        public void SkillsUseIndependentCooldownsAndShareActionPriority()
        {
            int limit = PlayerStateMachine.ActionBufferTicks;
            Assert.That(PlayerStateMachine.SelectRequest(true, true, true, slam: true), Is.EqualTo(PlayerCombatAction.Dodge));
            Assert.That(PlayerStateMachine.SelectRequest(false, true, true, limit, slam: true), Is.EqualTo(PlayerCombatAction.Slam));
            Assert.That(PlayerStateMachine.SelectRequest(false, true, true, slam: true, slamCooldownTicks: limit),
                Is.EqualTo(PlayerCombatAction.Skill));

            var waiting = PlayerStateMachine.StepAction(PlayerCombatAction.None, 0, 0, PlayerCombatAction.None,
                0, PlayerCombatAction.Slam, 0, 3);
            Assert.That(waiting.Started, Is.False);
            Assert.That(waiting.Buffered, Is.EqualTo(PlayerCombatAction.Slam));
            var started = PlayerStateMachine.StepAction(PlayerCombatAction.None, 0, 0, waiting.Buffered,
                4, PlayerCombatAction.None, limit, 0);
            Assert.That(started.Action, Is.EqualTo(PlayerCombatAction.Slam));
            Assert.That(started.Started, Is.True);
        }

        [TestCase(PlayerCombatAction.Skill, PlayerCombatAction.Dodge, true, false)]
        [TestCase(PlayerCombatAction.BasicAttack, PlayerCombatAction.BasicAttack, true, false)]
        [TestCase(PlayerCombatAction.None, PlayerCombatAction.Skill, false, false)]
        [TestCase(PlayerCombatAction.None, PlayerCombatAction.Skill, true, true)]
        [TestCase(PlayerCombatAction.None, PlayerCombatAction.BasicAttack, false, true)]
        [TestCase(PlayerCombatAction.None, PlayerCombatAction.None, true, false)]
        public void ActionsAreExclusive(PlayerCombatAction current, PlayerCombatAction request, bool ready, bool allowed)
        {
            Assert.That(PlayerStateMachine.CanStartAction(current, request, ready), Is.EqualTo(allowed));
        }

        [TestCase(PlayerCombatAction.BasicAttack, true, false, PlayerMotorCommand.BasicAttack, false)]
        [TestCase(PlayerCombatAction.BasicAttack, true, true, PlayerMotorCommand.BasicAttack, false)]
        [TestCase(PlayerCombatAction.BasicAttack, false, false, PlayerMotorCommand.BasicAttack, false)]
        [TestCase(PlayerCombatAction.Skill, true, true, PlayerMotorCommand.Sprint, true)]
        [TestCase(PlayerCombatAction.Dodge, true, true, PlayerMotorCommand.Dodge, false)]
        [TestCase(PlayerCombatAction.Dodge, false, false, PlayerMotorCommand.Dodge, false)]
        [TestCase(PlayerCombatAction.Slam, false, false, PlayerMotorCommand.Slam, false)]
        [TestCase(PlayerCombatAction.None, false, true, PlayerMotorCommand.WaitForInput, false)]
        public void MovementUsesCurrentAction(PlayerCombatAction action, bool input, bool sprint,
            PlayerMotorCommand expected, bool jump)
        {
            var state = PlayerStateMachine.Resolve(PlayerLifeState.Alive, false, action, true, Vector3.zero, RunThreshold);
            var move = PlayerStateMachine.StepMovement(state, input, sprint, true, true);
            Assert.That(move.Command, Is.EqualTo(expected));
            Assert.That(move.Jump, Is.EqualTo(jump));
        }

        [TestCase(3f)]
        [TestCase(6f)]
        public void LocomotionRedirectsDiagonalVelocityWithoutChangingSpeed(float speed)
        {
            Vector3 leftForward = new Vector3(-1f, 0f, 1f).normalized;
            Vector3 rightForward = new Vector3(1f, 0f, 1f).normalized;
            var velocity = PlayerStateMachine.AlignLocomotionVelocity(leftForward * speed + Vector3.up * 2f, rightForward);
            Assert.That(velocity.x, Is.EqualTo(rightForward.x * speed).Within(0.0001f));
            Assert.That(velocity.z, Is.EqualTo(rightForward.z * speed).Within(0.0001f));
            Assert.That(velocity.y, Is.EqualTo(2f));
        }

        [Test]
        public void LocomotionLeavesReleasedInputToTheBrake()
        {
            var velocity = new Vector3(3f, -2f, 1f);
            Assert.That(PlayerStateMachine.AlignLocomotionVelocity(velocity, Vector3.zero), Is.EqualTo(velocity));
        }

        [Test]
        public void DownedOverridesDodgeEvenWhenInputIsMissing()
        {
            var state = PlayerStateMachine.Resolve(PlayerLifeState.Downed, false, PlayerCombatAction.Dodge,
                true, Vector3.right, RunThreshold);
            var move = PlayerStateMachine.StepMovement(state, false, true, true, true);
            Assert.That(move.Command, Is.EqualTo(PlayerMotorCommand.Stop));
            Assert.That(move.Jump, Is.False);
        }

        [Test]
        public void DodgeTakesOverOnTheTickAttackFinishes()
        {
            var attack = PlayerStateMachine.StepAction(PlayerCombatAction.BasicAttack, 17, 18,
                PlayerCombatAction.None, 0, PlayerCombatAction.Dodge, 0);
            Assert.That(attack.Action, Is.EqualTo(PlayerCombatAction.BasicAttack));
            Assert.That(attack.Buffered, Is.EqualTo(PlayerCombatAction.Dodge));
            Assert.That(attack.Started, Is.False);

            var dodge = PlayerStateMachine.StepAction(attack.Action, 18, 18,
                attack.Buffered, 7, PlayerCombatAction.None, 0);
            Assert.That(dodge.Started, Is.True);
            Assert.That(dodge.Buffered, Is.EqualTo(PlayerCombatAction.None));
            var state = PlayerStateMachine.Resolve(PlayerLifeState.Alive, false, dodge.Action,
                true, Vector3.zero, RunThreshold);
            var move = PlayerStateMachine.StepMovement(state, true, true, true, true);
            Assert.That(move.Command, Is.EqualTo(PlayerMotorCommand.Dodge));
            Assert.That(move.Jump, Is.False);
        }

        [TestCase(1, PlayerCombatAction.BasicAttack, true)]
        [TestCase(0, PlayerCombatAction.None, false)]
        public void ConsecutiveAttacksRequireLiveBuffer(int remaining, PlayerCombatAction expected, bool started)
        {
            var step = PlayerStateMachine.StepAction(PlayerCombatAction.BasicAttack, 18, 18,
                PlayerCombatAction.BasicAttack, remaining, PlayerCombatAction.None, 0);
            Assert.That(step.Action, Is.EqualTo(expected));
            Assert.That(step.Started, Is.EqualTo(started));
            Assert.That(step.Buffered, Is.EqualTo(PlayerCombatAction.None));
        }

        [Test]
        public void CooldownMustEndBeforeBufferExpires()
        {
            int limit = PlayerStateMachine.ActionBufferTicks;
            Assert.That(PlayerStateMachine.SelectRequest(false, true, true, limit),
                Is.EqualTo(PlayerCombatAction.BasicAttack));
            var request = PlayerStateMachine.SelectRequest(false, true, true, limit - 1);
            var waiting = PlayerStateMachine.StepAction(PlayerCombatAction.None, 0, 0,
                PlayerCombatAction.None, 0, request, limit - 1);
            Assert.That(waiting.Started, Is.False);
            Assert.That(waiting.Buffered, Is.EqualTo(PlayerCombatAction.Skill));
            var ready = PlayerStateMachine.StepAction(waiting.Action, 0, 0,
                waiting.Buffered, 1, PlayerCombatAction.None, 0);
            Assert.That(ready.Action, Is.EqualTo(PlayerCombatAction.Skill));
            Assert.That(ready.Started, Is.True);
        }
    }
}

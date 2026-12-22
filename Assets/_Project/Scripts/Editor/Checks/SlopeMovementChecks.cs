using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class SlopeMovementChecks
    {
        [MenuItem("Tools/Project/Validate Slope Movement")]
        public static void Run()
        {
            CheckVelocity(true, 2f, 0f);
            CheckVelocity(false, 7.75f, 7.75f);
            CheckVelocity(false, -3f, -3f);
            CheckGait(7.4f, PlayerMovementState.Run, PlayerMovementState.Run);
            CheckGait(7.6f, PlayerMovementState.Walk, PlayerMovementState.Walk);
            CheckGait(6f, PlayerMovementState.Run, PlayerMovementState.Walk);
            CheckGait(9f, PlayerMovementState.Walk, PlayerMovementState.Run);
        }

        private static void CheckVelocity(bool grounded, float y, float expected)
        {
            var v = PlayerStateMachine.CarryVelocity(grounded, new Vector3(2, y, 6));
            if (v.y != expected || v.x != 2f || v.z != 6f)
                throw new System.InvalidOperationException("Unexpected slope velocity");
        }

        private static void CheckGait(float speed, PlayerMovementState previous, PlayerMovementState expected)
        {
            var state = PlayerStateMachine.Resolve(PlayerLifeState.Alive, false, PlayerCombatAction.None,
                true, new Vector3(0f, 2f, speed), 7.5f, previous);
            if (state.Movement != expected)
                throw new System.InvalidOperationException("Unexpected slope gait");
        }
    }
}

using UnityEngine;

namespace Game.Gameplay.Combat
{
    public static class CombatRules
    {
        public const int RescueDurationTicks = 120;
        public const float RescueRange = 2f;
        public const int GroundSlamImpactFrame = 26;
        public const int AirSlamImpactFrame = 13;
        public const int SlamRecoveryFrames = 24;

        public static bool CanMaintainRescue(bool held, float distanceSquared) =>
            held && distanceSquared <= RescueRange * RescueRange;

        public static bool CanTurnBasic(int elapsed, int windup, int active) =>
            elapsed == 0 || elapsed >= windup + active;

        public static bool InBasicArc(Vector3 forward, Vector3 toTarget)
        {
            forward.y = toTarget.y = 0f;
            // cos²(30°) = 0.75. A coincident center has no facing direction.
            float dot = Vector3.Dot(forward, toTarget);
            return dot > 0f && dot * dot >= .75f * forward.sqrMagnitude * toTarget.sqrMagnitude;
        }

        public static bool InHitWindow(int elapsed, int windup, int active) =>
            elapsed >= windup && elapsed - windup < active;

        public static float AttackStepSpeed(int elapsed, int stepTicks, int windupTicks, float speed) =>
            elapsed >= 0 && elapsed < stepTicks && elapsed < windupTicks ? speed : 0f;

        public static int NextAttackVariant(int previous, int elapsedTicks, int windowTicks) =>
            previous is 1 or 2 && elapsedTicks > 0 && elapsedTicks <= windowTicks ? previous + 1 : 1;

        public static bool IsInvulnerable(PlayerCombatAction action, int elapsed, int duration) =>
            action == PlayerCombatAction.Dodge && elapsed >= 0 && elapsed < duration;

        public static float SlamAnimationProgress(float elapsed, int plannedImpact, int recoveryTicks,
            bool airborneStart, bool landed, int impactTickOffset)
        {
            int impactFrame = airborneStart ? AirSlamImpactFrame : GroundSlamImpactFrame;
            float clipFrames = impactFrame + SlamRecoveryFrames;
            if (!landed)
            {
                float frame = Mathf.Clamp01(elapsed / plannedImpact) * impactFrame;
                return Mathf.Min(frame, impactFrame - 1) / clipFrames;
            }

            if (elapsed < impactTickOffset)
                return Mathf.Clamp01(elapsed / impactTickOffset) * impactFrame / clipFrames;

            float recovery = Mathf.Clamp01((elapsed - impactTickOffset) / recoveryTicks);
            return (impactFrame + recovery * SlamRecoveryFrames) / clipFrames;
        }

        public static GrayboxRoundResult TeamResult(bool arena, int targetHp, int participants, bool anyStanding)
        {
            if (arena && targetHp == 0)
                return GrayboxRoundResult.Victory;

            return participants > 0 && !anyStanding
                ? GrayboxRoundResult.Defeat : GrayboxRoundResult.InProgress;
        }
    }
}

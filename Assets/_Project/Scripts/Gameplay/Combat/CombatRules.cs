namespace Game.Gameplay.Combat
{
    public static class CombatRules
    {
        public const int RescueDurationTicks = 120;
        public const float RescueRange = 2f;

        public static bool CanMaintainRescue(bool held, float distanceSquared) =>
            held && distanceSquared <= RescueRange * RescueRange;

        public static bool InHitWindow(int elapsed, int windup, int active) =>
            elapsed >= windup && elapsed - windup < active;

        public static bool IsInvulnerable(PlayerCombatAction action, int elapsed, int duration) =>
            action == PlayerCombatAction.Dodge && elapsed >= 0 && elapsed < duration;

        public static GrayboxRoundResult TeamResult(bool arena, int targetHp, int participants, bool anyStanding)
        {
            if (arena && targetHp == 0)
                return GrayboxRoundResult.Victory;

            return participants > 0 && !anyStanding
                ? GrayboxRoundResult.Defeat : GrayboxRoundResult.InProgress;
        }
    }
}

namespace Game.Gameplay.Dialogue
{
    public enum QuestStage { Available, Active, Submitted, Rewarded }

    public static class QuestRules
    {
        public static QuestStage Read(ulong states, int id) =>
            (QuestStage)((states >> (2 * (id - 1))) & 3UL);

        public static bool Unlocked(ulong states, int previousId) =>
            previousId == 0 || (previousId >= 1 && previousId <= 32 && Read(states, previousId) == QuestStage.Rewarded);

        public static int Credit(QuestStage stage, int current, int amount, int required) =>
            stage == QuestStage.Active && amount > 0 && current < required
                ? current + System.Math.Min(required - current, amount) : current;

        public static bool InArea(float dx, float dz, float radius) =>
            radius > 0 && dx * dx + dz * dz <= radius * radius;

        public static int Target(QuestStage stage, int accept, int submit, int reward) => stage switch
        {
            QuestStage.Available => accept,
            QuestStage.Active => submit,
            QuestStage.Submitted => reward,
            _ => 0
        };

        public static bool Matches(string condition, QuestStage stage) => condition switch
        {
            "Available" => stage == QuestStage.Available,
            "Active" => stage == QuestStage.Active,
            "Submitted" => stage == QuestStage.Submitted,
            "Rewarded" => stage == QuestStage.Rewarded,
            _ => false
        };

        public static bool TryAdvance(ulong states, int id, string action, out ulong next)
        {
            next = states;
            if (id < 1 || id > 32) return false;
            var stage = Read(states, id);
            if (!(stage == QuestStage.Available && action == "AcceptQuest" ||
                  stage == QuestStage.Active && action == "SubmitQuest" ||
                  stage == QuestStage.Submitted && action == "ClaimQuest")) return false;
            next += 1UL << (2 * (id - 1));
            return true;
        }
    }
}

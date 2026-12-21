namespace Game.Gameplay.Player
{
    public interface IAchievementProgress
    {
        int AchievementProgress(int id);
        bool AchievementUnlocked(int id);
        bool AchievementClaimed(int id);
    }
}

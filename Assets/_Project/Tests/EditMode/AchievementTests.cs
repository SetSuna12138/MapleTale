using Game.Editor;
using Game.Gameplay.Player;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class AchievementTests
    {
        [Test]
        public void ConfiguredProgressAndRewardsSurviveRestore() => AchievementChecks.Verify();

        [Test]
        public void StatisticsSaturateAndRemainCharacterSpecific()
        {
            var stats = new PlayerStatisticsService(null);
            stats.Record(PlayerStat.Collect, 10, int.MaxValue);
            stats.Record(PlayerStat.Collect, 10, 1);
            stats.Record(PlayerStat.Collect, 11, 2);
            var copy = new PlayerStatisticsService(stats.Capture(null));
            Assert.AreEqual(int.MaxValue, copy.Read(PlayerStat.Collect));
            Assert.AreEqual(int.MaxValue, copy.Read(PlayerStat.Collect, 10));
            Assert.AreEqual(2, copy.Distinct(PlayerStat.Collect));
            Assert.AreEqual(0, new PlayerStatisticsService(null).Read(PlayerStat.Collect));
        }
    }
}

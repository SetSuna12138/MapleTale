using System;
using System.IO;
using Game.Gameplay.Inventory;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class AchievementSaveTests
    {
        private string _root, _path;
        private SqlitePlayerSaveStore _store;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "MapleAchievement-" + Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_root, "test.sqlite3");
            _store = new SqlitePlayerSaveStore(_path, _root, "host");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static PlayerData Character() => new PlayerData
        {
            PlayerId = "host", Level = 3, Gold = 17, Slots = new long[3],
            Equipment = new long[6], Objectives = new int[32],
            AchievementStats = new[] { 1, 0, 42, 2, 101, 1 }, AchievementUnlocked = 1 | (1 << 29),
            AchievementClaimed = 1
        };

        [Test]
        public void JsonV1ImportsWithoutProgressThenRoundTripsV2()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "world_01"));
            string path = Path.Combine(folder.FullName, "host.json");
            File.WriteAllText(path, @"{""version"":1,""timestamp"":1,""worldId"":""world_01"",
                ""data"":{""PlayerId"":""host"",""Level"":3,""Experience"":7,""Gold"":17,
                ""QuestStates"":3,""Slots"":[0],""Equipment"":[0,0,0,0,0,0],""Objectives"":["
                + string.Join(",", new int[32]) + "]}}");
            var old = _store.Load(_ => true);
            Assert.That(old.Gold, Is.EqualTo(17));
            Assert.That(old.AchievementStats, Is.Empty);
            Assert.That(old.AchievementUnlocked, Is.Zero);
            Assert.That(old.AchievementClaimed, Is.Zero);
            var json = new PlayerSaveStore(_root, "host");
            var data = Character();
            json.Save(data);
            var restored = json.Load(_ => true);
            Assert.That(restored.AchievementStats, Is.EqualTo(data.AchievementStats));
            Assert.That(restored.AchievementUnlocked, Is.EqualTo(data.AchievementUnlocked));
            Assert.That(restored.AchievementClaimed, Is.EqualTo(data.AchievementClaimed));
        }

        [Test]
        public void SqliteV2MigratesCharactersAndPreviousSnapshot()
        {
            var data = Character();
            _store.Save(data);
            data.Gold = 30;
            _store.Save(data);
            // Recreate v2 without exposing the internal database adapter.
            var type = typeof(SqlitePlayerSaveStore).Assembly.GetType("Game.Gameplay.Inventory.SqliteConnection");
            using (var db = (IDisposable)Activator.CreateInstance(type, _path))
            {
                void Execute(string sql) => type.GetMethod("Execute").Invoke(db, new object[] { sql, Array.Empty<object>() });
                Execute("DROP TABLE PlayerAchievement");
                Execute("ALTER TABLE Recovery DROP COLUMN version");
                Execute("PRAGMA user_version=2");
            }
            var current = _store.Load(_ => true);
            Assert.That(current.Gold, Is.EqualTo(30));
            Assert.That(current.AchievementStats, Is.Empty);
            Assert.That(current.AchievementUnlocked, Is.Zero);
            Assert.That(current.AchievementClaimed, Is.Zero);
            var backup = _store.Load(p => p.Gold == 17);
            Assert.That(_store.Recovered, Is.True);
            Assert.That(backup.AchievementStats, Is.Empty);
            Assert.That(backup.AchievementClaimed, Is.Zero);
        }

        [Test]
        public void ClaimAndCurrencyCommitAndRollBackTogether()
        {
            var data = Character();
            _store.Save(data);
            data.Gold += 100;
            data.AchievementClaimed = data.AchievementUnlocked;
            data.Objectives[0] = -1;
            Assert.Throws<IOException>(() => _store.Save(data));
            var restored = _store.Load(_ => true);
            Assert.That(restored.Gold, Is.EqualTo(17));
            Assert.That(restored.AchievementClaimed, Is.EqualTo(1));
            Assert.That(restored.AchievementStats, Is.EqualTo(data.AchievementStats));
            data.Objectives[0] = 0;
            _store.Save(data);
            var claimed = _store.Load(_ => true);
            Assert.That(claimed.Gold, Is.EqualTo(117));
            Assert.That(claimed.AchievementClaimed, Is.EqualTo(data.AchievementUnlocked));
            Assert.That(_store.Load(p => p.Gold == 17).AchievementClaimed, Is.EqualTo(1));
        }

        [Test]
        public void InvalidProgressCannotOverwriteClaims()
        {
            var data = Character();
            _store.Save(data);
            data.AchievementClaimed = 2;
            Assert.Throws<InvalidDataException>(() => _store.Save(data));
            data.AchievementClaimed = 1;
            data.AchievementStats = new[] { 1, 0, 10, 1, 0, 11 };
            Assert.Throws<InvalidDataException>(() => _store.Save(data));
            data.AchievementStats = new[] { 1, 0, -1 };
            Assert.Throws<InvalidDataException>(() => _store.Save(data));
            Assert.That(_store.Load(_ => true).AchievementClaimed, Is.EqualTo(1));
        }
    }
}

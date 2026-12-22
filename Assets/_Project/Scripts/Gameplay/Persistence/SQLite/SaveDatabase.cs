using System;
using System.IO;
using Newtonsoft.Json;
using static Game.Gameplay.Inventory.SqliteConnection;

namespace Game.Gameplay.Inventory
{
    internal static class SaveDatabase
    {
        internal static string DatabasePath
        {
            get
            {
                string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                // Builds in this checkout share the editor's world.
                for (var dir = new DirectoryInfo(root); dir != null; dir = dir.Parent)
                    if (File.Exists(Path.Combine(dir.FullName, "ProjectSettings", "ProjectVersion.txt")))
                        return Path.Combine(dir.FullName, "LocalData", "world_01.sqlite3");
                return Path.Combine(UnityEngine.Application.persistentDataPath, "Saves", "world_01.sqlite3");
            }
        }

        internal static SqliteConnection Open(string path)
        {
            var db = new SqliteConnection(path);
            try
            {
                long version = -1;
                db.Query("PRAGMA user_version", r => version = Number(r, 0));
                if (version < 0 || version > 5) throw new NotSupportedException("Unsupported save database version.");
                if (version == 0) CreateDatabase(db);
                if (version < 2) MigrateAccounts(db);
                if (version < 3) MigrateAchievements(db);
                if (version < 4) MigrateBestiary(db);
                if (version < 5) MigratePreferences(db);
                return db;
            }
            catch { db.Dispose(); throw; }
        }

        private static void CreateDatabase(SqliteConnection db)
        {
            db.Execute("BEGIN IMMEDIATE");
            db.Execute("CREATE TABLE Player(id TEXT PRIMARY KEY, level INTEGER NOT NULL CHECK(level>0), xp INTEGER NOT NULL CHECK(xp>=0), capacity INTEGER NOT NULL, saved INTEGER NOT NULL) STRICT");
            const string owner = "player TEXT PRIMARY KEY REFERENCES Player(id) ON DELETE CASCADE";
            db.Execute($"CREATE TABLE PlayerCurrency({owner}, gold INTEGER NOT NULL CHECK(gold>=0)) STRICT");
            db.Execute($"CREATE TABLE Recovery({owner}, snapshot TEXT NOT NULL) STRICT");
            const string child = "player TEXT NOT NULL REFERENCES Player(id) ON DELETE CASCADE";
            db.Execute($"CREATE TABLE PlayerInventory({child}, slot INTEGER, item INTEGER, count INTEGER CHECK(count>0), instance INTEGER, PRIMARY KEY(player,slot)) STRICT");
            db.Execute($"CREATE TABLE PlayerEquipment({child}, slot INTEGER, item INTEGER, instance INTEGER CHECK(instance>0), PRIMARY KEY(player,slot)) STRICT");
            db.Execute($"CREATE TABLE PlayerQuest({child}, quest INTEGER, stage INTEGER CHECK(stage BETWEEN 0 AND 3), progress INTEGER CHECK(progress>=0), PRIMARY KEY(player,quest)) STRICT");
            db.Execute("PRAGMA user_version=1");
            db.Execute("COMMIT");
        }

        private static void MigrateAccounts(SqliteConnection db)
        {
            db.Execute("BEGIN IMMEDIATE");
            db.Execute(@"CREATE TABLE IF NOT EXISTS Account(
                id TEXT PRIMARY KEY, username TEXT UNIQUE NOT NULL, salt TEXT NOT NULL,
                passwordHash TEXT NOT NULL, iterations INTEGER NOT NULL,
                created INTEGER NOT NULL, lastLogin INTEGER) STRICT");
            db.Execute(@"CREATE TABLE IF NOT EXISTS Character(
                id TEXT PRIMARY KEY, account TEXT NOT NULL REFERENCES Account(id),
                name TEXT NOT NULL, saveKey TEXT UNIQUE NOT NULL, profession TEXT NOT NULL,
                created INTEGER NOT NULL, lastLogin INTEGER, UNIQUE(account,name)) STRICT");
            db.Execute("PRAGMA user_version=2");
            db.Execute("COMMIT");
        }

        private static void MigrateAchievements(SqliteConnection db)
        {
            db.Execute("BEGIN IMMEDIATE");
            db.Execute(@"CREATE TABLE PlayerAchievement(
                player TEXT PRIMARY KEY REFERENCES Player(id) ON DELETE CASCADE,
                unlocked INTEGER NOT NULL CHECK(unlocked BETWEEN 0 AND 1073741823),
                claimed INTEGER NOT NULL CHECK((claimed & ~unlocked)=0),
                stats TEXT NOT NULL) STRICT");
            db.Execute("INSERT INTO PlayerAchievement SELECT id,0,0,'[]' FROM Player");
            db.Execute("ALTER TABLE Recovery ADD COLUMN version INTEGER NOT NULL DEFAULT 1");
            db.Execute("PRAGMA user_version=3");
            db.Execute("COMMIT");
        }

        private static void MigrateBestiary(SqliteConnection db)
        {
            db.Execute("BEGIN IMMEDIATE");
            db.Execute(@"CREATE TABLE IF NOT EXISTS CharacterBestiary(
                owner TEXT NOT NULL REFERENCES Character(id) ON DELETE CASCADE,
                enemy INTEGER NOT NULL CHECK(enemy>0),
                stage INTEGER NOT NULL CHECK(stage IN (1,2)),
                viewed INTEGER NOT NULL CHECK(viewed BETWEEN 0 AND stage),
                PRIMARY KEY(owner,enemy)) STRICT");
            // 旧设备图鉴没有角色归属。只恢复角色自己有明确击杀记录的物种。
            db.Query(@"SELECT c.id,a.stats FROM Character c
                JOIN PlayerAchievement a ON a.player=c.saveKey", row =>
            {
                string owner = Text(row, 0);
                int[] stats;
                try { stats = JsonConvert.DeserializeObject<int[]>(Text(row, 1)); }
                catch (JsonException) { return; }
                if (stats == null || stats.Length % 3 != 0) return;
                for (int i = 0; i < stats.Length; i += 3)
                    if (stats[i] == (int)Game.Gameplay.Player.PlayerStat.Kill && stats[i+1] > 0 && stats[i+2] > 0)
                        db.Execute("INSERT OR IGNORE INTO CharacterBestiary VALUES(?,?,2,0)", owner, stats[i+1]);
            });
            db.Execute("PRAGMA user_version=4");
            db.Execute("COMMIT");
        }

        private static void MigratePreferences(SqliteConnection db)
        {
            db.Execute("BEGIN IMMEDIATE");
            db.Execute(@"CREATE TABLE IF NOT EXISTS CharacterPreferences(
                owner TEXT PRIMARY KEY REFERENCES Character(id) ON DELETE CASCADE,
                slots TEXT NOT NULL DEFAULT 'null',
                tracked INTEGER NOT NULL DEFAULT 0 CHECK(tracked BETWEEN 0 AND 32)) STRICT");
            db.Execute("PRAGMA user_version=5");
            db.Execute("COMMIT");
        }
    }
}

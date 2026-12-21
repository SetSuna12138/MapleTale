using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static Game.Gameplay.Inventory.SqliteConnection;

namespace Game.Gameplay.Inventory
{
    public sealed class SqlitePlayerSaveStore : IPlayerSaveStore
    {
        public static string DatabasePath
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

        private readonly string _path;
        private readonly string _id;
        private readonly PlayerSaveStore _legacy;
        public bool Recovered { get; private set; }

        public SqlitePlayerSaveStore(string path, string legacyRoot, string id)
        {
            _path = path;
            _id = id;
            _legacy = new PlayerSaveStore(legacyRoot, id);
        }

        private SqliteConnection Open() => OpenDatabase(_path);

        internal static SqliteConnection OpenDatabase(string path)
        {
            var db = new SqliteConnection(path);
            try
            {
                long version = -1;
                db.Query("PRAGMA user_version", r => version = Number(r, 0));
                if (version < 0 || version > 3) throw new NotSupportedException("Unsupported save database version.");
                if (version == 0) CreateDatabase(db);
                if (version < 2) LocalAccountService.Migrate(db);
                if (version < 3) MigrateAchievements(db);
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

        public List<string> Players()
        {
            using var db = Open();
            var ids = new List<string>();
            db.Query("SELECT id FROM Player ORDER BY saved DESC", r => ids.Add(Text(r, 0)));
            return ids;
        }

        private PlayerData Read(SqliteConnection db)
        {
            PlayerData data = null;
            db.Query("SELECT level,xp,capacity FROM Player WHERE id=?", r =>
            {
                long size = Number(r, 2);
                if (size < 1 || size > 210) throw new InvalidDataException("Invalid capacity.");
                data = new PlayerData { PlayerId = _id, Level = checked((int)Number(r, 0)),
                    Experience = Number(r, 1), Slots = new long[size], Gold = -1,
                    Equipment = new long[InventoryService.SlotCount], Objectives = new int[32] };
            }, _id);
            if (data == null) return null;
            db.Query("SELECT gold FROM PlayerCurrency WHERE player=?", r => data.Gold = checked((int)Number(r, 0)), _id);
            void LoadItem(IntPtr r, bool equipped)
            {
                int slot = checked((int)Number(r, 0)), item = checked((int)Number(r, 1));
                int count = checked((int)Number(r, 2)), instance = checked((int)Number(r, 3));
                var slots = equipped ? data.Equipment : data.Slots;
                if ((uint)slot >= slots.Length || item <= 0 || count <= 0 || instance < 0 ||
                    (instance != 0 && count != 1) || (equipped && instance == 0))
                    throw new InvalidDataException("Invalid item row.");
                slots[slot] = (instance == 0 ? new ItemStack(item, count) : ItemStack.Equipment(item, instance)).Pack();
            }
            db.Query("SELECT slot,item,count,instance FROM PlayerInventory WHERE player=?", r => LoadItem(r, false), _id);
            db.Query("SELECT slot,item,1,instance FROM PlayerEquipment WHERE player=?", r => LoadItem(r, true), _id);
            db.Query("SELECT quest,stage,progress FROM PlayerQuest WHERE player=?", r =>
            {
                int i = checked((int)Number(r, 0) - 1);
                if ((uint)i >= 32) throw new InvalidDataException("Invalid quest.");
                data.QuestStates |= (ulong)Number(r, 1) << (i * 2);
                data.Objectives[i] = checked((int)Number(r, 2));
            }, _id);
            if (data.Gold < 0) throw new InvalidDataException("Missing wallet.");
            data.AchievementStats = null;
            db.Query("SELECT unlocked,claimed,stats FROM PlayerAchievement WHERE player=?", r =>
            {
                data.AchievementUnlocked = checked((int)Number(r, 0));
                data.AchievementClaimed = checked((int)Number(r, 1));
                data.AchievementStats = JsonConvert.DeserializeObject<int[]>(Text(r, 2));
            }, _id);
            if (!data.ValidAchievements()) throw new InvalidDataException("Invalid achievement snapshot.");
            return data;
        }

        public PlayerData Load(Func<PlayerData, bool> validate)
        {
            Recovered = false;
            using var db = Open();
            db.Execute("BEGIN");
            PlayerData data;
            try { data = Read(db); }
            catch (Exception e) when (e is InvalidDataException || e is OverflowException || e is JsonException)
            {
                return Recover(db, validate);
            }
            if (data != null) return validate(data) ? data : Recover(db, validate);
            db.Execute("COMMIT");
            data = _legacy.Load(validate);
            if (data != null)
            {
                Recovered = _legacy.Recovered;
                Save(data);
            }
            return data;
        }

        private PlayerData Recover(SqliteConnection db, Func<PlayerData, bool> validate)
        {
            PlayerData previous = null;
            db.Query("SELECT snapshot,version FROM Recovery WHERE player=?", r =>
            {
                var json = JObject.Parse(Text(r, 0));
                long version = Number(r, 1);
                if (version == 1) PlayerSaveStore.MigrateV1(json);
                else if (version != PlayerSaveStore.Version) throw new InvalidDataException("Invalid recovery version.");
                previous = json.ToObject<PlayerData>();
            }, _id);
            if (previous?.PlayerId != _id || !previous.ValidAchievements() || !validate(previous))
                throw new InvalidDataException("No valid SQLite player snapshot.");
            Recovered = true;
            return previous;
        }

        public void Save(PlayerData data)
        {
            if (data.PlayerId != _id || data.Objectives?.Length != 32 ||
                data.Equipment?.Length != InventoryService.SlotCount || data.Slots == null ||
                data.Slots.Length < 1 || data.Slots.Length > 210 || !data.ValidAchievements())
                throw new InvalidDataException("Invalid player snapshot.");
            using var db = Open();
            // Closing the connection rolls back any uncommitted changes.
            db.Execute("BEGIN IMMEDIATE");
            var previous = Recovered ? null : Read(db);
            db.Execute("INSERT INTO Player VALUES(?,?,?,?,?) ON CONFLICT(id) DO UPDATE SET level=excluded.level,xp=excluded.xp,capacity=excluded.capacity,saved=excluded.saved",
                _id, data.Level, data.Experience, data.Slots.Length, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (previous != null)
                db.Execute("INSERT OR REPLACE INTO Recovery VALUES(?,?,?)", _id, JsonConvert.SerializeObject(previous),
                    PlayerSaveStore.Version);
            db.Execute("INSERT OR REPLACE INTO PlayerCurrency VALUES(?,?)", _id, data.Gold);
            db.Execute("INSERT OR REPLACE INTO PlayerAchievement VALUES(?,?,?,?)", _id, data.AchievementUnlocked,
                data.AchievementClaimed, JsonConvert.SerializeObject(data.AchievementStats));
            db.Execute("DELETE FROM PlayerInventory WHERE player=?", _id);
            db.Execute("DELETE FROM PlayerEquipment WHERE player=?", _id);
            db.Execute("DELETE FROM PlayerQuest WHERE player=?", _id);
            for (int i = 0; i < data.Slots.Length; i++)
            {
                if (data.Slots[i] == 0) continue;
                var s = ItemStack.Unpack(data.Slots[i]);
                db.Execute("INSERT INTO PlayerInventory VALUES(?,?,?,?,?)", _id, i, s.ItemId, s.Count, s.InstanceId);
            }
            for (int i = 0; i < data.Equipment.Length; i++)
            {
                if (data.Equipment[i] == 0) continue;
                var s = ItemStack.Unpack(data.Equipment[i]);
                db.Execute("INSERT INTO PlayerEquipment VALUES(?,?,?,?)", _id, i, s.ItemId, s.InstanceId);
            }
            for (int i = 0; i < 32; i++)
            {
                int stage = (int)((data.QuestStates >> (2 * i)) & 3);
                if (stage != 0 || data.Objectives[i] != 0)
                    db.Execute("INSERT INTO PlayerQuest VALUES(?,?,?,?)", _id, i + 1, stage, data.Objectives[i]);
            }
            db.Execute("COMMIT");
            Recovered = false;
        }
    }
}

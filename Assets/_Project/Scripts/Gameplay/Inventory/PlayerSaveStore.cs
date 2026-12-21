using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Gameplay.Inventory
{
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class PlayerData
    {
        public string PlayerId;
        public int Gold;
        public long[] Slots;
        public long[] Equipment;
        public int Level;
        public long Experience;
        public ulong QuestStates;
        public int[] Objectives;
        public int[] AchievementStats = Array.Empty<int>();
        public int AchievementUnlocked;
        public int AchievementClaimed;

        internal bool ValidAchievements()
        {
            if ((uint)AchievementUnlocked >= 1u << 30 || (AchievementClaimed & ~AchievementUnlocked) != 0 ||
                AchievementStats == null || AchievementStats.Length % 3 != 0) return false;
            if (AchievementStats.Length == 0) return true;
            var keys = new HashSet<(int, int)>();
            for (int i = 0; i < AchievementStats.Length; i += 3)
            {
                int code = AchievementStats[i], target = AchievementStats[i + 1];
                if (code < 0 || target < 0 || AchievementStats[i + 2] < 0 || !keys.Add((code, target))) return false;
            }
            return true;
        }
    }

    public interface IPlayerSaveStore
    {
        PlayerData Load(Func<PlayerData, bool> validate);
        void Save(PlayerData data);
    }

    public sealed class PlayerSaveStore : IPlayerSaveStore
    {
        [JsonObject(ItemRequired = Required.Always)]
        private sealed class Document
        {
            public int version;
            public long timestamp;
            public string worldId;
            public PlayerData data;
        }

        private readonly string _path;
        private readonly string _id;
        private const string World = "world_01";
        internal const int Version = 2;
        public bool Recovered { get; private set; }

        public PlayerSaveStore(string root, string id)
        {
            if (id != "host" && !Guid.TryParseExact(id, "N", out _) &&
                !(id != null && id.StartsWith("local_", StringComparison.Ordinal) && Guid.TryParseExact(id.Substring(6), "N", out _)))
                throw new ArgumentException(nameof(id));
            _id = id;
            _path = Path.Combine(root, World, id + ".json");
        }

        internal static void MigrateV1(JObject data)
        {
            data[nameof(PlayerData.AchievementStats)] = new JArray();
            data[nameof(PlayerData.AchievementUnlocked)] = 0;
            data[nameof(PlayerData.AchievementClaimed)] = 0;
        }

        public PlayerData Load(Func<PlayerData, bool> validate)
        {
            Recovered = false;
            foreach (string path in new[] { _path, _path + ".bak" })
            {
                try
                {
                    var json = JObject.Parse(File.ReadAllText(path));
                    if (json["version"]?.Type != JTokenType.Integer) continue;
                    if ((long)json["version"] > Version)
                        throw new NotSupportedException("Newer save version. Update the game.");
                    if ((long)json["version"] == 1 && json["data"] is JObject legacy)
                    {
                        MigrateV1(legacy);
                        json["version"] = Version;
                    }
                    var doc = json.ToObject<Document>();
                    if (doc?.version != Version || doc.worldId != World || doc.data?.PlayerId != _id ||
                        !doc.data.ValidAchievements() || !validate(doc.data)) continue;
                    Recovered = path != _path;
                    return doc.data;
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
                catch (JsonException) { }
            }
            if (File.Exists(_path) || File.Exists(_path + ".bak"))
                throw new InvalidDataException("No valid player save. Original files preserved.");
            return null;
        }

        public void Save(PlayerData data)
        {
            if (data.PlayerId != _id) throw new InvalidDataException("Player identity mismatch.");
            if (!data.ValidAchievements()) throw new InvalidDataException("Invalid achievement snapshot.");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            var doc = new Document { version = Version, timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                worldId = World, data = data };
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(doc, Formatting.Indented));
            if (File.Exists(_path))
                File.Replace(temp, _path, Recovered ? _path + ".damaged" : _path + ".bak");
            else File.Move(temp, _path);
            Recovered = false;
        }
    }
}

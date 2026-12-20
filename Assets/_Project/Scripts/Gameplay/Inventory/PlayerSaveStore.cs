using System;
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
        public bool Recovered { get; private set; }

        public PlayerSaveStore(string root, string id)
        {
            if (id != "host" && !Guid.TryParseExact(id, "N", out _) &&
                !(id != null && id.StartsWith("local_", StringComparison.Ordinal) && Guid.TryParseExact(id.Substring(6), "N", out _)))
                throw new ArgumentException(nameof(id));
            _id = id;
            _path = Path.Combine(root, World, id + ".json");
        }

        public PlayerData Load(Func<PlayerData, bool> validate)
        {
            Recovered = false;
            foreach (string path in new[] { _path, _path + ".bak" })
            {
                try
                {
                    var json = JObject.Parse(File.ReadAllText(path));
                    if (json["version"]?.Type == JTokenType.Integer && (long)json["version"] > 1)
                        throw new NotSupportedException("Newer save version. Update the game.");
                    var doc = json.ToObject<Document>();
                    if (doc?.version != 1 || doc.worldId != World || doc.data?.PlayerId != _id ||
                        !validate(doc.data)) continue;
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
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            var doc = new Document { version = 1, timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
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

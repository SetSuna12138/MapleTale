using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Luban;
using MapleConfig;
using MapleConfig.InventoryConfig;

namespace Game.Core.Config
{
    // 在 Unity 主线程调用。并发请求共用一次加载，失败后下次调用重新读取。
    public sealed class ConfigService : IConfigService
    {
        private readonly Func<Task<Dictionary<string, byte[]>>> _load;
        private Task _initialization;
        private Tables _tables;
        private Dictionary<int, List<EquipmentBonus>> _bonuses;

        public IReadOnlyList<EquipmentBonus> Bonuses(int itemId) =>
            _bonuses.TryGetValue(itemId, out var rows) ? rows : Array.Empty<EquipmentBonus>();

        public ConfigService(Func<Task<Dictionary<string, byte[]>>> load)
        {
            _load = load ?? throw new ArgumentNullException(nameof(load));
        }

        public bool IsReady => _tables != null;
        public Tables Tables => _tables ?? throw new InvalidOperationException("Configuration is not ready.");

        public Task InitializeAsync()
        {
            if (_initialization == null || _initialization.IsFaulted || _initialization.IsCanceled)
                _initialization = LoadAsync();
            return _initialization;
        }

        public bool TryGetItem(int id, out Item item)
        {
            item = _tables?.TbItem.GetOrDefault(id);
            return item != null;
        }

        private async Task LoadAsync()
        {
            var files = await _load();
            string current = null;
            ByteBuf buffer = null;

            void CheckEnd()
            {
                if (buffer != null && buffer.Remaining != 0)
                    throw new InvalidDataException($"Unexpected data at end of {current}.bytes.");
            }

            ByteBuf Open(string key)
            {
                CheckEnd();
                current = key;
                if (!files.TryGetValue(key, out var bytes) || bytes == null || bytes.Length == 0)
                    throw new InvalidDataException($"Missing or empty table: {key}.bytes");
                buffer = new ByteBuf(bytes);
                return buffer;
            }

            Tables tables;
            try
            {
                tables = new Tables(Open);
                CheckEnd();
            }
            catch (Exception error) when (!(error is InvalidDataException))
            {
                throw new InvalidDataException($"Cannot decode {current}.bytes.", error);
            }

            if (tables.TbCharacter.GetOrDefault(1) == null)
                throw new InvalidDataException("Missing default character configuration.");
            if (tables.TbCharacter.GetOrDefault(2) == null || tables.TbEnemy.GetOrDefault(1) == null)
                throw new InvalidDataException("Missing player or enemy profile.");
            foreach (var profile in tables.TbCharacter.DataList)
            {
                if (profile.BasicId_Ref?.Kind != "Basic" || profile.SkillId_Ref?.Kind != "Active" ||
                    profile.DodgeId_Ref?.Kind != "Dodge" ||
                    profile.SlamId_Ref?.Kind != (profile.SlamId == 0 ? "None" : "Slam"))
                    throw new InvalidDataException($"Invalid skills for character {profile.Id}.");
            }
            foreach (var enemy in tables.TbEnemy.DataList)
                if (enemy.SkillId_Ref?.Kind != "Enemy")
                    throw new InvalidDataException($"Invalid attack for enemy {enemy.Id}.");
            var totals = new Dictionary<int, int>();
            foreach (var spawn in tables.TbSpawn.DataList)
            {
                totals.TryGetValue(spawn.ZoneId, out int total);
                if (spawn.ZoneId < 1 || spawn.EnemyId_Ref == null || spawn.EnemyId_Ref.Rank == "训练" ||
                    spawn.Count < 1 || spawn.Count > 32 - total ||
                    !(spawn.Spacing >= 1.5f && spawn.Spacing <= 100f) ||
                    !(spawn.SafeRadius >= 1f && spawn.SafeRadius <= 100f))
                    throw new InvalidDataException($"Invalid monster spawn rule {spawn.Id}.");
                totals[spawn.ZoneId] = total + spawn.Count;
            }
            var ranks = new Dictionary<int, List<MapleConfig.CombatConfig.SkillLevel>>();
            foreach (var row in tables.TbSkillLevel.DataList)
            {
                var skill = row.SkillId_Ref;
                if (skill == null || (skill.Kind != "Active" && skill.Kind != "Slam") ||
                    row.ManaCost < 0 || row.BonusPercent < 0 || row.BonusPercent > int.MaxValue - skill.MultiplierPercent ||
                    row.ReductionTicks < 0 || row.ReductionTicks >= skill.CooldownTicks)
                    throw new InvalidDataException($"Invalid skill level {row.Id}.");
                if (!ranks.TryGetValue(row.SkillId, out var list))
                    ranks[row.SkillId] = list = new List<MapleConfig.CombatConfig.SkillLevel>();
                list.Add(row);
            }
            foreach (var skill in tables.TbSkill.DataList)
            {
                if (skill.Kind != "Active" && skill.Kind != "Slam") continue;
                if (!ranks.TryGetValue(skill.Id, out var rows))
                    throw new InvalidDataException($"Missing ranks for skill {skill.Id}.");
                rows.Sort((a, b) => a.Rank.CompareTo(b.Rank));
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.Rank != i + 1 || (i == 0
                        ? row.RequiredLevel != 1 || row.BonusPercent != 0 || row.ReductionTicks != 0
                        : row.RequiredLevel <= rows[i - 1].RequiredLevel))
                        throw new InvalidDataException($"Invalid rank sequence for skill {skill.Id}.");
                }
            }
            var buffKeys = new HashSet<(int, string)>();
            foreach (var row in tables.TbBuff.DataList)
            {
                string kind = row.SkillId_Ref?.Kind;
                bool supported = ((kind == "Active" || kind == "Slam") &&
                    (row.Kind == "Regen" || row.Kind == "AttackUp")) ||
                    (kind == "Enemy" && (row.Kind == "Poison" || row.Kind == "Slow"));
                bool periodic = row.Kind == "Regen" || row.Kind == "Poison";
                if (!supported || row.Id <= 0 || string.IsNullOrWhiteSpace(row.Name) ||
                    row.Amount < 1 || row.Amount > 10000 || row.DurationTicks < 1 || row.DurationTicks > 36000 ||
                    (periodic ? row.IntervalTicks <= 0 || row.IntervalTicks > row.DurationTicks : row.IntervalTicks != 0) ||
                    !buffKeys.Add((row.SkillId, row.Kind)))
                    throw new InvalidDataException($"Invalid buff {row.Id}.");
            }
            var dropSlots = new Dictionary<int, double>();
            foreach (var row in tables.TbDrop.DataList)
            {
                if (row.EnemyId_Ref == null || row.ItemId_Ref == null || row.MinCount < 1 ||
                    row.MaxCount < row.MinCount || row.MaxCount > 999 || (uint)row.Chance > 10000 ||
                    row.Lifetime < 1 || row.Lifetime > 60)
                    throw new InvalidDataException($"Invalid drop rule {row.Id}.");
                double respawn = row.EnemyId_Ref.RespawnSeconds;
                dropSlots.TryGetValue(row.EnemyId, out double used);
                used += respawn > 0 ? Math.Ceiling(row.Lifetime / respawn) : 1;
                if (used > 24) throw new InvalidDataException($"Drop capacity exceeded for enemy {row.EnemyId}.");
                dropSlots[row.EnemyId] = used;
            }
            var inventory = tables.TbInventory.GetOrDefault(1);
            if (inventory == null || inventory.InitialCapacity < 1 || inventory.InitialCapacity > 210 || inventory.InitialCapacity > inventory.MaxCapacity)
                throw new InvalidDataException("Invalid default inventory configuration.");
            var bonuses = new Dictionary<int, List<EquipmentBonus>>();
            foreach (var row in tables.TbEquipmentBonus.DataList)
            {
                if (!bonuses.TryGetValue(row.ItemId, out var list))
                    bonuses[row.ItemId] = list = new List<EquipmentBonus>();
                list.Add(row);
            }
            foreach (var gear in tables.TbEquipment.DataList)
                if (gear.ItemId_Ref?.TypeId != 1 || gear.Slot < 1 || gear.Slot > 6 ||
                    gear.MinLevel < 1 || string.IsNullOrWhiteSpace(gear.RequiredJob))
                    throw new InvalidDataException($"Invalid equipment {gear.ItemId}.");
            long starterSlots = 0;
            foreach (var item in tables.TbItem.DataList)
            {
                if (item.Id <= 0 || item.MaxStack <= 0 || (item.TypeId == 1 &&
                    (tables.TbEquipment.GetOrDefault(item.Id) == null || !bonuses.ContainsKey(item.Id) || item.MaxStack != 1)))
                    throw new InvalidDataException($"Invalid inventory item {item.Id}.");
                starterSlots += (item.StarterCount + (long)item.MaxStack - 1) / item.MaxStack;
                if (starterSlots > inventory.InitialCapacity)
                    throw new InvalidDataException("Starter inventory exceeds capacity.");
                if (item.TypeId_Ref == null || item.QualityId_Ref == null || item.EffectId_Ref == null)
                    throw new InvalidDataException($"Invalid reference in Item {item.Id}.");
            }

            ValidateAchievements(tables);
            // 完成全部反序列化和跨表校验后才允许业务查询。
            _bonuses = bonuses;
            _tables = tables;
        }

        private static void ValidateAchievements(Tables tables)
        {
            if (tables.TbAchievement.DataList.Count == 0)
                throw new InvalidDataException("Missing achievement definitions.");
            foreach (var row in tables.TbAchievement.DataList)
            {
                if (row.Id < 1 || row.Id > 30 || row.Required < 1 || row.Hidden || row.PreviousId != 0 ||
                    string.IsNullOrWhiteSpace(row.Name) || string.IsNullOrWhiteSpace(row.Description) ||
                    string.IsNullOrWhiteSpace(row.Category))
                    throw new InvalidDataException($"Invalid achievement definition {row.Id}.");

                int id = row.TargetId;
                bool validTarget = row.StatType switch
                {
                    "Kill" => id == 0 || (tables.TbEnemy.GetOrDefault(id) is { } enemy && enemy.Rank != "训练"),
                    "Talk" => id == 0 || tables.TbNpc.GetOrDefault(id) != null,
                    "Quest" => id == 0 || tables.TbQuest.GetOrDefault(id) != null,
                    "Buy" or "Sell" or "Collect" => id == 0 || tables.TbItem.GetOrDefault(id) != null,
                    "Level" or "Equip" => id == 0,
                    _ => false
                };
                bool validCondition = row.StatType is "Level" or "Equip"
                    ? row.ConditionType == "Max"
                    : row.ConditionType switch
                    {
                        "Count" => true,
                        "Flag" => row.Required == 1,
                        "Distinct" => id == 0,
                        _ => false
                    };
                if (id < 0 || !validTarget || !validCondition)
                    throw new InvalidDataException($"Invalid achievement condition {row.Id}.");

                var reward = tables.TbItem.GetOrDefault(row.RewardItemId);
                bool validReward = row.RewardItemId == 0
                    ? row.RewardCount == 0 && row.GoldReward > 0
                    : reward != null && reward.TypeId != 1 && reward.MaxStack > 1 &&
                      row.RewardCount > 0 && row.RewardCount <= reward.MaxStack;
                if (!validReward || row.GoldReward < 0)
                    throw new InvalidDataException($"Invalid achievement reward {row.Id}.");
            }
        }
    }
}

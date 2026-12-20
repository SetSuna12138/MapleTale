using Game.Gameplay.Loot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Attributes;
#if UNITY_EDITOR
using Game.Foundation;
using UnityEditor;
#endif

namespace Game.Editor
{
    public static class InventoryChecks
    {
#if UNITY_EDITOR
        [MenuItem("Tools/Project/Validate Inventory")]
        private static async void Validate()
        {
            await RunAsync();
            Log.Info("[Inventory] Inventory checks passed.");
        }

        [MenuItem("Tools/Project/Level Up Once (Host)")]
        private static void LevelUp()
        {
            if (EditorApplication.isPlaying && Services.TryGet<IInventoryService>(out var service) &&
                service is InventoryService bag && bag.TestLevelUp != null)
                bag.TestLevelUp();
            else
                Log.Warn("[Inventory] Enter a host session first.");
        }

        [MenuItem("Tools/Project/Fill Test Backpack (Host)")]
        private static void Fill()
        {
            if (EditorApplication.isPlaying && Services.TryGet<IInventoryService>(out var service) &&
                service is InventoryService bag && bag.FillTestBag != null)
                bag.FillTestBag();
            else
                Log.Warn("[Inventory] Enter a host session first.");
        }
#endif
        private static void CheckGrocery(ConfigService config)
        {
            const int potion = 10001;
            var merchant = config.Tables.TbNpc.Get(GroceryShop.MerchantId);
            Require(merchant.Type == "Shop" && merchant.InteractionRange > 0, "Merchant config");
            var shop = new InventoryService(config, GroceryShop.StartingGold);
            for (int i = 0; i < GroceryShop.Count; i++)
            {
                int id = GroceryShop.ItemAt(i);
                Require(GroceryShop.Price(config, id) > 0, "Missing shop price");
            }
            int price = GroceryShop.Price(config, potion);
            int changes = 0;
            shop.Model.OnChanged += () => changes++;
            Require(shop.Purchase(40001, 1) == TradeResult.Invalid &&
                shop.Purchase(potion, 0) == TradeResult.Invalid &&
                shop.Purchase(potion, -1) == TradeResult.Invalid &&
                shop.Purchase(potion, int.MaxValue) == TradeResult.Invalid &&
                changes == 0 && shop.Model.Gold == GroceryShop.StartingGold, "Reject malformed purchase");

            var remote = new InventoryService(config, price * 3);
            Require(GroceryShop.Process(remote, 0, 1, 1, 1, true, potion, 1) == TradeResult.Success &&
                GroceryShop.Process(remote, 1, 1, 2, 1, true, potion, 1) == TradeResult.None &&
                GroceryShop.Process(remote, 1, 2, 2, 1, true, potion, 1) == TradeResult.Stale &&
                GroceryShop.Process(remote, 2, 3, 2, 2, false, potion, 1) == TradeResult.Unavailable &&
                remote.Model.Gold == price * 2 && remote.Model[0].Count == 1,
                "Repeated, stale or out-of-range request affected wallet");
            var exact = new InventoryService(config, price * 2);
            Require(exact.Purchase(potion, 2) == TradeResult.Success && exact.Model.Gold == 0 &&
                exact.Model[0].Count == 2 && exact.Model[0].ItemId == potion, "Exact payment");
            Require(exact.Purchase(potion, 1) == TradeResult.NotEnoughGold &&
                exact.Model[0].Count == 2 && exact.Model.Gold == 0, "No overdraft");

            int max = config.Tables.TbItem.Get(potion).MaxStack;
            var full = new InventoryService(config, price * 5);
            Require(full.TryAdd(potion, max - 1) && full.TryAdd(20001, full.Model.Capacity - 1), "Fill bag");
            int notices = 0;
            full.Model.OnChanged += () =>
            {
                notices++;
                Require(full.Model.Gold == price * 4 && full.Model[0].Count == max, "Partial shop notification");
            };
            Require(full.Purchase(potion, 2) == TradeResult.BagFull && full.Model.Gold == price * 5 &&
                full.Model[0].Count == max - 1 && notices == 0, "No partial purchase");
            Require(full.Purchase(potion, 1) == TradeResult.Success && notices == 1, "Merge into last stack");
            Require(shop.Model.Gold == GroceryShop.StartingGold && shop.Model.Used == 0, "Independent wallets");
        }

        private static async Task CheckAccounts()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".sqlite3");
            try
            {
                var old = Guid.NewGuid().ToString("N");
                var accounts = new LocalAccountService(db, old);
                string password = Guid.NewGuid().ToString("N");
                await accounts.RegisterAsync("Maple001", password);
                try { await accounts.LoginAsync("maple001", password + "x"); throw new Exception("Wrong password accepted"); }
                catch (ArgumentException) { }
                await accounts.LoginAsync("maple001", password);
                Require(accounts.IsFirstCharacter(), "First character");
                accounts.CreateCharacter("枫叶");
                accounts.CreateCharacter("晨光");
                var roles = accounts.Characters();
                Require(roles.Count == 2 && roles[0].SaveKey == "host" && roles[0].Id == old &&
                    roles[1].SaveKey == "local_" + roles[1].Id, "Independent save keys");
                accounts.Select(roles[1].Id);
                accounts.Logout();
                Require(accounts.Selected == null, "Logout clears identity");
                await accounts.RegisterAsync("Maple002", password);
                await accounts.LoginAsync("Maple002", password);
                Require(accounts.Characters().Count == 0, "Account isolation");
                try { accounts.Select(old); throw new Exception("Cross account selection"); }
                catch (ArgumentException) { }
                accounts.CreateCharacter("枫叶");
                Require(accounts.Characters()[0].SaveKey != "host", "Legacy owner unique");
            }
            finally { if (File.Exists(db)) File.Delete(db); }
        }

        private static void CheckPlayerSave(ConfigService config)
        {
            string root = Path.Combine(Path.GetTempPath(), "MapleSave-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(root, "world_01", "host.json");
            try
            {
                var store = new PlayerSaveStore(root, "host");
                Require(store.Load(_ => true) == null, "Fresh character");
                CharacterAttributes Stats() => new CharacterAttributes(config.Tables.TbCharacter.Get(1),
                    config.Tables.TbSkillLevel);
                var original = new InventoryService(config, 123);
                var stats = Stats();
                stats.SetLevel(3);
                int hp = 1, mp = 1;
                Require(original.TryAdd(20001, 2) && original.TryAdd(10001, 3) &&
                    original.Apply(BagAction.Use, 0, 20001, stats, ref hp, ref mp,
                        original.Model[0].InstanceId) == BagResult.Success, "Save setup");
                var data = new PlayerData { PlayerId = "host", Level = 3, Experience = 42,
                    QuestStates = 3, Objectives = new int[32] };
                data.Objectives[0] = 1;
                original.Capture(data);
                store.Save(data);
                data.Gold = 145;
                store.Save(data);
                var copy = new InventoryService(config);
                var restored = Stats();
                var result = store.Load(d => copy.Restore(d, restored));
                Require(result.Gold == 145 && result.Experience == 42 && result.QuestStates == 3 &&
                    result.Objectives[0] == 1 && copy.Model.Gold == 145 && copy.Model[2].Count == 3 &&
                    copy.EquippedItem(0).Pack() == original.EquippedItem(0).Pack() &&
                    restored.Current.Level == 3 && restored.Current.BaseAttack == stats.Current.BaseAttack,
                    "Restore player, equipment and progress");
                string dbPath = Path.Combine(root, "test.sqlite3");
                var sqlite = new SqlitePlayerSaveStore(dbPath, root, "host");
                try
                {
                    var migrated = sqlite.Load(d => copy.Restore(d, restored));
                    Require(migrated.Gold == 145 && sqlite.Players().Count == 1, "SQLite import");
                    migrated.Gold = 0;
                    migrated.QuestStates |= 3UL << 62;
                    sqlite.Save(migrated);
                    migrated.Level++;
                    migrated.Gold = 500;
                    migrated.Objectives[31] = -1;
                    try { sqlite.Save(migrated); throw new Exception("Invalid progress accepted"); }
                    catch (IOException) { }
                    var saved = sqlite.Load(d => copy.Restore(d, restored));
                    Require(saved.Gold == 0 && saved.Level == 3 && saved.QuestStates == (3UL << 62 | 3UL) &&
                        saved.Objectives[0] == 1 && saved.Experience == 42 && copy.Model[2].Count == 3 &&
                        copy.EquippedItem(0).Pack() == original.EquippedItem(0).Pack(), "SQLite rollback");
                    var guest = new SqlitePlayerSaveStore(dbPath, root, Guid.NewGuid().ToString("N"));
                    Require(guest.Load(_ => true) == null, "SQLite guest isolation");
                    Require(sqlite.Load(d => d.Gold > 0).Gold == 145 && sqlite.Recovered, "SQLite backup");
                }
                finally { if (File.Exists(dbPath)) File.Delete(dbPath); }
                result.Slots[0] = result.Equipment[0];
                Require(!copy.Restore(result, restored) && copy.Model[0].Count == 0, "Duplicate gear rejected");
                Require(new PlayerSaveStore(root, Guid.NewGuid().ToString("N")).Load(_ => true) == null,
                    "Guest isolation");
                File.WriteAllText(path, "{");
                Require(store.Load(_ => true).Gold == 123 && store.Recovered, "Recover previous save");
                store.Save(data);
                Require(store.Load(_ => true).Gold == 145 && !store.Recovered, "Repair primary");
                File.WriteAllText(path, "{\"version\":2,\"timestamp\":1,\"worldId\":\"world_01\",\"data\":{}}");
                try { store.Load(_ => true); throw new Exception("Future version overwritten"); }
                catch (NotSupportedException) { }
                File.WriteAllText(path, "{");
                File.WriteAllText(path + ".bak", "{");
                try { store.Load(_ => true); throw new Exception("Invalid save accepted"); }
                catch (InvalidDataException) { }
            }
            finally
            {
                foreach (string suffix in new[] { "", ".tmp", ".bak", ".damaged" })
                    if (File.Exists(path + suffix)) File.Delete(path + suffix);
                if (Directory.Exists(Path.GetDirectoryName(path))) Directory.Delete(Path.GetDirectoryName(path));
                if (Directory.Exists(root)) Directory.Delete(root);
            }
        }

        private static void CheckEconomy(ConfigService config)
        {
            var full = new InventoryService(config, 0);
            Require(full.TryAdd(20001, full.Model.Capacity), "Fill bag");
            int coins = System.Math.Max(1, config.Tables.TbEnemy.Get(1002).GoldReward);
            int reward = config.Tables.TbQuest.Get(2).GoldReward;
            int token = 8;
            BagResult Pickup() => DropRules.Collect(full, ref token, 8, DropRules.GoldId,
                coins, false, 1f);
            Require(Pickup() == BagResult.Success &&
                Pickup() == BagResult.Stale && full.Model.Gold == coins, "Gold bypasses capacity once");
            Require(!full.TryGrantReward(10001, 1, 50) && full.Model.Gold == coins, "No partial reward");

            TradeResult Sell(InventoryService bag, int id, int instance = 0, int last = 0) =>
                GroceryShop.Process(bag, last, 1, 0, 0, true, id, 1, TradeAction.Sell, 0, instance);
            int first = full.Model[0].InstanceId;
            int second = full.Model[1].InstanceId;
            Require(Sell(full, 20001, second) == TradeResult.Stale &&
                Sell(full, 20001, first) == TradeResult.Success && full.Model[1].InstanceId == second,
                "Only sell the chosen equipment");
            var bag = new InventoryService(config, 0);
            Require(bag.TryGrantReward(10001, 2, reward) && bag.Model.Gold == reward &&
                Sell(bag, 10001) == TradeResult.Success && Sell(bag, 10001, last: 1) == TradeResult.None &&
                bag.Model[0].Count == 1 && bag.Model.Gold == reward + GroceryShop.SellPrice(config, 10001),
                "Reward and single sale");
            Require(bag.TryGrantReward(10001, 1, 0) && bag.Model[0].Count == 2 &&
                bag.Model.Gold == reward + GroceryShop.SellPrice(config, 10001), "Item-only reward");
            var capped = new InventoryService(config, int.MaxValue);
            Require(!capped.TryGrantReward(10001, 1, 1) && capped.Model.Used == 0 &&
                !capped.TryCreditGold(1) && capped.TryAdd(10001, 1) &&
                Sell(capped, 10001) == TradeResult.GoldLimit && capped.Model[0].Count == 1,
                "Gold overflow preserves inventory");
            Require(GroceryShop.SellPrice(config, 40001) == 0, "No quest item sale");
        }

        private static void CheckLoot(ConfigService config)
        {
            Require(!DropRules.Rolls(0, 0) && DropRules.Rolls(10000, 9999) &&
                DropRules.Rolls(3000, 2999) && !DropRules.Rolls(3000, 3000), "Drop chance boundaries");
            Require(!DropRules.CanClaim(7, 6, false, 1f) && !DropRules.CanClaim(7, 7, true, 1f) &&
                !DropRules.CanClaim(7, 7, false, 4.01f) && DropRules.CanClaim(7, 7, false, 4f),
                "Stale, expired and distant pickups");
            var full = new InventoryService(config);
            var other = new InventoryService(config);
            Require(full.TryAdd(20001, full.Model.Capacity), "Fill pickup test bag");
            var rules = config.Tables.TbDrop.DataList;
            Require(rules.Count > 0, "Missing drop rules");
            foreach (var rule in rules)
            {
                Require(rule.EnemyId_Ref is not null && rule.ItemId_Ref is not null &&
                    rule.MinCount > 0 && rule.MinCount <= rule.MaxCount, "Drop references and bounds");
            }

            int token = 7;
            BagResult Collect(InventoryService bag) => DropRules.Collect(bag, ref token, 7,
                rules[0].ItemId, rules[0].MinCount, false, 1f);
            Require(Collect(full) == BagResult.PickupFull && token == 7, "Full bag preserves drop");
            Require(Collect(other) == BagResult.Success && token == 0 &&
                Collect(full) == BagResult.Stale && Collect(other) == BagResult.Stale, "One winner per drop");
        }

        public static async Task RunAsync()
        {
            var data = new Dictionary<string, byte[]>();
            foreach (var file in Directory.GetFiles("Assets/_Project/Content/Data/Binary", "*.bytes"))
                data.Add(Path.GetFileNameWithoutExtension(file), File.ReadAllBytes(file));
            var config = new ConfigService(() => Task.FromResult(data));
            await config.InitializeAsync();
            CheckGrocery(config);
            CheckEconomy(config);
            CheckPlayerSave(config);
            await CheckAccounts();
            CheckLoot(config);
            var bag = new InventoryService(config);
            var model = bag.Model;
            int changes = 0;
            model.OnChanged += () => changes++;
            const int potion = 10001;
            const int sword = 20001;
            int max = config.Tables.TbItem.Get(potion).MaxStack;
            Require(model.Used == 0 && model.Capacity == config.Tables.TbInventory.Get(1).InitialCapacity, "Capacity");
            Require(!bag.TryAdd(-1, 2) && !bag.TryAdd(potion, 0) && !bag.TryRemove(potion, -1), "Invalid input");
            Require(bag.TryAdd(potion, max + 3) && model[0].Count == max && model[1].Count == 3, "Split");
            Require(!bag.TryRemove(potion, max + 4) && changes == 1, "Atomic removal");
            Require(bag.TryRemove(potion, 4) && model[0].Count == max - 1 && model.Used == 1, "Multi-stack removal");
            Require(bag.TryAdd(potion, 2) && model[1].Count == 1, "Partial stack priority");
            Require(!bag.TryDiscard(-1, potion, 1) && !bag.TryDiscard(0, sword, 1), "Stale selection");
            Require(bag.TryDiscard(0, potion, 1) && bag.TryAdd(sword, 1), "Discard");
            bag.Sort();
            Require(model.Used == 2 && model[0].ItemId == sword && model[1].Count == max, "Sort and merge");
            Require(bag.TryAdd(sword, model.Capacity - 2) && model.Used == model.Capacity, "Fill");
            Require(!bag.TryAdd(sword, 1) && !bag.TryAdd(potion, int.MaxValue), "Full");
            Require(bag.TryRemove(potion, 1) && !bag.TryAdd(potion, 2) && model[1].Count == max - 1, "Atomic add");
            Require(bag.TryAdd(potion, 1) && model.Used == model.Capacity, "Full with partial stack");
            Require(changes == 9, "One event per successful command");
            CheckQuickSlots(config);
            CheckActions(config);
            CheckEquipment(config);
            CheckInstances(config);
        }

        private static void CheckQuickSlots(IConfigService config)
        {
            var bag = new InventoryService(config);
            var keys = new QuickSlots(config, bag);
            Require(keys[0] == 10001 && keys[1] == 10002, "Starter consumables");
            Require(!keys.Toggle(0, 20001) && !keys.Toggle(9, 10001) &&
                !keys.Toggle(2, 30001) && keys[0] == 10001, "Reject invalid bindings");
            Require(keys.Toggle(8, 10001) && keys[0] == 0 && keys[8] == 10001, "Move shortcut");
            int amount = config.Tables.TbItem.Get(10001).MaxStack + 2;
            Require(bag.TryAdd(10002, 1) && bag.TryAdd(10001, amount) && keys.Count(8) == amount,
                "Total across stacks");
            bag.Sort();
            int source = keys.FindStack(8);
            Require(source >= 0 && bag.Model[source].ItemId == 10001, "Resolve after sorting");
            Require(bag.TryRemove(10001, amount) && keys.FindStack(8) == -1 &&
                keys.Count(8) == 0 && keys[8] == 10001, "Retain empty binding");
            Require(bag.TryAdd(10001, 1) && keys.FindStack(8) >= 0 &&
                keys.Toggle(8, 10001) && keys[8] == 0, "Refill and unbind");

            var upgrade = EquipmentComparison.Compare(config, 20004, 20001);
            var downgrade = EquipmentComparison.Compare(config, 20001, 20004);
            var same = EquipmentComparison.Compare(config, 20004, 20004);
            Require(upgrade["BaseAttack"].delta == config.Bonuses(20004)[0].Flat - config.Bonuses(20001)[0].Flat,
                "Same-slot flat difference");
            Require(upgrade["Strength"].pointsDelta > 0 && downgrade["Strength"].flat == 0 &&
                downgrade["Strength"].pointsDelta == -upgrade["Strength"].pointsDelta &&
                downgrade["CritPercent"].delta < 0, "Removed flat and percentage bonuses");
            foreach (var pair in same)
                Require(pair.Value.delta == 0 && pair.Value.pointsDelta == 0, "Identical equipment");
        }

        private static void CheckActions(IConfigService config)
        {
            var stats = new CharacterAttributes(config.Tables.TbCharacter.Get(1), config.Tables.TbSkillLevel);
            var initial = stats.Current;
            var bag = new InventoryService(config);
            int hp = initial.MaxHp, mp = initial.MaxMp;
            BagResult Use(int index, int id) => bag.Apply(BagAction.Use, index, id, stats, ref hp, ref mp, bag.Model[index].InstanceId);
            bag.TryAdd(10001, 2);
            bag.TryAdd(10002, 2);
            Require(Use(0, 10001) == BagResult.AtCap && bag.Model[0].Count == 2, "No overheal consumption");
            hp = 0;
            Require(Use(0, 10001) == BagResult.Unavailable && bag.Model[0].Count == 2, "No potion revival");
            hp = initial.MaxHp - 1;
            mp = initial.MaxMp - 1;
            Require(Use(0, 10002) == BagResult.Stale && Use(0, 10001) == BagResult.Success &&
                hp == initial.MaxHp && bag.Model[0].Count == 1, "Heal and consume one");
            Require(Use(1, 10002) == BagResult.Success && mp == initial.MaxMp &&
                Use(1, 10002) == BagResult.AtCap && bag.Model[1].Count == 1, "Restore mana");
            bag.TryAdd(20001, 1);
            bag.TryAdd(20002, 1);
            bag.TryAdd(20003, 1);
            Require(Use(2, 20001) == BagResult.Success && bag.EquippedItem(0).ItemId == 20001 &&
                stats.Current.BaseAttack == initial.BaseAttack + config.Bonuses(20001)[0].Flat, "Equip");
            Require(Use(4, 20003) == BagResult.Success && hp == initial.MaxHp &&
                stats.Current.MaxHp > initial.MaxHp, "Armor and weapon coexist");
            hp = stats.Current.MaxHp;
            bag.TryAdd(20001, bag.Model.Capacity - bag.Model.Used);
            Require(Use(3, 20002) == BagResult.Success && bag.Model[3].ItemId == 20001 &&
                stats.Current.BaseAttack == initial.BaseAttack + config.Bonuses(20002)[0].Flat,
                "Swap at capacity without stacking bonuses");
            Require(bag.Apply(BagAction.Unequip, 2, 20003, stats, ref hp, ref mp, bag.EquippedItem(2).InstanceId) == BagResult.Full &&
                bag.EquippedItem(2).ItemId == 20003 && stats.Current.MaxHp == hp, "Full bag keeps gear");
            for (int i = 0; i < bag.Model.Capacity && bag.Model.Used > bag.Model.Capacity - 2; i++)
                if (bag.Model[i].ItemId == 20001)
                    Require(bag.TryDiscard(i, 20001, 1, bag.Model[i].InstanceId), "Release exact instance");
            Require(bag.Apply(BagAction.Unequip, 2, 20003, stats, ref hp, ref mp, bag.EquippedItem(2).InstanceId) == BagResult.Success &&
                stats.Current.MaxHp == initial.MaxHp && hp == initial.MaxHp, "Unequip clamps health");
            Require(bag.Apply(BagAction.Unequip, 0, 20002, stats, ref hp, ref mp, bag.EquippedItem(0).InstanceId) == BagResult.Success &&
                stats.Current.BaseAttack == initial.BaseAttack, "Unequip restores baseline");
        }

        private static void CheckEquipment(IConfigService config)
        {
            var bag = new InventoryService(config);
            var stats = new CharacterAttributes(config.Tables.TbCharacter.Get(1), config.Tables.TbSkillLevel);
            int hp = 1, mp = 0;
            BagResult Use(int index, int id) => bag.Apply(BagAction.Use, index, id, stats, ref hp, ref mp, bag.Model[index].InstanceId);
            var gear = config.Tables.TbEquipment.Get(20004);
            Require(InventoryService.CheckRequirements(gear, gear.MinLevel, "其他职业") == BagResult.WrongJob,
                "Reject wrong job");
            bag.TryAdd(20001, 1);
            bag.TryAdd(20004, 1);
            Require(Use(0, 20001) == BagResult.Success, "Equip starter weapon");
            var previous = stats.Current;
            Require(Use(1, 20004) == BagResult.LevelTooLow && stats.Current.Revision == previous.Revision &&
                bag.EquippedItem(0).ItemId == 20001 && bag.Model[1].ItemId == 20004, "Failed swap preserves equipment");
            stats.SetLevel(gear.MinLevel);
            var baseline = new CharacterAttributes(config.Tables.TbCharacter.Get(1), config.Tables.TbSkillLevel);
            baseline.SetLevel(gear.MinLevel);
            var b = baseline.Current;
            Require(Use(1, 20004) == BagResult.Success && bag.Model[1].ItemId == 20001 &&
                stats.Current.BaseAttack == b.BaseAttack + 3 && stats.Current.CritPercent == b.CritPercent + 3 &&
                stats.Current.Strength == Math.Round((config.Tables.TbCharacter.Get(1).Strength *
                    ProgressionRules.GrowthFactor(gear.MinLevel) + 2) * 1.1, MidpointRounding.AwayFromZero),
                "All bonuses and basis points applied together");
            Require(Use(1, 20001) == BagResult.Success && stats.Current.Strength == b.Strength &&
                stats.Current.CritPercent == b.CritPercent && stats.Current.BaseAttack == b.BaseAttack + 1,
                "Swapping removes all previous bonuses");
        }

        private static void CheckInstances(IConfigService config)
        {
            const int sword = 20001;
            var bag = new InventoryService(config);
            var other = new InventoryService(config);
            var stats = new CharacterAttributes(config.Tables.TbCharacter.Get(1), config.Tables.TbSkillLevel);
            int hp = 1, mp = 0;
            BagResult Act(BagAction action, int slot, int instance) =>
                bag.Apply(action, slot, sword, stats, ref hp, ref mp, instance);

            Require(bag.TryAdd(sword, 2) && other.TryAdd(sword, 1), "Create copies");
            int a = bag.Model[0].InstanceId, b = bag.Model[1].InstanceId;
            int foreign = other.Model[0].InstanceId;
            Require(a > 0 && b > a && foreign != a && foreign != b, "Distinct ids across bags");
            Require(!bag.TryRemove(sword, 1) && !bag.TryDiscard(0, sword, 1) &&
                Act(BagAction.Use, 0, foreign) == BagResult.Stale, "Reject unqualified or foreign id");
            Require(Act(BagAction.Use, 0, a) == BagResult.Success &&
                Act(BagAction.Use, 1, b) == BagResult.Success &&
                bag.EquippedItem(0).InstanceId == b && bag.Model[1].InstanceId == a,
                "Exchange identical templates");
            int revision = stats.Current.Revision;
            Require(Act(BagAction.Unequip, 0, a) == BagResult.Stale &&
                Act(BagAction.Discard, 1, b) == BagResult.Stale &&
                stats.Current.Revision == revision, "Reject stale requests after swap");
            Require(Act(BagAction.Unequip, 0, b) == BagResult.Success && bag.Model[0].InstanceId == b,
                "Unequip keeps identity");
            bag.Sort();
            bag.Sort();
            Require(bag.Model.Used == 2 && bag.Model[0].InstanceId == a && bag.Model[1].InstanceId == b,
                "Sorting cannot merge or recreate equipment");
            Require(Act(BagAction.Discard, 0, b) == BagResult.Stale &&
                Act(BagAction.Discard, 0, a) == BagResult.Success && bag.Model[1].InstanceId == b,
                "Discard only selected copy");
            bag.TryAdd(sword, 1);
            Require(bag.Model[0].InstanceId != a && bag.Model[0].InstanceId != b, "Never recycle an id");
            foreach (var value in new[] { default(ItemStack), bag.Model[0], new ItemStack(10001, int.MaxValue) })
            {
                var copy = ItemStack.Unpack(value.Pack());
                Require(copy.ItemId == value.ItemId && copy.InstanceId == value.InstanceId &&
                    copy.Count == value.Count, "Network slot round trip");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}

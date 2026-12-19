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

using Game.Gameplay.Player;
using Game.Gameplay.Buffs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Core.Config;
using Game.Gameplay.Combat;
using Game.Gameplay.Attributes;
#if UNITY_EDITOR
using Game.Foundation;
using UnityEditor;
using UnityEditor.AddressableAssets;
#endif

namespace Game.Editor
{
    public static class ConfigServiceChecks
    {
        private const string Folder = "Assets/_Project/Content/Data/Binary";
#if UNITY_EDITOR
        [MenuItem("Tools/Project/Validate Config Tables")]
        private static async void Validate()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            Require(settings != null, "Missing Addressables settings.");
            foreach (var path in Directory.GetFiles(Folder, "*.bytes"))
            {
                var guid = AssetDatabase.AssetPathToGUID(path.Replace('\\', '/'));
                var entry = settings.FindAssetEntry(guid);
                Require(entry != null && entry.labels.Contains("GameConfig") &&
                    entry.address == "Config/" + Path.GetFileName(path), $"Check Addressables entry: {path}");
            }
            await RunAsync();
            Log.Info("[Config] Binary, lookup, failure and retry checks passed.");
        }
#endif
        internal static Dictionary<string, byte[]> ReadTables()
        {
            var files = new Dictionary<string, byte[]>();
            foreach (var path in Directory.GetFiles(Folder, "*.bytes"))
                files.Add(Path.GetFileNameWithoutExtension(path), File.ReadAllBytes(path));

            return files;
        }

        private sealed class Fighter : ICombatant
        {
            public int Hp => 100;
            public int Defense { get; set; }
            public int CritPercent { get; set; }
            public int CritDamagePercent { get; set; }
            public event Action<ICombatant> Defeated { add { } remove { } }
        }

        private static void CheckSkillLevels(ConfigService config)
        {
            var tables = config.Tables;
            foreach (var row in tables.TbSkillLevel.DataList)
            {
                var skill = row.SkillId_Ref;
                var current = SkillRank.Resolve(tables.TbSkillLevel, skill, row.RequiredLevel);
                Require(current.Rank == row.Rank && current.ManaCost == row.ManaCost &&
                    current.CooldownTicks == skill.CooldownTicks - row.ReductionTicks &&
                    current.MultiplierPercent == skill.MultiplierPercent + row.BonusPercent,
                    $"Skill {skill.Id} rank {row.Rank}");
                if (row.RequiredLevel > 1)
                    Require(SkillRank.Resolve(tables.TbSkillLevel, skill, row.RequiredLevel - 1).Rank == row.Rank - 1,
                        "Early unlock");
            }
            foreach (var profile in tables.TbCharacter.DataList)
            {
                var attributes = new CharacterAttributes(profile, tables.TbSkillLevel);
                foreach (var row in tables.TbSkillLevel.DataList)
                {
                    if (row.SkillId != profile.SkillId && row.SkillId != profile.SlamId) continue;
                    if (row.RequiredLevel < profile.Level) continue;
                    attributes.SetLevel(row.RequiredLevel);
                    var final = attributes.Current;
                    var active = profile.SkillId == row.SkillId;
                    var rank = active ? final.ActiveRank : final.SlamRank;
                    var skill = row.SkillId_Ref;
                    var power = DamageRules.BeforeDefense(skill.DamageType, rank.MultiplierPercent,
                        skill.AttributeScale, final.BaseAttack, final.Strength, final.Intelligence);
                    Require(rank.Rank == row.Rank && (active ? final.SkillPower : final.SlamPower) == (float)power,
                        "Skill panel and damage source");
                }
            }

            var test = new SkillRank { Rank = 1, ManaCost = 10 };
            Require(!test.TrySpend(9, out int mp) && mp == 9 && test.TrySpend(10, out mp) && mp == 0,
                "Mana boundary");
            var request = PlayerStateMachine.SelectRequest(false, true, true, test.AvailableIn(9, 0));
            Require(request == PlayerCombatAction.BasicAttack, "Fallback when out of mana");
            var buffered = PlayerStateMachine.StepAction(PlayerCombatAction.None, 0, 0, PlayerCombatAction.None,
                0, PlayerCombatAction.Skill, test.AvailableIn(10, 2));
            Require(!buffered.Started && buffered.Buffered == PlayerCombatAction.Skill, "Wait for cooldown");
            var started = PlayerStateMachine.StepAction(PlayerCombatAction.None, 0, 0, buffered.Buffered,
                1, PlayerCombatAction.None, test.AvailableIn(10, 0));
            Require(started.Started && started.Buffered == PlayerCombatAction.None, "Consume buffer once");
            var attacker = new Fighter { CritPercent = 100, CritDamagePercent = 150 };
            var snapshot = new AttackSnapshot(attacker, 100);
            attacker.CritPercent = 0;
            Require(CombatHit.Damage(snapshot, new Fighter(), 100, 0) == 150, "Capture cast critical stats");
        }

        private static void CheckBuffs(ConfigService config)
        {
            var stats = new CharacterAttributes(config.Tables.TbCharacter.Get(1), config.Tables.TbSkillLevel);
            stats.Replace(ModifierSource.Equipment, 0, new StatModifier(Stat.BaseAttack, 5));
            var equipped = stats.Current;
            var boost = BuffRules.Modifiers(BuffSlot.AttackUp, 2000);
            stats.Replace(ModifierSource.Buff, 0, boost);
            int increased = stats.Current.BaseAttack;
            stats.Replace(ModifierSource.Buff, 0, boost);
            Require(increased > equipped.BaseAttack && stats.Current.BaseAttack == increased, "Buff stacking");
            stats.Replace(ModifierSource.Buff, 2, BuffRules.Modifiers(BuffSlot.Slow, 2000));
            Require(stats.Current.WalkSpeed < equipped.WalkSpeed && stats.Current.SprintSpeed < equipped.SprintSpeed &&
                stats.Current.DodgeSpeed == equipped.DodgeSpeed, "Slow affects movement only");
            stats.Remove(ModifierSource.Buff, 0);
            stats.Remove(ModifierSource.Buff, 2);
            Require(stats.Current.BaseAttack == equipped.BaseAttack && stats.Current.WalkSpeed == equipped.WalkSpeed,
                "Equipment retained after expiry");

            Require(BuffRules.Pulse(99, 100, 3, BuffSlot.Regen) == 100 &&
                BuffRules.Pulse(0, 100, 3, BuffSlot.Regen) == 0 &&
                BuffRules.Pulse(1, 100, 2, BuffSlot.Poison) == 0, "Pulse boundaries");
            Require(BuffRules.NextPulse(45, 60, true, 60) == 60 &&
                BuffRules.NextPulse(45, 60, false, 60) == 105, "Refresh keeps pulse cadence");
            Require(!BuffRules.Expired(int.MaxValue, int.MinValue) &&
                BuffRules.Expired(int.MinValue, int.MinValue), "Tick wrap");
            foreach (var row in config.Tables.TbBuff.DataList)
            {
                var slot = BuffRules.Slot(row.Kind);
                if (row.IntervalTicks == 0) continue;
                int hp = 50;
                int next = row.IntervalTicks;
                int pulses = 0;
                for (int tick = 0; tick <= row.DurationTicks + 1; tick++)
                {
                    if (!BuffRules.Due(tick, row.DurationTicks, next, row.IntervalTicks)) continue;
                    hp = BuffRules.Pulse(hp, 100, row.Amount, slot);
                    next += row.IntervalTicks;
                    pulses++;
                }
                Require(pulses == row.DurationTicks / row.IntervalTicks &&
                    (slot == BuffSlot.Regen ? hp > 50 : hp < 50), $"Periodic buff {row.Id}");
            }
        }

        private static void CheckCombatHits()
        {
            var attacker = new Fighter { CritPercent = 25, CritDamagePercent = 150 };
            var target = new Fighter { Defense = 100 };
            Require(CombatHit.Damage(attacker, target, 100, 100, 24) == 75, "Critical hit");
            Require(CombatHit.Damage(attacker, target, 100, 100, 25) == 50, "Critical threshold");
            Require(CombatHit.Damage(target, attacker, 100, 100, 0) == 100, "Reverse hit");
            Require(!CombatHit.TryApply(100, 0, out int hp) && hp == 100, "Zero damage");
            Require(CombatHit.TryApply(hp, 75, out hp) && hp == 25, "Nonlethal hit");
            Require(CombatHit.TryApply(hp, 50, out hp) && hp == 0, "Overkill");
            Require(!CombatHit.TryApply(hp, 50, out hp) && hp == 0, "Duplicate kill");
            Require(CombatHit.TryApply(100, 100, out hp) && hp == 0, "Kill after respawn");
        }

        public static void CheckFemaleSkills(int profileId)
        {
            var config = new ConfigService(() => Task.FromResult(ReadTables()));
            config.InitializeAsync().GetAwaiter().GetResult();
            var profile = config.Tables.TbCharacter.Get(profileId);
            var slash = profile.SkillId_Ref;
            var slam = profile.SlamId_Ref;
            Require(profile.SlamId != 0 && slam.MultiplierPercent > slash.MultiplierPercent &&
                slam.Radius > slash.Radius, $"Check slash and slam for character {profileId}");
        }

        public static async Task RunAsync()
        {
            CheckCombatHits();
            var files = ReadTables();
            int calls = 0;
            var source = new TaskCompletionSource<Dictionary<string, byte[]>>();
            var config = new ConfigService(() => { calls++; return source.Task; });
            var first = config.InitializeAsync();
            Require(!config.IsReady && first == config.InitializeAsync(), "Concurrent initialization");
            source.SetResult(files);
            await first;
            await config.InitializeAsync();
            Require(config.IsReady && calls == 1, "Cache");
            CheckSkillLevels(config);
            CheckBuffs(config);
            var character = config.Tables.TbCharacter.Get(1);
            Require(character.Level > 0 && character.MaxMp >= 0 && ProgressionRules.NextLevelExp(character.Level) > 0, "Default character");
            foreach (var profile in config.Tables.TbCharacter.DataList)
            {
                Require(profile.MaxHp > 0 && profile.WalkSpeed > 0 && profile.SprintSpeed >= profile.WalkSpeed,
                    $"Invalid health or movement for character {profile.Id}");
                var basic = profile.BasicId_Ref;
                int start = basic.WindupTicks;
                int end = start + basic.ActiveTicks;
                Require(basic.MultiplierPercent > 0 && basic.Radius > 0 &&
                    !CombatRules.InHitWindow(start - 1, start, basic.ActiveTicks) &&
                    CombatRules.InHitWindow(start, start, basic.ActiveTicks) &&
                    CombatRules.InHitWindow(end - 1, start, basic.ActiveTicks) &&
                    !CombatRules.InHitWindow(end, start, basic.ActiveTicks),
                    $"Invalid basic attack {basic.Id}");
                Require(profile.SlamId == 0
                    ? profile.SlamId_Ref.Kind == "None" && profile.SlamId_Ref.MultiplierPercent == 0
                    : profile.SlamId_Ref.LeapSpeed > 0 && profile.SlamId_Ref.FallSpeed > 0,
                    $"Invalid slam for character {profile.Id}");
            }
            foreach (var enemy in config.Tables.TbEnemy.DataList)
            {
                Require(enemy.Level > 0 && enemy.MaxHp > 0 && enemy.LeashRadius >= enemy.AggroRadius &&
                    enemy.ExpReward >= 0, $"Invalid monster profile {enemy.Id}");
                var skill = enemy.SkillId_Ref;
                Require(skill.Kind == "Enemy" && skill.DefenseK > 0 &&
                    DamageRules.BeforeDefense(skill, enemy.BaseAttack, enemy.Strength, enemy.Intelligence) > 0,
                    $"Invalid monster attack {enemy.Id}");
            }
            CheckAttributes(character, config.Tables.TbSkillLevel);
            Require(!config.TryGetItem(int.MinValue, out _), "Unknown ID");
            foreach (var row in config.Tables.TbItem.DataList)
                Require(config.TryGetItem(row.Id, out var result) && ReferenceEquals(row, result), "Item lookup");

            const string key = "inventoryconfig_tbitem";
            var invalid = new Dictionary<string, byte[]>(files);
            invalid.Remove(key);
            var retry = new ConfigService(() => Task.FromResult(invalid));
            await ExpectFailure(retry);
            invalid[key] = new byte[] { 1 };
            await ExpectFailure(retry);
            invalid[key] = files[key];
            await retry.InitializeAsync();
            Require(retry.IsReady, "Retry");
        }

        private static void CheckAttributes(MapleConfig.CharacterConfig.Character profile, MapleConfig.CombatConfig.TbSkillLevel levels)
        {
            var attributes = new CharacterAttributes(profile, levels);
            var initial = attributes.Current;
            Require(initial.ReviveHp == (initial.MaxHp + 1L) / 2 &&
                new FinalStats { MaxHp = 1 }.ReviveHp == 1 &&
                new FinalStats { MaxHp = 151 }.ReviveHp == 76, "Revive should restore half of current max HP");
            Require(initial.ProfileId == profile.Id && initial.MaxHp == profile.MaxHp && initial.Attack == DamageRules.Resolve(DamageRules.BeforeDefense(profile.BasicId_Ref,
                initial.BaseAttack, initial.Strength, initial.Intelligence), 0, 100, 0) && initial.WalkSpeed == profile.WalkSpeed,
                "Base stats must preserve configured values");

            Require(ProgressionRules.GrowthFactor(20) == 2 &&
                Math.Abs((ProgressionRules.GrowthFactor(41) - ProgressionRules.GrowthFactor(40)) * 13500 - 1350) < 0.001,
                "Growth milestones");
            Require(ProgressionRules.NextLevelExp(1) == 100 && ProgressionRules.NextLevelExp(70) == 1421086 &&
                ProgressionRules.NextLevelExp(71) == 1526604, "Experience curve");
            var gain = ProgressionRules.Grant(1, 90, 10 + 158 + 7);
            Require(gain.Level == 3 && gain.Experience == 7, "Experience carry");
            Require(DamageRules.BeforeDefense("Physical", 150, 2, 10, 20, 50) == 75 &&
                DamageRules.BeforeDefense("Magic", 150, 2, 10, 20, 50) == 165, "Primary stat selection");
            double reduced = DamageRules.AfterDefense(200, 100, 100);
            Require(reduced == 100 && DamageRules.Resolve(reduced, 25, 150, 24) == 150 &&
                DamageRules.Resolve(reduced, 25, 150, 25) == 100 &&
                DamageRules.Expected(reduced, 25, 150) == 112.5, "Damage and critical chance");
            var growth = new StatModifier(Stat.MaxHp, 3);
            attributes.SetLevel(profile.Level + 2, growth);
            attributes.SetLevel(profile.Level + 2, growth);
            double grown = profile.MaxHp * ProgressionRules.GrowthFactor(profile.Level + 2);
            Require(attributes.Current.MaxHp == Math.Round(grown + 6, MidpointRounding.AwayFromZero), "Growth accumulated twice");
            int grownAttack = attributes.Current.Attack;
            var gear = new[] { new StatModifier(Stat.MaxHp, 4, 1000) };
            attributes.Replace(ModifierSource.Equipment, 7, gear);
            attributes.Replace(ModifierSource.Equipment, 7, gear);
            gear[0] = default;
            attributes.Replace(ModifierSource.Buff, 7, new StatModifier(Stat.MaxHp, 0, 1500),
                new StatModifier(Stat.CritPercent, 120), new StatModifier(Stat.Attack, 5));
            var boosted = attributes.Current;
            Require(boosted.MaxHp == Math.Round((grown + 10) * 1.25, MidpointRounding.AwayFromZero)
                && boosted.CritPercent == 100 && boosted.Attack == grownAttack + 5, "Modifier stacking");
            Require(boosted.ClampHp(0) == 0 && boosted.ClampHp(initial.MaxHp) == initial.MaxHp,
                "Cap changes must not heal or revive");
            Require(attributes.Remove(ModifierSource.Buff, 7) && !attributes.Remove(ModifierSource.Buff, 7)
                && attributes.Current.Attack == grownAttack, "Buff removal");
            attributes.Remove(ModifierSource.Equipment, 7);
            attributes.SetLevel(profile.Level);
            Require(attributes.Current.MaxHp == initial.MaxHp && initial.ClampHp(boosted.MaxHp) == initial.MaxHp,
                "Removing modifiers must restore the baseline");
            attributes.Replace(ModifierSource.Buff, 1, new StatModifier(Stat.MaxHp, 0, -20000),
                new StatModifier(Stat.MaxMp, 0, -10000));
            Require(attributes.Current.MaxHp == 1 && attributes.Current.ClampMp(10) == 0, "Lower bounds");
        }

        private static async Task ExpectFailure(ConfigService config)
        {
            try
            {
                await config.InitializeAsync();
            }
            catch (InvalidDataException)
            {
                Require(!config.IsReady, "Partial publication");
                return;
            }
            throw new InvalidOperationException("Invalid table accepted.");
        }

        private static void Require(bool valid, string message)
        {
            if (!valid)
                throw new InvalidOperationException(message);
        }
    }
}

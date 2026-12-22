using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Attributes;
using Game.Gameplay.Combat;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Inventory;
using Game.UI;

namespace Game.Editor
{
    public static class RedDotChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Project/Validate Red Dots")]
        private static void Validate()
        {
            Run();
            UnityEngine.Debug.Log("红点聚合、批量更新、图鉴和背包测试通过");
        }
#endif
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void Run()
        {
            var dots = new RedDotService();
            var root = dots.Register(RedDotKeys.Root);
            int toggles = 0, counts = 0;
            root.Changed += _ => toggles++;
            root.CountChanged += _ => counts++;
            using (dots.Batch())
            {
                dots.SetCount("Root/Test/A", 3, "first");
                using (dots.Batch()) dots.SetCount("Root/Test/B", 5, "second");
                Check(counts == 0, "early notification");
            }
            Check(root.Count == 8 && counts == 1 && toggles == 1, "batch");
            dots.SetCount("Root/Test/A", 1, "delta");
            dots.SetCount("Root/Test/A", 1, "duplicate");
            Check(root.Count == 6 && counts == 2 && toggles == 1, "delta");
            dots.Remove("Root/Test");
            Check(!root.Visible && toggles == 2 && counts == 3 && dots.Find("Root/Test/A") == null, "remove");

            var progress = new BestiaryProgress(id => id == 1001 ? 2 : 0, (_, __) => { });
            using var book = new BestiaryRedDotProvider(dots, progress);
            Check(dots.GetCount(RedDotKeys.Monsters) == 1, "restore unread");
            progress.MarkViewed(1001, Discovery.Seen);
            Check(root.Visible, "stale preview");
            progress.MarkViewed(1001, Discovery.Defeated);
            Check(!root.Visible, "viewed");

            var bytes = Directory.GetFiles("Assets/_Project/Content/Data/Binary", "*.bytes")
                .ToDictionary(f => Path.GetFileNameWithoutExtension(f), File.ReadAllBytes);
            var config = new ConfigService(() => Task.FromResult(bytes));
            config.InitializeAsync().GetAwaiter().GetResult();
            var bag = new InventoryService(config);
            var stats = new CharacterStats(config.Tables.TbCharacter);
            using (var provider = new SessionRedDotProvider(dots, config, stats, new QuestSnapshot(), bag))
            {
                bag.TryAdd(10001, 3);
                Check(!root.Visible, "initial snapshot");
                bag.TryAdd(10001, 1);
                bag.TryAdd(20001, 2);
                Check(root.Count == 3 && dots.GetCount(RedDotKeys.Category(1)) == 2, "distinct equipment");
                bag.Sort();
                Check(root.Count == 3, "sort");
                provider.ViewItem(bag.Model[0]);
                Check(root.Count == 2, "single item");
                bag.TryRemove(10001, 4);
                Check(root.Count == 1, "remove stack");
                bag.TryAdd(10001, 1);
                Check(root.Count == 2, "new stack");
            }
            Check(!root.Visible, "session cleanup");
        }
    }
}

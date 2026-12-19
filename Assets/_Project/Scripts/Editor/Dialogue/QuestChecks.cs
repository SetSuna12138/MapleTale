using System;
using Game.UI;
using UnityEngine;
using Game.Gameplay.Dialogue;

namespace Game.Editor.Dialogues
{
    internal static class QuestChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Project/Validate Quest Rules")]
        private static void Validate()
        {
            Run();
            UnityEngine.Debug.Log("任务阶段、重复领奖与任务隔离检查通过");
        }
#endif
        internal static void Run()
        {
            if (QuestRules.Target(QuestStage.Available, 1, 2, 3) != 1 ||
                QuestRules.Target(QuestStage.Active, 1, 2, 3) != 2 ||
                QuestRules.Target(QuestStage.Submitted, 1, 2, 3) != 3 ||
                QuestRules.Target(QuestStage.Rewarded, 1, 2, 3) != 0)
                throw new InvalidOperationException("Quest target mismatch");

            var bounds = new Vector2(100, 50);
            var far = new Vector2(-50, 100);
            if (!MinimapRegion.ProjectQuest(far, bounds, true, out var edge) ||
                edge.x != -25 || edge.y != 50 ||
                MinimapRegion.ProjectQuest(far, bounds, false, out _) ||
                !MinimapRegion.ProjectQuest(edge, bounds, false, out var near) ||
                near.x != edge.x || near.y != edge.y)
                throw new InvalidOperationException("Quest projection mismatch");

            if (QuestRules.Credit(QuestStage.Available, 0, 3, 3) != 0 ||
                QuestRules.Credit(QuestStage.Active, 0, 1, 3) != 1 ||
                QuestRules.Credit(QuestStage.Active, 2, 3, 3) != 3 ||
                QuestRules.Credit(QuestStage.Submitted, 1, 1, 3) != 1 ||
                QuestRules.Credit(QuestStage.Active, 1, -1, 3) != 1 ||
                !QuestRules.InArea(3, 4, 5) || QuestRules.InArea(3, 4, 4.99f))
                throw new InvalidOperationException("Quest objective mismatch");

            if (!QuestRules.Unlocked(0, 0) || QuestRules.Unlocked(0, 1) ||
                QuestRules.Unlocked(1, 1) || QuestRules.Unlocked(2, 1) ||
                !QuestRules.Unlocked(3, 1) || QuestRules.Unlocked(3, 33))
                throw new InvalidOperationException("Quest prerequisite mismatch");

            ulong state = 0;
            void Step(int id, string action, bool expected)
            {
                ulong before = state;
                if (QuestRules.TryAdvance(before, id, action, out state) != expected ||
                    (!expected && before != state))
                    throw new InvalidOperationException($"Unexpected {action} for quest {id}");
            }

            Step(0, "AcceptQuest", false);
            Step(33, "AcceptQuest", false);
            for (int id = 1; id <= 32; id++)
            {
                Step(id, "SubmitQuest", false);
                Step(id, "AcceptQuest", true);
                Step(id, "AcceptQuest", false);
                Step(id, "ClaimQuest", false);
                Step(id, "SubmitQuest", true);
                Step(id, "ClaimQuest", true);
                Step(id, "ClaimQuest", false);
                for (int other = 1; other <= 32; other++)
                    if (!QuestRules.Matches(other <= id ? "Rewarded" : "Available", QuestRules.Read(state, other)))
                        throw new InvalidOperationException($"Quest {id} changed state of {other}");
            }
        }
    }
}

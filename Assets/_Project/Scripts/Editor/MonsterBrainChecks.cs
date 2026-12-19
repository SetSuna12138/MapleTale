using System;
using Game.Gameplay.Combat;

namespace Game.Editor
{
    public static class MonsterBrainChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Project/Validate Monster AI")]
        private static void Validate()
        {
            Run();
            UnityEngine.Debug.Log("Monster AI checks passed.");
        }
#endif
        public static void Run()
        {
            Check(SpawnRules.Sample(1, 2) == 0.5 && SpawnRules.Sample(2, 2) == 0.25, "zone sequence");
            for (int i = 1; i <= 512; i++)
            {
                double u = SpawnRules.Sample(i, 2), v = SpawnRules.Sample(i, 3);
                Check(u > 0 && u < 1 && v > 0 && v < 1, "spawn bounds");
            }
            Check(SpawnRules.Separated(49, 5, 7) && !SpawnRules.Separated(48, 7, 5), "mixed spacing");
            var brain = new MonsterBrain(2, 30, 120, 3);
            brain.Tick(false, false, true);
            Check(brain.State == MonsterState.Idle, "idle");
            brain.Tick(false, false, true);
            Check(brain.State == MonsterState.Patrol, "patrol");
            brain.PatrolComplete();
            Check(brain.State == MonsterState.Idle, "wait after waypoint");
            brain.Tick(true, false, true);
            Check(brain.State == MonsterState.Chase, "chase");
            for (int tick = 0; tick <= 270; tick++)
            {
                brain.Tick(true, true, true);
                if (tick == 0) Check(brain.State == MonsterState.Attack && brain.Remaining == 30, "windup");
                Check(brain.Strike == (tick == 30 || tick == 150 || tick == 270), "strike interval");
            }

            brain.Reset();
            for (int i = 0; i < 30; i++) brain.Tick(true, true, true);
            brain.Tick(true, false, true);
            Check(!brain.Strike && brain.State == MonsterState.Chase, "miss after moving away");
            brain.Tick(true, true, true);
            Check(brain.State == MonsterState.Chase, "miss consumes cooldown");

            brain.Reset();
            brain.Tick(true, true, true);
            brain.Tick(false, false, true);
            Check(!brain.Strike && brain.State == MonsterState.Return, "cancel on target loss");
            brain.Tick(true, true, true);
            Check(brain.State == MonsterState.Return, "ignore aggro while returning");

            brain.Reset();
            brain.Tick(true, true, true);
            brain.Die();
            for (int i = 1; i <= 3; i++)
            {
                brain.Tick(true, true, true);
                Check(!brain.Strike && brain.State == (i == 3 ? MonsterState.Respawn : MonsterState.Dead),
                    "death cancels attacks and delays respawn");
            }
            brain.Tick(true, true, true);
            Check(brain.State == MonsterState.Respawn, "wait for clear spawn");
            brain.Reset();
            Check(brain.State == MonsterState.Idle && !brain.Strike, "retry clears state");

            brain = new MonsterBrain(1, 1, 6, 0);
            for (int i = 0; i < 10; i++) brain.Tick(false, false, false);
            Check(brain.State == MonsterState.Idle, "zero patrol radius");
            brain.Die();
            for (int i = 0; i < 100; i++) brain.Tick(true, true, true);
            Check(brain.State == MonsterState.Dead, "respawn disabled");
        }

        private static void Check(bool passed, string reason)
        {
            if (!passed) throw new InvalidOperationException("Monster AI failed: " + reason);
        }
    }
}

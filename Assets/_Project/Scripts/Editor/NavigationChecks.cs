using System;
using Game.World;

namespace Game.Editor
{
    internal static class NavigationChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Project/Validate Navigation")]
        private static void Validate()
        {
            Run();
            ValidateRoutes();
            UnityEngine.Debug.Log("寻路规则检查通过");
        }
        [UnityEditor.MenuItem("Tools/Project/Check Loaded Quest Paths")]
        private static void CheckLoadedPaths()
        {
            if (!UnityEngine.Application.isPlaying)
                throw new InvalidOperationException("请在进入房间且导航构建完成后检查。");
            var hub = new UnityEngine.Vector3(-4, 0, 4);
            var patrol = new UnityEngine.Vector3(3, .04f, 118);
            CheckPath(hub, new UnityEngine.Vector3(11, 0, -5), "村长到杂货商");
            CheckPath(hub, patrol, "村长到森林巡逻员");
            var route = UnityEditor.AssetDatabase.LoadAssetAtPath<ForestCellSeam>(
                "Assets/_Project/Content/Config/ForestRoute.asset");
            var courier = new UnityEngine.Vector3(1.5f, 31.12f, 341);
            WorldRoutePlanner.NextLeg(route, 0, courier, out var gate);
            if (!UnityEngine.Physics.Raycast(gate + UnityEngine.Vector3.up * 8, UnityEngine.Vector3.down,
                    out var hit, 20f, WorldRoutePlanner.GroundMask, UnityEngine.QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("桥头缺少地面");
            CheckPath(patrol, hit.point, "山谷到桥头");
            if (UnityEngine.SceneManagement.SceneManager.GetSceneByPath(route.ScenePath(1)).isLoaded)
            {
                CheckPath(patrol, courier, "跨桥送信");
                CheckPath(courier, hub, "森林返回主城");
            }
            else UnityEngine.Debug.Log("Forest_01 尚未加载，跳过跨桥往返检查。");
        }

        private static void CheckPath(UnityEngine.Vector3 start, UnityEngine.Vector3 end, string label)
        {
            var result = new NavigationResult();
            var scheduler = new NavigationScheduler();
            scheduler.Submit(new NavigationRequest(UnityEngine.Physics.defaultPhysicsScene, start, end,
                UnityEngine.Vector3.one, WorldRoutePlanner.GroundMask, 1.6f), result, 1);
            scheduler.Tick(true, 1);
            if (result.Status != RouteStatus.Found || result.IsGrid)
                throw new InvalidOperationException(label + "未找到完整 NavMesh 路线，请检查烘焙和接缝。");
            UnityEngine.Debug.Log($"{label}通过，共 {result.Count} 个路径点");
        }

        private static void ValidateRoutes()
        {
            var route = UnityEditor.AssetDatabase.LoadAssetAtPath<ForestCellSeam>(
                "Assets/_Project/Content/Config/ForestRoute.asset");
            if (!route || !route.IsValid) throw new InvalidOperationException("Missing forest route");
            var courier = new UnityEngine.Vector3(1.5f, 31.12f, 341);
            if (!WorldRoutePlanner.NextLeg(route, 0, courier, out var gate) ||
                gate.z <= route.PrefetchZ(1) || gate.z >= route.HoldZ(1) ||
                WorldRoutePlanner.NextLeg(route, 1, courier, out var finish) || finish != courier ||
                WorldRoutePlanner.NextLeg(route, 1, UnityEngine.Vector3.zero, out var home) ||
                home != UnityEngine.Vector3.zero)
                throw new InvalidOperationException("Forest route mismatch");

            var scheduler = new NavigationScheduler();
            var results = new NavigationResult[6];
            var request = new NavigationRequest(UnityEngine.Physics.defaultPhysicsScene, home, courier,
                UnityEngine.Vector3.one, 1, 1, gridOnly: true);
            for (int i = 0; i < results.Length; i++)
            {
                results[i] = new NavigationResult();
                scheduler.Submit(request, results[i], 1);
            }
            scheduler.Submit(request, results[0], 1);
            results[1].Cancel();
            scheduler.Tick(false, 1);
            if (results[0].Status != RouteStatus.LimitReached || results[1].Status != RouteStatus.Idle ||
                results[3].Status != RouteStatus.LimitReached || results[4].Status != RouteStatus.Searching)
                throw new InvalidOperationException("Scheduler limits or cancellation mismatch");
            scheduler.Tick(false, 2);
            if (results[4].Status != RouteStatus.Idle || results[5].Status != RouteStatus.Idle)
                throw new InvalidOperationException("Stale cell route");
        }
#endif
        private static bool Wall(int px, int pz, int x, int z, float y, out float height)
        {
            height = y;
            return x != 1 || z == 2;
        }

        private static bool Barrier(int px, int pz, int x, int z, float y, out float height)
        {
            height = y;
            return x < 3;
        }

        private static bool Closed(int px, int pz, int x, int z, float y, out float height)
        {
            height = y;
            return false;
        }

        internal static void Run()
        {
            var search = new GridSearch(5);
            search.Begin(3, 0, 0, 7);
            if (search.Advance(1, Wall) != RouteStatus.Searching ||
                search.Advance(121, Wall) != RouteStatus.Found || search.Length != 7)
                throw new InvalidOperationException("Detour or search budget mismatch");
            int a = 0, b = 0;
            for (int i = 0; i < search.Length; i++)
            {
                search.Point(i, out int x, out int z, out float height);
                if (Math.Abs(x - a) + Math.Abs(z - b) != 1 || (x == 1 && z != 2) || height != 7)
                    throw new InvalidOperationException("Invalid route segment");
                a = x;
                b = z;
            }
            if (a != 3 || b != 0) throw new InvalidOperationException("Wrong endpoint");
            search.Begin(1, 0, 0, 0);
            if (search.Advance(1, Closed) != RouteStatus.Unreachable || search.Length != 0)
                throw new InvalidOperationException("Stale path");
            search.Begin(10, 2, 0, 0);
            if (search.Advance(121, Wall) != RouteStatus.LimitReached)
                throw new InvalidOperationException("Search limit mismatch");
            search.Begin(1, 0, 0, 0);
            if (search.Advance(121, Wall) == RouteStatus.Found || search.TryFinishNearest())
                throw new InvalidOperationException("Adjacent blocked point must not move away");
            search.Begin(4, 0, 0, 0);
            if (search.Advance(121, Barrier) == RouteStatus.Found || !search.TryFinishNearest())
                throw new InvalidOperationException("Missing reachable endpoint");
            search.Point(search.Length - 1, out int lastX, out int lastZ, out _);
            if (lastX != 2 || lastZ != 0) throw new InvalidOperationException("Wrong stopping point");
            search.Begin(-3, 0, 1, 0);
            if (search.Advance(10, Wall) != RouteStatus.Found || search.Length != 2)
                throw new InvalidOperationException("Arrival radius mismatch");
        }
    }
}

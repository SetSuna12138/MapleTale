using System.Collections.Generic;
using System.Linq;
using Fusion;
using Game.Bootstrap;
using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using Game.Network;
using Game.World;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Log = Game.Foundation.Log;

namespace Game.Editor
{
    public static class ProjectAssetValidator
    {
        private const string BootstrapPath = "Assets/_Project/Scenes/BootstrapEntry.unity";
        private const string PrefabFolder = "Assets/_Project/Content/Prefabs";
        private const string MenuPath = "Tools/Project/Validate Assets";

        [MenuItem(MenuPath, true)]
        private static bool CanValidate() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        private static void Run()
        {
            var issues = Validate();
            if (issues.Count == 0)
                Log.Info("[Project] 启动场景、路线、输入、网络预制体和 Addressables 检查通过。");
            else
                foreach (string issue in issues)
                    Log.Error($"[Project] {issue}");
        }

        public static List<string> Validate()
        {
            var issues = new List<string>();
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (paths.FirstOrDefault() != BootstrapPath)
                issues.Add($"场景列表第一个启用项应为 {BootstrapPath}。");

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapPath) == null)
                issues.Add($"找不到 {BootstrapPath}。");
            else
                CheckBootstrap(paths, issues);

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    issues.Add($"无法读取 {path}。");
                    continue;
                }

                foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                        issues.Add($"{path} 中的 {child.name} 有丢失的脚本。");
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader")
                            issues.Add($"{path} 中的 {renderer.name} 缺少材质或 Shader。");
            }

            return issues;
        }

        private static void CheckBootstrap(string[] paths, List<string> issues)
        {
            // Read the saved scene without changing the user's scene setup or saving pending edits.
            var scene = EditorSceneManager.OpenPreviewScene(BootstrapPath);
            try
            {
                var roots = scene.GetRootGameObjects();
                if (roots.SelectMany(root => root.GetComponentsInChildren<GameBootstrap>()).Count(b => b.isActiveAndEnabled) != 1)
                    issues.Add("Bootstrap 应启用一个 GameBootstrap。");
                if (roots.Any(root => root.GetComponentsInChildren<PlayerMotor>().Any(m => m.isActiveAndEnabled)))
                    issues.Add("Bootstrap 中的独立移动原型应保持停用，避免与网络玩家同时运行。");

                var menus = roots.SelectMany(root => root.GetComponentsInChildren<SessionMenu>())
                    .Where(menu => menu.isActiveAndEnabled).ToArray();
                if (menus.Length != 1)
                {
                    issues.Add("Bootstrap 应启用一个 SessionMenu。");
                    return;
                }

                using var menu = new SerializedObject(menus[0]);
                var route = menu.FindProperty("_route")?.objectReferenceValue as ForestCellSeam;
                var launcher = menu.FindProperty("_launcher")?.objectReferenceValue as SessionLauncher;
                if (route == null || !route.IsValid)
                    issues.Add("SessionMenu 的路线引用或配置无效，请检查 ForestAB.asset。");
                else
                    CheckRoute(paths, route, issues);

                if (launcher == null || launcher.gameObject.scene != scene || !launcher.enabled ||
                    !launcher.gameObject.activeInHierarchy)
                {
                    issues.Add("SessionMenu 需要引用当前场景内启用的 SessionLauncher。");
                    return;
                }

                using var session = new SerializedObject(launcher);
                var player = CheckSpawn<NetworkPlayerMotor>(session, "_playerPrefab", issues);
                var encounter = CheckSpawn<GrayboxEncounter>(session, "_targetPrefab", issues);
                CheckMonsterBar(encounter, issues);
                if (encounter != null && !encounter.TryGetComponent<Game.Gameplay.Loot.NetworkLoot>(out _))
                    issues.Add("Missing NetworkLoot on encounter prefab.");
                if (encounter != null && !encounter.TryGetComponent<NetworkMonster>(out _))
                    issues.Add("Missing NetworkMonster on encounter prefab.");
                var field = CheckSpawn<GrayboxEncounter>(session, "_fieldEncounterPrefab", issues);
                if (field != null)
                {
                    using var setup = new SerializedObject(field);
                    var mob = CheckSpawn<NetworkMonster>(setup, "_monsterPrefab", issues);
                    CheckMonsterBar(mob, issues);
                    if (mob != null && (!mob.TryGetComponent<Game.Gameplay.Loot.NetworkLoot>(out _) ||
                        mob.TryGetComponent<GrayboxEncounter>(out _)))
                        issues.Add("FieldMonster requires loot and must not own round state.");
                }
                CheckSpawn<CellStreamingState>(session, "_cellStatePrefab", issues);
                if (player != null)
                    CheckPlayer(player, issues);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static T CheckSpawn<T>(SerializedObject session, string field, List<string> issues)
            where T : NetworkBehaviour
        {
            var prefab = session.FindProperty(field)?.objectReferenceValue as NetworkObject;
            if (prefab && PrefabUtility.IsPartOfPrefabAsset(prefab) &&
                prefab.TryGetComponent<T>(out var behaviour) && behaviour.enabled)
                return behaviour;

            issues.Add($"{session.targetObject.name} 的 {field} 需要带有已启用 {typeof(T).Name} 的网络预制体。");
            return null;
        }

        private static void CheckMonsterBar(Component owner, List<string> issues)
        {
            if (owner == null) return;
            var bars = owner.GetComponentsInChildren<Game.UI.MonsterHealthBar>(true);
            if (bars.Length != 1 || !bars[0].enabled || !bars[0].TryGetComponent<Canvas>(out var canvas) ||
                canvas.renderMode != RenderMode.WorldSpace || !owner.TryGetComponent<BoxCollider>(out _))
            {
                issues.Add($"{owner.name} 需要一个世界空间怪物血条和用于定位的 BoxCollider。");
                return;
            }
            using var bar = new SerializedObject(bars[0]);
            if (bar.FindProperty("_name").objectReferenceValue == null ||
                bar.FindProperty("_fill").objectReferenceValue == null)
                issues.Add($"{owner.name} 缺少怪物名称或血量填充引用。");
        }

        private static void CheckPlayer(NetworkPlayerMotor motor, List<string> issues)
        {
            if (!motor.TryGetComponent<NetworkPlayerInventory>(out _) || !motor.TryGetComponent<NetworkPlayerHealth>(out _))
                issues.Add("Missing player inventory or health component.");
            if (motor.TryGetComponent<PlayerMotor>(out var localMotor) && localMotor.enabled)
                issues.Add("NetworkPlayer 同时启用了本地和网络移动组件。");
            if (!motor.TryGetComponent<PlayerInputReader>(out var reader))
            {
                issues.Add("NetworkPlayer 缺少 PlayerInputReader。");
                return;
            }

            using var input = new SerializedObject(reader);
            var actions = input.FindProperty("_action")?.objectReferenceValue as InputActionAsset;
            string mapName = input.FindProperty("_actionMapName")?.stringValue;
            var map = string.IsNullOrWhiteSpace(mapName) ? null : actions?.FindActionMap(mapName);
            if (map == null)
            {
                issues.Add($"PlayerInputReader 无法找到输入表或动作映射 {mapName}。");
                return;
            }

            foreach (string action in new[] { "Move", "Look", "Jump", "Sprint", "Attack", "Skill", "Dodge", "Interact" })
                if (map.FindAction(action) == null)
                    issues.Add($"{actions.name} 的 {map.name} 缺少 {action}。");
        }

        private static void CheckRoute(string[] paths, ForestCellSeam route, List<string> issues)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (!settings)
            {
                issues.Add("找不到 Addressables 设置。");
                return;
            }

            if (settings.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
                issues.Add("Addressables 应随 Player Build 构建。");
            for (int cell = 0; cell < route.CellCount; cell++)
                CheckEntry(settings, paths, route.ScenePath(cell), issues);
        }

        private static void CheckEntry(AddressableAssetSettings settings, string[] paths, string next,
            List<string> issues)
        {
            if (paths.Contains(next))
                issues.Add($"{next} 同时进入了场景列表和 Addressables 路线。");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(next) == null)
            {
                issues.Add($"找不到场景 {next}。");
                return;
            }

            var entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(next));
            if (entry == null || entry.address != next || !entry.labels.Contains("FusionScenes") ||
                entry.parentGroup == null || entry.parentGroup.Name != "Region_Forest")
                issues.Add($"{next} 应在 Region_Forest 中使用完整路径并带 FusionScenes 标签。");
        }
    }
}

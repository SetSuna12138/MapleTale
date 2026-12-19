using System.Collections.Generic;
using Game.Core;
using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    [CustomEditor(typeof(MapPoint))]
    public sealed class MapPointEditor : UnityEditor.Editor
    {
        [MenuItem("GameObject/MapleTale/Map Point", false, 10)]
        private static void Create(MenuCommand command)
        {
            var go = new GameObject("MapPoint");
            GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            if (go.transform.parent == null && SceneView.lastActiveSceneView != null)
                go.transform.position = SceneView.lastActiveSceneView.pivot;
            go.AddComponent<MapPoint>();
            Undo.RegisterCreatedObjectUndo(go, "Create Map Point");
            Selection.activeGameObject = go;
        }

        public override void OnInspectorGUI()
        {
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                DrawDefaultInspector();
                var point = (MapPoint)target;
                if (string.IsNullOrWhiteSpace(point.Id))
                    EditorGUILayout.HelpBox("请填写全局唯一 ID，例如 hub.market。", MessageType.Warning);
                if (GUILayout.Button("贴合下方地面"))
                {
                    var scene = point.gameObject.scene;
                    if (scene.isLoaded && scene.GetPhysicsScene().Raycast(point.Position + Vector3.up,
                            Vector3.down, out var hit, 256f, LayerMask.GetMask("World", "Default"),
                            QueryTriggerInteraction.Ignore) && hit.collider.gameObject.scene == scene)
                    {
                        Undo.RecordObject(point.transform, "Snap Map Point");
                        point.transform.position = hit.point;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(point.transform);
                    }
                    else
                        Debug.LogWarning("没有找到当前场景的地面。", point);
                }
                if (GUILayout.Button("检查已加载场景的点位")) ValidatePoints();
            }
        }

        [MenuItem("Tools/Project/Validate Map Points")]
        private static void ValidatePoints()
        {
            var ids = new Dictionary<string, MapPoint>();
            int errors = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var point in root.GetComponentsInChildren<MapPoint>(true))
                {
                    if (string.IsNullOrWhiteSpace(point.Id))
                        Debug.LogError($"缺少点位 ID：{scene.name}/{point.name}", point);
                    else if (!ids.TryAdd(point.Id, point))
                        Debug.LogError($"重复 ID {point.Id}，已由 {ids[point.Id].SceneName}/{ids[point.Id].name} 使用。", point);
                    else
                        continue;
                    errors++;
                }
            }
            Debug.Log($"MapPoint 检查完成，{ids.Count} 个有效 ID，{errors} 个错误。");
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawPoint(MapPoint point, GizmoType flags)
        {
            Vector3 p = point.Position;
            float size = Mathf.Clamp(HandleUtility.GetHandleSize(p) * 0.13f, 0.2f, 2f);
            var color = point.Kind switch
            {
                MapPointKind.Npc => Color.cyan,
                MapPointKind.Shop => Color.green,
                MapPointKind.MonsterZone => Color.red,
                MapPointKind.Quest => Color.yellow,
                MapPointKind.Portal or MapPointKind.AreaEntrance => new Color(1f, 0.5f, 0.15f),
                _ => Color.white
            };
            var old = Gizmos.color;
            Gizmos.color = color;
            var top = p + Vector3.up * size * 3f;
            Gizmos.DrawLine(p, top);
            Gizmos.DrawSphere(top, size * 0.5f);
            Gizmos.DrawLine(p, p + point.transform.forward * size * 2f);
            Gizmos.color = old;
            Handles.Label(top + Vector3.up * size, $"{point.Label}  [{point.Id}]");
        }
    }
}

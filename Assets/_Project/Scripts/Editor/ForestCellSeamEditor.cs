using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    [CustomEditor(typeof(ForestCellSeam))]
    public sealed class ForestCellSeamEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var route = (ForestCellSeam)target;
            EditorGUILayout.Space();
            if (!route.IsValid)
            {
                EditorGUILayout.HelpBox("请检查 2–4 个出生点的间距和位置、接缝距离、场景与地面采样设置。",
                    MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField($"房间上限 {route.Capacity} 人", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("前进预取", $"Z ≥ {route.PrefetchZ:0.##} m");
            EditorGUILayout.LabelField("等待放行", $"Z = {route.HoldZ:0.##} m");
            EditorGUILayout.LabelField("全员折返卸载", $"Z < {route.ReleaseZ:0.##} m");
            if (string.IsNullOrEmpty(SceneUtility.GetScenePathByBuildIndex(route.StartCellIndex)))
                EditorGUILayout.HelpBox("场景列表中找不到起始格，请检查 Build Index。", MessageType.Error);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(route.NextCellPath) == null)
                EditorGUILayout.HelpBox("找不到下一格，请检查场景路径。", MessageType.Error);
        }
    }
}

using Game.World;
using UnityEditor;
using UnityEngine;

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
                EditorGUILayout.HelpBox("请检查三格路径、两条接缝的顺序与间距、出生点和地面采样。", MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField($"房间上限 {route.Capacity} 人", EditorStyles.boldLabel);
            for (int cell = 0; cell < route.CellCount; cell++)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(route.ScenePath(cell)) == null)
                    EditorGUILayout.HelpBox($"找不到 {route.ScenePath(cell)}。", MessageType.Error);
                if (cell == 0)
                    continue;

                EditorGUILayout.LabelField($"接缝 {cell}    Z = {route.BoundaryZ(cell):0.##} m", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("前进预取", $"Z ≥ {route.PrefetchZ(cell):0.##} m");
                EditorGUILayout.LabelField("等待放行", $"Z = {route.HoldZ(cell):0.##} m");
                EditorGUILayout.LabelField("折返卸载", $"Z < {route.ReleaseZ(cell):0.##} m");
            }
        }
    }
}

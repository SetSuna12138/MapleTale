using Game.Gameplay.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    [CustomEditor(typeof(MonsterSpawnZone))]
    public sealed class MonsterSpawnZoneEditor : UnityEditor.Editor
    {
        private Game.Core.Config.ConfigService _preview;
        private string _error;

        private void OnEnable() => Reload();

        private void Reload()
        {
            _preview = null;
            _error = null;
            try
            {
                var service = new Game.Core.Config.ConfigService(() =>
                    System.Threading.Tasks.Task.FromResult(ConfigServiceChecks.ReadTables()));
                service.InitializeAsync().GetAwaiter().GetResult();
                _preview = service;
            }
            catch (System.Exception error)
            {
                _error = error.Message;
            }
        }

        private void DrawRules(int zoneId)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("已导出的刷新规则", EditorStyles.boldLabel);
            if (_preview == null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            else
            {
                int total = 0;
                foreach (var row in _preview.Tables.TbSpawn.DataList)
                {
                    if (row.ZoneId != zoneId) continue;
                    var enemy = row.EnemyId_Ref;
                    string delay = enemy.RespawnSeconds > 0 ? $"{enemy.RespawnSeconds:0.##} 秒" : "不重生";
                    EditorGUILayout.LabelField($"{enemy.Name}  × {row.Count}    ·    {delay}", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"最小间距 {row.Spacing:0.#} m    避让玩家 {row.SafeRadius:0.#} m");
                    total += row.Count;
                }
                if (total == 0) EditorGUILayout.HelpBox("找不到该 Zone Id 对应的规则，请检查编号并重新导表。", MessageType.Warning);
                else EditorGUILayout.LabelField($"本区域目标数量   {total}");
            }
            if (GUILayout.Button("重新读取已导出的配置")) Reload();
        }

        [MenuItem("GameObject/MapleTale/Monster Spawn Zone", false, 10)]
        private static void Create(MenuCommand command)
        {
            var go = new GameObject("Monster Spawn Zone");
            GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            if (SceneView.lastActiveSceneView != null) go.transform.position = SceneView.lastActiveSceneView.pivot;
            go.AddComponent<MonsterSpawnZone>();
            Undo.RegisterCreatedObjectUndo(go, "Create monster spawn zone");
            Selection.activeGameObject = go;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var zone = (MonsterSpawnZone)target;
            var size = zone.transform.lossyScale;
            EditorGUILayout.HelpBox("W 移动，E 绕 Y 轴旋转，R 缩放。绿色点为地形候选点，主机会再检查玩家和障碍物。相同区域编号的配置行会混合生成。", MessageType.Info);
            if (size.x < 1.5f || size.z < 1.5f || size.y <= 0 || zone.transform.up.y < 0.9999f)
                EditorGUILayout.HelpBox("宽和深至少 1.5 米，高度为正，请保持区域竖直。", MessageType.Warning);
            DrawRules(zone.ZoneId);
            if (GUILayout.Button("打开 Spawn.xlsx"))
                EditorUtility.OpenWithDefaultApp(System.IO.Path.GetFullPath("GameConfig/Datas/Combat/Spawn.xlsx"));
        }

        private void OnSceneGUI()
        {
            var zone = (MonsterSpawnZone)target;
            var physics = zone.gameObject.scene.GetPhysicsScene();
            if (!physics.IsValid()) return;
            int valid = 0;
            using (new Handles.DrawingScope(new Color(0.26f, 1f, 0.65f)))
            {
                for (int i = 1; i <= 32; i++)
                {
                    if (!zone.Project(physics, i, out var point)) continue;
                    valid++;
                    Handles.DrawWireDisc(point - Vector3.up * 0.45f, Vector3.up, 0.5f);
                }
            }
            var size = zone.transform.lossyScale;
            Handles.Label(zone.transform.position, $"Zone {zone.ZoneId}    {size.x:0.#} × {size.z:0.#} m    地形采样 {valid}/32");
        }
    }
}

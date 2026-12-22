using System;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    internal sealed class RedDotDebuggerWindow : EditorWindow
    {
        private static readonly string[] Paths = { RedDotKeys.Book, RedDotKeys.Monsters,
            RedDotKeys.Bosses, RedDotKeys.Bag, RedDotKeys.Tasks, RedDotKeys.Character };
        private Vector2 _scroll;
        private string _filter = "";
        private bool _activeOnly;
        private int _branch, _count = 1;

        [MenuItem("Tools/Project/Red Dot Debugger")]
        private static void Open() => GetWindow<RedDotDebuggerWindow>("红点调试");

        private void OnInspectorUpdate() => Repaint();

        private static void Clear(IRedDotService dots)
        {
            using (dots.Batch())
                foreach (string path in Paths) dots.Remove(path + "/__Debug");
        }

        private void OnDisable()
        {
            if (Services.TryGet<IRedDotService>(out var dots)) Clear(dots);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !Services.TryGet<IRedDotService>(out var dots))
            {
                EditorGUILayout.HelpBox("从 BootstrapEntry 进入播放模式后查看实时红点。", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField("未处理提醒  " + dots.GetCount(RedDotKeys.Root), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
                _activeOnly = GUILayout.Toggle(_activeOnly, "仅亮起", GUILayout.Width(78));
            }
            EditorGUILayout.HelpBox("模拟会添加临时子节点并影响入口显示。关闭窗口后清除，不改任务、物品或图鉴记录。", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                _branch = EditorGUILayout.Popup(_branch, Paths);
                _count = Mathf.Clamp(EditorGUILayout.IntField(_count, GUILayout.Width(54)), 1, 999);
                if (GUILayout.Button("模拟", GUILayout.Width(60)))
                    dots.SetCount(Paths[_branch] + "/__Debug", _count, "调试模拟");
                if (GUILayout.Button("清除模拟", GUILayout.Width(82))) Clear(dots);
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var node in dots.Nodes.OrderBy(n => n.Key, StringComparer.Ordinal))
            {
                if ((_activeOnly && !node.Visible) ||
                    node.Key.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    GUILayout.Space(node.Key.Count(c => c == '/') * 12);
                    var old = GUI.color;
                    if (node.Visible) GUI.color = new Color(1, .52f, .39f);
                    GUILayout.Label(node.Count.ToString(), GUILayout.Width(38));
                    GUI.color = old;
                    GUILayout.Label(node.Key, GUILayout.MinWidth(238));
                    GUILayout.Label(node.Reason ?? "—", GUILayout.Width(180));
                    GUILayout.Label(node.Updated == default ? "—" : node.Updated.ToLocalTime().ToString("HH:mm:ss"),
                        GUILayout.Width(74));
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}

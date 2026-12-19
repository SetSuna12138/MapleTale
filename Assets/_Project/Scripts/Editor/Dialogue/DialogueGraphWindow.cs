using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Row = Game.Editor.Dialogues.DialogueSheet.Row;

namespace Game.Editor.Dialogues
{
    public sealed class DialogueGraphWindow : EditorWindow
    {
        private DialogueProject _book;
        private Row _npc, _selected, _link;
        private readonly Dictionary<Row, Rect> _cards = new();
        private Vector2 _pan, _scroll;
        private string _status;
        private static readonly string[] Types = { "跳转节点", "结束", "打开背包", "打开角色栏", "接取任务", "提交任务", "领取奖励" };
        private static readonly string[] GateLabels = { "始终", "未接取", "进行中", "已提交", "已领奖" };

        [MenuItem("Tools/Project/Dialogue Editor")]
        private static void Open()
        {
            var window = GetWindow<DialogueGraphWindow>("对话编辑器");
            window.minSize = new Vector2(920, 550);
            window.Show();
        }

        private void OnEnable()
        {
            saveChangesMessage = "对话有未保存的改动。是否写回 Excel 并导表？";
            Run(Load);
        }

        private void Load()
        {
            var book = new DialogueProject(Path.GetFullPath(Path.Combine(Application.dataPath, "../GameConfig")));
            book.Validate();
            _book = book;
            Choose(book.Speakers.Find(_npc?.Id ?? 0) ?? book.Speakers.Rows.First());
            hasUnsavedChanges = false;
            _status = "已读取 Excel";
        }

        private void Choose(Row npc)
        {
            _npc = npc;
            _selected = _book.Nodes.Find(npc.Int("DialogueId"));
            _pan = _scroll = Vector2.zero;
            _link = null;
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                _status = ex.Message;
                Debug.LogException(ex);
            }
        }

        public override void SaveChanges()
        {
            Run(() =>
            {
                _book.Save(_book.Export);
                Load();
                _status = "已备份、保存并导出";
                base.SaveChanges();
                AssetDatabase.Refresh();
            });
        }

        private void Dirty()
        {
            hasUnsavedChanges = true;
            _status = "有未保存的改动";
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("重新读取", EditorStyles.toolbarButton) &&
                    (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新读取", "放弃未保存的编辑？", "放弃", "取消")))
                {
                    Run(Load);
                    GUIUtility.ExitGUI();
                }
                if (_book != null)
                {
                    int current = _book.Speakers.Rows.IndexOf(_npc);
                    int pick = EditorGUILayout.Popup(current, _book.Speakers.Rows.Select(n => n.Id + "  " + n["Name"]).ToArray(),
                        EditorStyles.toolbarPopup, GUILayout.Width(170));
                    if (pick != current)
                    {
                        GUI.FocusControl(null);
                        Choose(_book.Speakers.Rows[pick]);
                        GUIUtility.ExitGUI();
                    }
                    if (GUILayout.Button("＋ 节点", EditorStyles.toolbarButton))
                    {
                        var created = _book.NewNode(_npc);
                        Select(created);
                        Dirty();
                    }
                    if (GUILayout.Button("校验", EditorStyles.toolbarButton))
                        Run(() => { _book.Validate(); _status = "引用校验通过"; });
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !hasUnsavedChanges))
                        if (GUILayout.Button("保存 Excel 并导表", EditorStyles.toolbarButton))
                        {
                            SaveChanges();
                            GUIUtility.ExitGUI();
                        }
                }
            }
            EditorGUILayout.HelpBox(_link == null ? _status ?? "" : "点击目标节点完成连线，或点击「＋ 节点」创建目标。Esc 取消。", MessageType.Info);
            if (_book == null) return;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                _link = null;
                Event.current.Use();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                Graph(GUILayoutUtility.GetRect(500, 10000, 420, 10000, GUILayout.ExpandHeight(true)));
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(355)))
                {
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    Inspector();
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        private void Select(Row row)
        {
            if (_link != null)
            {
                _link["NextId"] = row["Id"];
                _link = null;
                Dirty();
            }
            _selected = row;
            _scroll = Vector2.zero;
            GUI.FocusControl(null);
        }

        private IEnumerable<Row> Links(Row node)
        {
            if (node.Int("NextId") != 0) yield return node;
            foreach (var option in _book.Options(node))
                if (option.Int("NextId") != 0) yield return option;
        }

        private void Graph(Rect area)
        {
            _cards.Clear();
            var entry = _book.Nodes.Find(_npc.Int("DialogueId"));
            var queue = new Queue<(Row row, int col)>();
            var heights = new Dictionary<int, int>();
            void Place(Row row, int col)
            {
                if (_cards.ContainsKey(row)) return;
                heights.TryGetValue(col, out int y);
                _cards[row] = new Rect(22 + col * 278, 20 + y * 170, 212, 146);
                heights[col] = y + 1;
                queue.Enqueue((row, col));
            }
            Place(entry, 0);
            foreach (var seed in _book.Nodes.Rows.Where(r => r.Int("SpeakerId") == _npc.Id).Prepend(entry).Append(_selected))
            {
                Place(seed, 0);
                while (queue.Count > 0)
                {
                    var (current, col) = queue.Dequeue();
                    foreach (var output in Links(current)) Place(_book.Nodes.Find(output.Int("NextId")), col + 1);
                }
            }
            var bounds = new Rect(0, 0, _cards.Values.Max(r => r.xMax) + 35, _cards.Values.Max(r => r.yMax) + 35);
            _pan = GUI.BeginScrollView(area, _pan, bounds);
            Handles.BeginGUI();
            foreach (var (node, rect) in _cards)
            foreach (var output in Links(node))
            {
                var target = _cards[_book.Nodes.Find(output.Int("NextId"))];
                int index = output == node ? 0 : _book.Options(node).ToList().IndexOf(output);
                var start = new Vector3(rect.xMax, rect.y + 81 + 23 * index);
                var end = new Vector3(target.xMin, target.y + 27);
                var bend = end.x < start.x ? Vector3.up * 146 : Vector3.zero;
                Handles.DrawBezier(start, end, start + Vector3.right * 45 + bend, end - Vector3.right * 45 + bend,
                    new Color(0.39f, 0.83f, 0.77f), null, 3);
            }
            Handles.EndGUI();
            foreach (var (node, rect) in _cards)
            {
                EditorGUI.DrawRect(rect, node == _selected ? new Color(0.14f, 0.43f, 0.38f) : new Color(0.21f, 0.24f, 0.29f));
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) Select(node);
                string title = (node == entry ? "入口  " : "") + node.Id + "  " + _book.Speakers.Find(node.Int("SpeakerId"))["Name"];
                GUI.Label(new Rect(rect.x + 9, rect.y + 5, 195, 20), title, EditorStyles.whiteBoldLabel);
                GUI.Label(new Rect(rect.x + 9, rect.y + 28, 195, 40), _book.Line(node)["ZhCN"], EditorStyles.wordWrappedLabel);
                int i = 0;
                foreach (var choice in _book.Options(node))
                {
                    string dest = choice["Action"] == "Next" ? choice["NextId"] : Types[Array.IndexOf(DialogueProject.Actions, choice["Action"])];
                    GUI.Label(new Rect(rect.x + 9, rect.y + 70 + 23 * i++, 195, 21), _book.Line(choice)["ZhCN"] + " → " + dest);
                }
                if (i == 0) GUI.Label(new Rect(rect.x + 9, rect.y + 70, 195, 21), node.Int("NextId") == 0 ? "结束" : "继续 → " + node["NextId"]);
            }
            GUI.EndScrollView();
        }

        private void TextFields(Row row)
        {
            if (_book.Shared(row))
            {
                if (GUILayout.Button("共享文本 #" + row["TextId"] + " · 另存为独立文本"))
                {
                    _book.Split(row);
                    Dirty();
                }
            }
            var text = _book.Line(row);
            EditorGUI.BeginChangeCheck();
            text["ZhCN"] = EditorGUILayout.TextArea(text["ZhCN"], EditorStyles.textArea, GUILayout.MinHeight(43));
            text["En"] = EditorGUILayout.TextField("英文（可选）", text["En"]);
            if (EditorGUI.EndChangeCheck()) Dirty();
        }

        private void Link(Row row)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_link == row ? "取消连线" : "连接 → " + (row.Int("NextId") == 0 ? "未连接" : row["NextId"])))
                    _link = _link == row ? null : row;
                if (GUILayout.Button("断开", GUILayout.Width(60)))
                {
                    row["NextId"] = "0";
                    _link = null;
                    Dirty();
                }
            }
        }

        private void Inspector()
        {
            var node = _selected;
            GUILayout.Label("节点  " + node.Id, EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int speaker = EditorGUILayout.Popup("说话人", _book.Speakers.Rows.IndexOf(_book.Speakers.Find(node.Int("SpeakerId"))),
                _book.Speakers.Rows.Select(n => n["Name"]).ToArray());
            node["SpeakerId"] = _book.Speakers.Rows[speaker]["Id"];
            node["VoiceId"] = EditorGUILayout.IntField("语音 ID（0 无）", node.Int("VoiceId")).ToString();
            if (EditorGUI.EndChangeCheck()) Dirty();
            TextFields(node);
            GUILayout.Label("无可用选项时的下一句");
            Link(node);
            var options = _book.Options(node).ToArray();
            foreach (var option in options)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int old = Array.IndexOf(DialogueProject.Actions, option["Action"]);
                        int action = EditorGUILayout.Popup(old, Types);
                        if (old != action)
                        {
                            option["Action"] = DialogueProject.Actions[action];
                            option["Condition"] = DialogueProject.Conditions[action];
                            option["NextId"] = "0";
                            option["QuestId"] = action >= 4 ? _book.Quests.Rows.FirstOrDefault()?["Id"] ?? "0" : "0";
                            _link = DialogueProject.LinksToNode(action) ? option : null;
                            Dirty();
                        }
                        if (GUILayout.Button("移除选项", GUILayout.Width(82)))
                        {
                            _book.Choices.Rows.Remove(option);
                            _link = null;
                            Dirty();
                            GUIUtility.ExitGUI();
                        }
                    }
                    int type = Array.IndexOf(DialogueProject.Actions, option["Action"]);
                    if (type == 0)
                    {
                        int gate = Array.IndexOf(DialogueProject.Gates, option["Condition"]);
                        int pick = EditorGUILayout.Popup("显示条件", gate, GateLabels);
                        if (pick != gate)
                        {
                            option["Condition"] = DialogueProject.Gates[pick];
                            option["QuestId"] = pick == 0 ? "0" : _book.Quests.Rows.FirstOrDefault()?["Id"] ?? "0";
                            Dirty();
                        }
                    }
                    if (Array.IndexOf(DialogueProject.Gates, option["Condition"]) > 0)
                    {
                        var quests = _book.Quests.Rows;
                        int oldQuest = quests.FindIndex(q => q.Id == option.Int("QuestId"));
                        int pick = EditorGUILayout.Popup("关联任务", oldQuest, quests.Select(q => q.Id + "  " + q["Name"]).ToArray());
                        if (pick >= 0 && pick != oldQuest)
                        {
                            option["QuestId"] = quests[pick]["Id"];
                            Dirty();
                        }
                        if (type >= 4) GUILayout.Label("条件  " + GateLabels[type - 3]);
                    }
                    TextFields(option);
                    if (DialogueProject.LinksToNode(type)) Link(option);
                }
            }
            if (options.Length < 3 && GUILayout.Button("＋ 选项"))
            {
                _book.NewChoice(node);
                Dirty();
            }
            if (GUILayout.Button("删除节点") && EditorUtility.DisplayDialog("删除节点", "同时删除所属选项，保留文本。", "删除", "取消"))
            {
                Run(() => { _book.Delete(node); Choose(_npc); Dirty(); });
                GUIUtility.ExitGUI();
            }
        }
    }
}

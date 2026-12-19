using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Row = Game.Editor.Dialogues.DialogueSheet.Row;

namespace Game.Editor.Dialogues
{
    internal sealed class DialogueProject
    {
        internal readonly DialogueSheet Nodes, Choices, Texts, Speakers, Audio, Quests;
        private readonly string _root;
        internal static readonly string[] Actions = { "Next", "Close", "Backpack", "Character", "AcceptQuest", "SubmitQuest", "ClaimQuest" };
        internal static readonly string[] Conditions = { "Always", "Always", "HasBackpack", "HasCharacter", "Available", "Active", "Submitted" };
        internal static readonly string[] Gates = { "Always", "Available", "Active", "Submitted", "Rewarded" };
        internal static bool LinksToNode(int action) => action == 0 || action >= 4;

        internal DialogueProject(string root)
        {
            _root = root;
            string dir = Path.Combine(root, "Datas", "Dialogue");
            Nodes = new(Path.Combine(dir, "Dialogue.xlsx"), "Id SpeakerId TextId VoiceId NextId");
            Choices = new(Path.Combine(dir, "DialogueOption.xlsx"), "Id NodeId TextId NextId Action Condition QuestId");
            Quests = new(Path.Combine(dir, "Quest.xlsx"), "Id Name AcceptNpc SubmitNpc RewardNpc ItemId Count Objective TargetId Required X Z Radius PreviousId");
            Texts = new(Path.Combine(dir, "Localization.xlsx"), "Id ZhCN En");
            Audio = new(Path.Combine(dir, "Audio.xlsx"), "Id Address Volume");
            Speakers = new(Path.Combine(root, "Datas", "Character", "Npc.xlsx"),
                "Id Name Type ModelId SceneId Position Rotation MiniMapIcon InteractionRange Title DialogueId");
        }

        internal IEnumerable<Row> Options(Row row) => Choices.Rows.Where(o => o.Int("NodeId") == row.Id);
        internal Row Line(Row row) => Texts.Find(row.Int("TextId"));
        internal Row NewNode(Row speaker) => Nodes.Add(speaker["Id"], Texts.Add("新台词", "")["Id"], "0", "0");
        internal void NewChoice(Row node) => Choices.Add(node["Id"], Texts.Add("新选项", "")["Id"], "0", "Close", "Always", "0");
        internal bool Shared(Row row) => Nodes.Rows.Concat(Choices.Rows).Count(r => r["TextId"] == row["TextId"]) > 1;
        internal void Split(Row row)
        {
            var text = Line(row);
            row["TextId"] = Texts.Add(text["ZhCN"], text["En"])["Id"];
        }

        internal void Delete(Row node)
        {
            if (Speakers.Rows.Any(r => r.Int("DialogueId") == node.Id))
                throw new InvalidOperationException("不能删除 NPC 入口。");
            if (Nodes.Rows.Any(r => r != node && r.Int("NextId") == node.Id) ||
                Choices.Rows.Any(r => r.Int("NodeId") != node.Id && r.Int("NextId") == node.Id))
                throw new InvalidOperationException("请先断开指向此节点的连线。");
            Choices.Rows.RemoveAll(o => o.Int("NodeId") == node.Id);
            Nodes.Rows.Remove(node);
        }

        internal void Validate()
        {
            foreach (var npc in Speakers.Rows)
                if (Nodes.Find(npc.Int("DialogueId")) == null) throw new InvalidDataException(npc["Name"] + " 缺少对话入口");
            foreach (var row in Nodes.Rows.Concat(Choices.Rows))
            {
                if (Line(row) == null || string.IsNullOrWhiteSpace(Line(row)["ZhCN"]))
                    throw new InvalidDataException($"文本 {row["TextId"]} 缺少中文");
                if (row.Int("NextId") != 0 && Nodes.Find(row.Int("NextId")) == null)
                    throw new InvalidDataException($"找不到节点 {row["NextId"]}");
            }
            foreach (var node in Nodes.Rows)
            {
                if (Speakers.Find(node.Int("SpeakerId")) == null || Options(node).Count() > 3)
                    throw new InvalidDataException($"节点 {node.Id} 说话人无效或选项超过三条");
                if (node.Int("VoiceId") != 0 && Audio.Find(node.Int("VoiceId")) == null)
                    throw new InvalidDataException($"节点 {node.Id} 语音不存在");
            }
            foreach (var option in Choices.Rows)
            {
                int a = Array.IndexOf(Actions, option["Action"]);
                var node = Nodes.Find(option.Int("NodeId"));
                var quest = Quests.Find(option.Int("QuestId"));
                int gate = Array.IndexOf(Gates, option["Condition"]);
                if (a < 0 || node == null || (a == 0 ? gate < 0 : Conditions[a] != option["Condition"]) ||
                    (gate > 0 ? quest == null : option.Int("QuestId") != 0) ||
                    (a >= 4 && quest["AcceptNpc SubmitNpc RewardNpc".Split(' ')[a - 4]] != node["SpeakerId"]) ||
                    LinksToNode(a) != (option.Int("NextId") != 0))
                    throw new InvalidDataException($"请检查选项 {option.Id} 的动作和连线");
            }
        }

        internal void Save(Action export)
        {
            Validate();
            var sheets = new[] { Nodes, Choices, Texts };
            foreach (var sheet in sheets.Append(Speakers).Append(Audio).Append(Quests)) sheet.CheckVersion();
            string folder = Path.Combine(_root, "Backups", "Dialogue", DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff"));
            Directory.CreateDirectory(folder);
            string Copy(DialogueSheet s) => Path.Combine(folder, Path.GetFileName(s.Path));
            foreach (var sheet in sheets)
            {
                File.Copy(sheet.Path, Copy(sheet));
                sheet.Write(Copy(sheet) + ".new");
            }

            var published = new List<DialogueSheet>();
            try
            {
                foreach (var sheet in sheets)
                {
                    sheet.CheckVersion();
                    File.Replace(Copy(sheet) + ".new", sheet.Path, null);
                    published.Add(sheet);
                }
                export();
            }
            catch
            {
                foreach (var sheet in published) File.Copy(Copy(sheet), sheet.Path, true);
                throw;
            }
        }

        internal void Export()
        {
            var start = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File Export.ps1 -NoPause")
            {
                WorkingDirectory = _root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.EnvironmentVariables["PSModulePath"] = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "Modules");
            using var process = Process.Start(start);
            var errors = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0 || !output.Contains("Export OK"))
                throw new InvalidOperationException(errors.Result + output.Substring(Math.Max(0, output.Length - 900)));
        }
    }
}

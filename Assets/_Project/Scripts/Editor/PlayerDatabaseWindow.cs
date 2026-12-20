using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Core.Config;
using Game.Gameplay.Attributes;
using Game.Gameplay.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class PlayerDatabaseWindow : EditorWindow
    {
        private string[] _players = Array.Empty<string>();
        private int _index, _gold;
        private PlayerData _data;
        private ConfigService _config;
        private string _status;
        private Vector2 _scroll;
        private string _legacy;
        private string _path;

        [MenuItem("Tools/Project/Player Database")]
        private static void ShowDatabase() => GetWindow<PlayerDatabaseWindow>("角色数据库");

        private async void OnEnable()
        {
            try
            {
                _path = SqlitePlayerSaveStore.DatabasePath;
                _legacy = Path.Combine(Application.persistentDataPath, "Saves");
                var files = new Dictionary<string, byte[]>();
                foreach (string file in Directory.GetFiles("Assets/_Project/Content/Data/Binary", "*.bytes"))
                    files.Add(Path.GetFileNameWithoutExtension(file), File.ReadAllBytes(file));
                var config = new ConfigService(() => Task.FromResult(files));
                await config.InitializeAsync();
                _config = config;
                if (!EditorApplication.isPlayingOrWillChangePlaymode) RefreshPlayers();
                else _status = "请在退出播放模式后刷新角色列表。";
            }
            catch (Exception e) { _status = e.Message; }
        }

        private SqlitePlayerSaveStore Store => new SqlitePlayerSaveStore(_path, _legacy, _players[_index]);

        private bool Valid(PlayerData data)
        {
            if (data.Objectives?.Length != 32 || Array.Exists(data.Objectives, n => n < 0)) return false;
            foreach (var quest in _config.Tables.TbQuest.DataList)
                if (data.Objectives[quest.Id - 1] > quest.Required) return false;
            var stats = new CharacterAttributes(_config.Tables.TbCharacter.Get(1), _config.Tables.TbSkillLevel);
            return new InventoryService(_config).Restore(data, stats);
        }

        private void RefreshPlayers()
        {
            var ids = new SqlitePlayerSaveStore(_path, _legacy, "host").Players();
            if (!ids.Contains("host")) ids.Add("host");
            _players = ids.ToArray();
            _index = Array.IndexOf(_players, "host");
            Read();
        }

        private void Read()
        {
            _data = null;
            var store = Store;
            _data = store.Load(Valid);
            _gold = _data?.Gold ?? 0;
            _status = _data == null ? "暂无角色，进入游戏后创建。" :
                store.Recovered ? "发现备份，请在游戏中恢复后再修改。" : "已读取数据库。";
            if (store.Recovered) _data = null;
        }

        private void OnGUI()
        {
            EditorGUILayout.SelectableLabel(_path ?? "", GUILayout.Height(22));
            EditorGUILayout.HelpBox(_status ?? "正在读取配置…", MessageType.Info);
            if (_config == null) return;
            try
            {
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUILayout.Button("刷新角色列表")) RefreshPlayers();
                    if (_players.Length == 0) return;
                    int index = EditorGUILayout.Popup("角色", _index, _players);
                    if (index != _index) { _index = index; Read(); }
                    if (_data == null) return;
                    EditorGUILayout.LabelField($"等级 {_data.Level}     经验 {_data.Experience}     金币 {_data.Gold}");
                    _gold = Math.Max(0, EditorGUILayout.IntField("金币新值", _gold));
                    if (GUILayout.Button("保存金币") && Confirm("将金币修改为 " + _gold))
                    {
                        var current = Store.Load(Valid);
                        current.Gold = _gold;
                        Store.Save(current);
                        Read();
                    }
                    if (GUILayout.Button("导出 JSON 快照"))
                    {
                        string root = Path.Combine(Path.GetDirectoryName(_path), "Exports",
                            DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
                        new PlayerSaveStore(root, _data.PlayerId).Save(_data);
                        _status = Path.Combine(root, "world_01", _data.PlayerId + ".json");
                    }
                    if (GUILayout.Button("导入同一角色的 JSON 快照"))
                    {
                        var file = EditorUtility.OpenFilePanel("选择角色档", Path.GetDirectoryName(_path), "json");
                        if (file.Length > 0)
                        {
                            var dir = new FileInfo(file).Directory;
                            if (dir.Name != "world_01" || Path.GetFileName(file) != _data.PlayerId + ".json")
                                throw new InvalidDataException("请选择 world_01 下对应角色的 JSON。");
                            var source = new PlayerSaveStore(dir.Parent.FullName, _data.PlayerId);
                            var imported = source.Load(Valid);
                            if (imported != null && !source.Recovered && Confirm("覆盖此角色，原进度转入备份"))
                            {
                                Store.Save(imported);
                                Read();
                            }
                            else _status = "未导入，请检查原文件。";
                        }
                    }
                }
                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                DrawItems("背包", _data.Slots);
                DrawItems("装备", _data.Equipment);
                EditorGUILayout.LabelField("任务", EditorStyles.boldLabel);
                foreach (var q in _config.Tables.TbQuest.DataList)
                    EditorGUILayout.LabelField(q.Name, $"{Game.Gameplay.Dialogue.QuestRules.Read(_data.QuestStates, q.Id)}  {_data.Objectives[q.Id-1]}/{q.Required}");
                EditorGUILayout.EndScrollView();
            }
            catch (Exception e) when (!(e is ExitGUIException)) { _status = e.Message; }
        }

        private bool Confirm(string message) => EditorUtility.DisplayDialog("角色 " + _data.PlayerId,
            message + "？请确保独立运行的游戏已关闭。", "确定", "取消");

        private void DrawItems(string title, long[] items)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == 0) continue;
                var s = ItemStack.Unpack(items[i]);
                EditorGUILayout.LabelField($"{i + 1}   {_config.Tables.TbItem.Get(s.ItemId).Name}",
                    s.IsEquipment ? $"#{s.InstanceId}" : $"× {s.Count}");
            }
        }
    }
}

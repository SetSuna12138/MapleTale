using Game.Core;
using Game.Core.Config;
using Game.Gameplay;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Player;
using Game.World;
using UnityEditor;
using UnityEngine;
using Action = Game.Gameplay.Player.NetworkPlayerInventory.TestAction;

namespace Game.Editor
{
    internal sealed class PlayTestWindow : EditorWindow
    {
        private static readonly string[] WeatherNames = { "自动", "晴天", "阴天", "小雨", "大雨" };
        private static readonly string[] Stages = { "未接取", "进行中", "已提交", "已领奖" };
        private static readonly int[] Rates = { 0, 1, 5, 20, 60 };
        private static readonly string[] Speeds = { "冻结", "1×", "5×", "20×", "60×" };
        private RegionalWeather _weather;
        private NetworkPlayerInventory _player;
        private Vector2 _scroll;
        private int _index, _count;
        private string[] _names;

        [MenuItem("Tools/Project/游戏测试面板 _F8")]
        private static void Open()
        {
            var window = GetWindow<PlayTestWindow>("枫谷测试");
            window.minSize = new Vector2(355, 380);
            window.Show();
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying && Services.TryGet<LocalPlayerAnchor>(out var anchor) && anchor.Target)
            {
                if (!_player || _player.transform != anchor.Target)
                {
                    _player = anchor.Target.GetComponent<NetworkPlayerInventory>();
                    _names = null;
                }
                if (!_weather) _weather = UnityEngine.Object.FindAnyObjectByType<RegionalWeather>();
            }
            else
            {
                _weather = null;
                _player = null;
            }
            Repaint();
        }

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying || !_player || !_player.QuestReady ||
                !Services.TryGet<IConfigService>(out var config))
            {
                EditorGUILayout.HelpBox("进入 Play 模式并加入房间。修改任务请使用主机角色。", MessageType.Info);
                return;
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_weather) DrawWeather();
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("任务与角色  ·  本地主机", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(_player.TestSession ?
                "临时模式已开启。本角色后续变化不写入角色存档，重新进房恢复。关闭面板不会退出临时模式。" :
                "首次修改任务、升级或填包会暂停本角色存档，直到重新进房。跳转会补齐前置，回退会清除依赖进度，不发放或回收奖励。",
                MessageType.Warning);
            if (!_player.HasStateAuthority)
                EditorGUILayout.HelpBox("客户端只能预览天气和时间。", MessageType.Info);
            else if (!string.IsNullOrEmpty(_player.TestMessage))
                EditorGUILayout.HelpBox(_player.TestMessage, MessageType.Info);
            using (new EditorGUI.DisabledScope(!_player.CanTest))
            {
                DrawQuests(config);
                EditorGUILayout.Space(6);
                if (GUILayout.Button("吊桥剧情准备  ·  重置全队触发标记并接取急信"))
                    _player.QueueTest(Action.Bridge);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("升一级")) _player.QueueTest(Action.Level);
                if (GUILayout.Button("填充测试背包")) _player.QueueTest(Action.Bag);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawWeather()
        {
            int minute = _weather.DisplayMinute;
            EditorGUILayout.LabelField($"本地环境  ·  {minute / 60:00}:{minute % 60:00}  ·  雨量 {_weather.RainWeight:P0}",
                EditorStyles.boldLabel);
            _weather.TestWeather = (RegionalWeather.Preview)GUILayout.Toolbar((int)_weather.TestWeather, WeatherNames);
            EditorGUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("−2 小时")) _weather.ShiftMinutes(-120);
            if (GUILayout.Button("+2 小时")) _weather.ShiftMinutes(120);
            if (GUILayout.Button("+6 小时")) _weather.ShiftMinutes(360);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("清晨 06")) _weather.SetHour(6);
            if (GUILayout.Button("正午 12")) _weather.SetHour(12);
            if (GUILayout.Button("黄昏 18")) _weather.SetHour(18);
            if (GUILayout.Button("深夜 00")) _weather.SetHour(0);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("昼夜速度  ·  不改变战斗、天气周期或网络速度");
            int rate = System.Array.IndexOf(Rates, _weather.TestRate);
            _weather.TestRate = Rates[GUILayout.Toolbar(Mathf.Max(0, rate), Speeds)];
            if (GUILayout.Button("恢复房间天气与时间")) _weather.ResetPreview();
        }

        private void DrawQuests(IConfigService config)
        {
            var list = config.Tables.TbQuest.DataList;
            if (list.Count == 0) return;
            if (_names == null || _names.Length != list.Count)
            {
                _names = new string[list.Count];
                _index = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    _names[i] = $"{list[i].Id:00}  {list[i].Name}";
                    if (QuestRules.Read(_player.QuestStates, list[i].Id) == QuestStage.Active) _index = i;
                }
                _count = _player.Progress(list[_index].Id);
            }
            int next = EditorGUILayout.Popup("任务", _index, _names);
            if (next != _index) _count = _player.Progress(list[next].Id);
            _index = next;
            var q = list[next];
            var stage = QuestRules.Read(_player.QuestStates, q.Id);
            EditorGUILayout.LabelField($"当前  {Stages[(int)stage]}    {_player.Progress(q.Id)} / {q.Required}");
            _count = EditorGUILayout.IntSlider("目标进度", _count, 0, q.Required);
            if (GUILayout.Button("应用进度并设为进行中")) _player.QueueTest(Action.Quest, q.Id, QuestStage.Active, _count);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("未接取")) _player.QueueTest(Action.Quest, q.Id, QuestStage.Available);
            if (GUILayout.Button("可提交")) _player.QueueTest(Action.Quest, q.Id, QuestStage.Active, q.Required);
            if (GUILayout.Button("待领奖")) _player.QueueTest(Action.Quest, q.Id, QuestStage.Submitted);
            if (GUILayout.Button("已领奖")) _player.QueueTest(Action.Quest, q.Id, QuestStage.Rewarded);
            EditorGUILayout.EndHorizontal();
        }
    }
}

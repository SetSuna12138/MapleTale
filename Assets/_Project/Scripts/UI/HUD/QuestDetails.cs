using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Player;
using Game.Gameplay.Inventory;
using MapleConfig.DialogueConfig;
using MapleConfig.NpcConfig;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class QuestDetails : HudWindowLauncher
    {
        protected override string Address => "UI/CommonWindow";
        private NetworkPlayerInventory _owner;
        private int _id;
        private GameObject _window;
        private Text _title, _body, _caption;
        private NetworkPlayerMotor _motor;
        private Button _navigate;
        private bool _following;

        internal bool IsOpen => _window && _window.activeInHierarchy;

        internal void Close()
        {
            if (_window) _window.SetActive(false);
        }

        internal void Show(int id, NetworkPlayerInventory player)
        {
            _owner = player;
            _motor = player.GetComponent<NetworkPlayerMotor>();
            _id = id;
            if (_body) Render();
            if (!IsOpen) Open();
            else _body.GetComponentInParent<UIPanel>().BringToFront();
        }

        internal void Refresh(NetworkPlayerInventory player)
        {
            if (!_owner || _owner != player)
            {
                _owner = null;
                if (_window) _window.SetActive(false);
                return;
            }
            if (_body && _body.gameObject.activeInHierarchy) Render();
        }

        protected override void AttachView(GameObject instance)
        {
            _window = instance;
            var root = instance.transform;
            var skin = GetComponentInParent<HudWindowSkin>(true);
            skin.Window(root, skin.Quest);
            WindowButton.Bind(root.Find("Header/ClosePlaceholder"), () => instance.SetActive(false));
            _title = root.Find("Header/Title").GetComponent<Text>();
            var content = (RectTransform)root.Find("Content");
            content.offsetMin += new Vector2(0, 36);
            var panel = content.gameObject.AddComponent<Image>();
            panel.raycastTarget = false;
            skin.Panel(panel);
            _body = new GameObject("Details", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            _body.gameObject.layer = instance.layer;
            _body.rectTransform.SetParent(content, false);
            _body.rectTransform.anchorMin = Vector2.zero;
            _body.rectTransform.anchorMax = Vector2.one;
            _body.rectTransform.offsetMin = new Vector2(24, 16);
            _body.rectTransform.offsetMax = new Vector2(-24, -16);
            _body.resizeTextForBestFit = true;
            _body.resizeTextMinSize = 14;
            _body.resizeTextMaxSize = 20;
            _body.font = _title.font;
            _body.fontSize = 20;
            _body.lineSpacing = 1.18f;
            _body.alignment = TextAnchor.UpperLeft;
            _body.color = new Color(1, .94f, .83f);
            _body.raycastTarget = false;
            BuildNavigation(root.Find("Footer"), skin);
            if (_owner) Render();
        }

        private void BuildNavigation(Transform footer, HudWindowSkin skin)
        {
            var image = new GameObject("Navigate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = footer.gameObject.layer;
            image.rectTransform.SetParent(footer, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(1, .5f);
            image.rectTransform.pivot = new Vector2(1, .5f);
            image.rectTransform.sizeDelta = new Vector2(184, 46);
            image.rectTransform.anchoredPosition = Vector2.zero;
            skin.Active(image);
            _navigate = WindowButton.Bind(image.transform, Navigate);
            _caption = Instantiate(_body, image.transform, false);
            _caption.rectTransform.anchorMin = Vector2.zero;
            _caption.rectTransform.anchorMax = Vector2.one;
            _caption.rectTransform.offsetMin = _caption.rectTransform.offsetMax = Vector2.zero;
            _caption.color = new Color(.18f, .11f, .06f);
            _caption.alignment = TextAnchor.MiddleCenter;
        }

        private void Navigate()
        {
            if (!_owner || !_owner.QuestReady || !_motor) return;
            if (_motor.NavigatingQuest == _id) _motor.CancelNavigation();
            else if (!_motor.NavigateToQuest(_id))
            {
                _caption.text = "暂时无法前往";
                return;
            }
            _window.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!IsOpen || !_motor || !_navigate.gameObject.activeSelf) return;
            bool active = _motor.NavigatingQuest == _id;
            if (active == _following) return;
            _following = active;
            _caption.text = active ? "停止导航" : "前往";
        }

        internal static string Goal(Quest q)
        {
            var tables = Services.Get<IConfigService>().Tables;
            return q.Objective switch
            {
                "Kill" => "击败" + tables.TbEnemy.Get(q.TargetId).Name,
                "Collect" => "拾取" + tables.TbItem.Get(q.TargetId).Name,
                "Talk" => "与" + tables.TbNpc.Get(q.TargetId).Name + "交谈",
                _ => $"到达指定区域 ({q.X:0}, {q.Z:0})"
            };
        }

        private static string Person(Npc npc) =>
            $"{npc.Name}  {npc.Title}    {npc.SceneId}  ({npc.Position.X:0}, {npc.Position.Z:0})";

        private void Render()
        {
            var tables = Services.Get<IConfigService>().Tables;
            var q = tables.TbQuest.Get(_id);
            var stage = QuestRules.Read(_owner.QuestStates, _id);
            _navigate.gameObject.SetActive(stage != QuestStage.Rewarded);
            _following = _motor && _motor.NavigatingQuest == _id;
            _caption.text = _following ? "停止导航" : "前往";
            int progress = _owner.Progress(_id);
            string goal = Goal(q);
            string area = q.Objective == "Talk" ? Person(tables.TbNpc.Get(q.TargetId)) :
                $"坐标 ({q.X:0}, {q.Z:0})" + (q.Radius > 0 ? $"    半径 {q.Radius:0.#} 米" : "");
            string next = stage switch
            {
                QuestStage.Available => $"前往{q.AcceptNpc_Ref.Name}处接取任务",
                QuestStage.Active when progress < q.Required => goal,
                QuestStage.Active => $"向{q.SubmitNpc_Ref.Name}提交任务",
                QuestStage.Submitted => $"找{q.RewardNpc_Ref.Name}领取奖励",
                _ => "已完成，奖励已领取"
            };
            var previous = q.PreviousId == 0 ? "无" : tables.TbQuest.Get(q.PreviousId).Name;
            var reward = q.ItemId_Ref is null ? "无" : $"{q.ItemId_Ref.Name} × {q.Count}";
            _title.text = "任务详情  ·  " + q.Name;
            string gold = q.GoldReward > 0 ? $"    金币 × {q.GoldReward}" : "";
            _body.text = $"<color=#F2C277>下一步    {next}</color>\n\n" +
                $"发布人    {Person(q.AcceptNpc_Ref)}\n前置任务    {previous}\n\n" +
                $"<color=#F2C277>任务目标    {goal}    {progress} / {q.Required}</color>\n" +
                $"目标位置    {area}\n\n提交人    {Person(q.SubmitNpc_Ref)}\n" +
                $"领奖处    {Person(q.RewardNpc_Ref)}\n\n<color=#F2C277>任务奖励    {reward}{gold}</color>";
        }
    }
}

using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using Game.Gameplay.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class CharacterView : MonoBehaviour
    {
        private CharacterStats _stats;
        private Transform _content;
        private Text _hp;
        private RectTransform _hpFill;
        private int _revision;
        private int _profileId;
        private static readonly string[] Rows = {
            "Base/Strength", "Base/Agility", "Base/Intelligence", "Base/Defense", "Base/Crit",
            "Base/CritDamage", "Combat/Attack", "Combat/Skill", "Combat/Slam",
            "Combat/Walk", "Combat/Sprint", "Combat/Dodge"
        };
        private IInventoryService _bag;
        private IConfigService _config;
        private Text _header;
        private readonly ItemStack[] _displayed = new ItemStack[InventoryService.SlotCount];
        private readonly Button[] _slots = new Button[InventoryService.SlotCount];
        private readonly Text[] _labels = new Text[InventoryService.SlotCount];
        private int _inspected = -1;
        private RectTransform _detail;
        private Text _detailText;

        private void BuildDetail()
        {
            var parent = (RectTransform)_content.Find("Combat");
            var panel = new GameObject("EquippedDetail", typeof(RectTransform), typeof(Image));
            _detail = (RectTransform)panel.transform;
            _detail.SetParent(parent, false);
            _detail.anchorMin = Vector2.zero;
            _detail.anchorMax = Vector2.one;
            _detail.offsetMin = _detail.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color32(42, 35, 31, 255);
            _detailText = Instantiate(_header, _detail, false);
            _detailText.rectTransform.anchorMin = _detailText.rectTransform.anchorMax =
                _detailText.rectTransform.pivot = new Vector2(0, 1);
            _detailText.rectTransform.anchoredPosition = new Vector2(24, -16);
            _detailText.rectTransform.sizeDelta = new Vector2(624, 182);
            _detailText.alignment = TextAnchor.UpperLeft;
            _detailText.resizeTextForBestFit = true;
            _detailText.resizeTextMinSize = 14;
            _detailText.resizeTextMaxSize = 22;
            _detailText.raycastTarget = false;
            DetailButton("返回属性", 24, CloseDetail);
            DetailButton("卸下装备", 492, Unequip);
            CloseDetail();
        }

        private void DetailButton(string caption, float x, UnityEngine.Events.UnityAction action)
        {
            var obj = new GameObject(caption, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(_detail, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, 16);
            rect.sizeDelta = new Vector2(156, 44);
            obj.GetComponent<Image>().color = new Color32(100, 74, 46, 255);
            var label = Instantiate(_detailText, rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = caption;
            WindowButton.Bind(rect, action);
        }

        private void Inspect(int slot)
        {
            if (_inspected == slot) { CloseDetail(); return; }
            var stack = _displayed[slot];
            if (!stack.IsEquipment) return;
            _inspected = slot;
            var item = _config.Tables.TbItem.Get(stack.ItemId);
            _detailText.text = $"{item.Name}  #{stack.InstanceId}    ·    {item.QualityId_Ref.Name}\n" +
                $"{item.Description}\n" + EquipmentText.Describe(_config, stack.ItemId);
            _detail.gameObject.SetActive(true);
        }

        private void CloseDetail()
        {
            _inspected = -1;
            _detail.gameObject.SetActive(false);
        }

        private void Unequip()
        {
            if (_inspected < 0) return;
            var stack = _displayed[_inspected];
            _bag.Request(BagAction.Unequip, _inspected, stack.ItemId, stack.InstanceId);
        }


        private void Awake()
        {
            _stats = Services.Get<CharacterStats>();
            _content = transform.Find("Content");
            transform.Find("Background").GetComponent<Image>().raycastTarget = true;
            WindowButton.Bind(transform.Find("Header/ClosePlaceholder"), () => gameObject.SetActive(false));
            _bag = Services.Get<IInventoryService>();
            _config = Services.Get<IConfigService>();
            _header = _content.Find("Profile/SlotsHeader").GetComponent<Text>();
            BuildDetail();
            for (int i = 0; i < _slots.Length; i++)
            {
                int slot = i;
                var root = _content.Find($"Profile/Slot{i}");
                _slots[i] = WindowButton.Bind(root, () => Inspect(slot));
                _labels[i] = root.Find("Label").GetComponent<Text>();
                _labels[i].resizeTextForBestFit = true;
                _labels[i].resizeTextMinSize = 12;
                _labels[i].resizeTextMaxSize = 20;
            }
            var nameText = _content.Find("Profile/Name").GetComponent<Text>();
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 15;
            nameText.resizeTextMaxSize = 28;
            foreach (string row in Rows)
            {
                Fit(row + "/Value", 22);
                Fit(row + "/Label", 20);
            }
            Fit("Profile/Progress", 18);
            Fit("Base/Hint", 17);
            Fit("Profile/Hp", 20);
            Fit("Profile/Mp", 20);
            _hp = _content.Find("Profile/Hp").GetComponent<Text>();
            _hpFill = (RectTransform)_content.Find("Profile/HpTrack/Fill");
        }

        private void OnEnable()
        {
            _stats.OnChanged += Refresh;
            _bag.Completed += RefreshGear;
            RefreshGear(BagResult.Success);
            _revision = 0;
            Refresh();
        }

        private void OnDisable()
        {
            CloseDetail();
            _stats.OnChanged -= Refresh;
            _bag.Completed -= RefreshGear;
        }

        private void RefreshGear(BagResult result)
        {
            _header.text = result switch
            {
                BagResult.Full => "背包已满，无法卸下",
                BagResult.Unavailable => "当前状态无法操作",
                _ => "装备栏 · 点击查看"
            };
            for (int i = 0; i < _slots.Length; i++)
            {
                var item = _bag.EquippedItem(i);
                if (_inspected == i && _displayed[i].InstanceId != item.InstanceId) CloseDetail();
                _displayed[i] = item;
                int id = item.ItemId;
                _slots[i].interactable = id != 0;
                _labels[i].color = id != 0 && ColorUtility.TryParseHtmlString(
                    _config.Tables.TbItem.Get(id).QualityId_Ref.Color, out var tint) ? tint : Color.white;
                _labels[i].text = id == 0 ? EquipmentText.Slots[i] + "  —" : EquipmentText.Slots[i] + "\n" + _config.Tables.TbItem.Get(id).Name + $" #{item.InstanceId}";
            }
        }

        private void Fit(string path, int size)
        {
            var text = _content.Find(path).GetComponent<Text>();
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
        }

        private void Set(string path, string value) => _content.Find(path).GetComponent<Text>().text = value;

        private void Refresh()
        {
            var s = _stats;
            if (!s.IsBound)
            {
                _revision = 0;
                Set("Profile/Name", "等待角色");
                Set("Profile/Progress", "—");
                _hp.text = "生命    —";
                Set("Profile/Mp", "魔力    —");
                _hpFill.localScale = _content.Find("Profile/MpTrack/Fill").localScale = new Vector3(0, 1, 1);
                foreach (string row in Rows) Set(row + "/Value", "—");
                Set("Base/Hint", "基础攻击  —");
                Set("Combat/Attack/Label", "普攻伤害");
                Set("Combat/Skill/Label", "技能伤害");
                Set("Combat/Slam/Label", "下砸伤害");
                Set("Combat/Dodge/Label", "闪避速度");
                return;
            }

            var d = s.Final;
            var profile = s.Definition;
            _hp.text = $"生命    {s.Hp} / {d.MaxHp}";
            _hpFill.localScale = new Vector3(Mathf.Clamp01((float)s.Hp / d.MaxHp), 1, 1);
            Set("Profile/Mp", $"魔力    {s.Mp} / {d.MaxMp}");
            _content.Find("Profile/MpTrack/Fill").localScale =
                new Vector3(d.MaxMp > 0 ? Mathf.Clamp01((float)s.Mp / d.MaxMp) : 0f, 1, 1);
            Set("Profile/Progress", $"Lv. {d.Level}     EXP  {s.Experience} / {s.ExpToNext}");
            if (_revision == d.Revision && _profileId == profile.Id) return;
            if (_revision == 0 || ReferenceEquals(Services.Get<IUIStack>().Peek(UILayer.Window), GetComponent<UIPanel>()))
                Services.Get<SessionRedDotProvider>().ViewStats();
            _revision = d.Revision;
            _profileId = profile.Id;
            Set("Profile/Name", $"{profile.Name} · {profile.Job}");
            Set("Base/Hint", $"基础攻击  {profile.BaseAttack} / {d.BaseAttack}");
            Set("Base/Strength/Value", $"{profile.Strength} / {d.Strength}");
            Set("Base/Agility/Value", $"{profile.Agility} / {d.Agility}");
            Set("Base/Intelligence/Value", $"{profile.Intelligence} / {d.Intelligence}");
            Set("Base/Defense/Value", $"{profile.Defense} / {d.Defense}");
            Set("Base/Crit/Value", $"{profile.CritPercent}% / {d.CritPercent}%");
            Set("Base/CritDamage/Value", $"{profile.CritDamagePercent}% / {d.CritDamagePercent}%");
            Set("Combat/Attack/Label", profile.BasicId_Ref.Name + "伤害");
            Set("Combat/Skill/Label", $"{profile.SkillId_Ref.Name} Lv.{d.ActiveRank.Rank}");
            Set("Combat/Slam/Label", profile.SlamId == 0 ? "未配置下砸" : $"{profile.SlamId_Ref.Name} Lv.{d.SlamRank.Rank}");
            Set("Combat/Dodge/Label", profile.DodgeId_Ref.Name + "速度");
            Set("Combat/Attack/Value", d.Attack.ToString());
            Set("Combat/Skill/Value", $"{d.SkillDamage} ({d.ActiveRank.MultiplierPercent}%)");
            Set("Combat/Slam/Value", profile.SlamId == 0 ? "—" : $"{d.SlamDamage} ({d.SlamRank.MultiplierPercent}%)");
            Set("Combat/Walk/Value", $"{d.WalkSpeed:0.##} m/s");
            Set("Combat/Sprint/Value", $"{d.SprintSpeed:0.##} m/s");
            Set("Combat/Dodge/Value", $"{d.DodgeSpeed:0.##} m/s");
        }
    }
}

using Game.Gameplay.Buffs;
using Game.Core;
using Game.Gameplay.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class CharacterStatusView : MonoBehaviour
    {
        [SerializeField] private Text _level;
        [SerializeField] private Text _hp;
        [SerializeField] private Text _mp;
        [SerializeField] private Text _exp;
        [SerializeField] private RectTransform _hpFill;
        [SerializeField] private RectTransform _mpFill;
        [SerializeField] private RectTransform _expFill;
        private CharacterStats _stats;

        private readonly Text[] _effects = new Text[(int)BuffSlot.Count];

        [SerializeField] private Text _activeSkill;
        private Text _slamSkill;

        private void BuildSkillLabels()
        {
            var original = (RectTransform)_activeSkill.transform.parent;
            var copy = Instantiate(original, original.parent, false);
            copy.name = "Slam";
            copy.anchoredPosition = new Vector2(45, 0);
            _slamSkill = copy.Find("Label").GetComponent<Text>();
            copy.gameObject.SetActive(false);
        }

        private void RefreshSkills()
        {
            if (!_stats.IsBound)
            {
                _activeSkill.text = "技能";
                _slamSkill.transform.parent.gameObject.SetActive(false);
                return;
            }
            var profile = _stats.Definition;
            bool slam = profile.SlamId != 0;
            _slamSkill.transform.parent.gameObject.SetActive(slam);
            ShowSkill(_activeSkill, slam ? "E" : "Q", profile.SkillId_Ref.Name,
                _stats.Final.ActiveRank, _stats.ActiveCooldown);
            if (slam)
                ShowSkill(_slamSkill, "Q", profile.SlamId_Ref.Name,
                    _stats.Final.SlamRank, _stats.SlamCooldown);
        }

        private void ShowSkill(Text label, string key, string name, SkillRank rank, int seconds)
        {
            bool enough = rank.CanCast(_stats.Mp);
            string state = seconds > 0 ? $"冷却 {seconds}s" : enough ? "就绪" : "魔力不足";
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 21;
            label.color = !enough ? new Color32(255, 144, 130, 255) :
                seconds > 0 ? new Color32(191, 191, 191, 255) : new Color32(255, 217, 145, 255);
            label.text = $"[{key}]  Lv.{rank.Rank}\n{name}\n{rank.ManaCost} MP\n{state}";
        }

        private void Awake()
        {
            BuildSkillLabels();
            for (int i = 0; i < _effects.Length; i++)
            {
                var chip = new GameObject(((BuffSlot)i).ToString(), typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)chip.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1);
                rect.sizeDelta = new Vector2(150, 38);
                var bg = chip.GetComponent<Image>();
                bg.raycastTarget = false;
                bool harmful = i == (int)BuffSlot.Slow || i == (int)BuffSlot.Poison;
                bg.color = harmful ? new Color32(85, 32, 37, 232) : new Color32(24, 65, 51, 232);
                var label = _effects[i] = Instantiate(_level, rect, false);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = 20;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 20;
                label.raycastTarget = false;
                label.color = harmful ? new Color32(255, 181, 166, 255) : new Color32(176, 244, 188, 255);
                chip.SetActive(false);
            }
        }

        private void RefreshEffect(int index)
        {
            int seconds = _stats.EffectSeconds(index);
            var label = _effects[index];
            label.transform.parent.gameObject.SetActive(seconds > 0);
            if (seconds > 0) label.text = $"{_stats.EffectName(index)}   {seconds}s";
            int count = 0;
            foreach (var effect in _effects)
                if (effect.transform.parent.gameObject.activeSelf) count++;
            float x = (1 - count) * 79f;
            foreach (var effect in _effects)
            {
                var rect = (RectTransform)effect.transform.parent;
                if (!rect.gameObject.activeSelf) continue;
                rect.anchoredPosition = new Vector2(x, -126);
                x += 158;
            }
        }

        private void OnEnable()
        {
            if (!Services.TryGet(out _stats))
                return;
            _stats.OnChanged += Refresh;
            _stats.CooldownsChanged += RefreshSkills;
            _stats.EffectChanged += RefreshEffect;
            for (int i = 0; i < _effects.Length; i++) RefreshEffect(i);
            Refresh();
        }

        private void OnDisable()
        {
            if (_stats == null) return;
            _stats.OnChanged -= Refresh;
            _stats.CooldownsChanged -= RefreshSkills;
            _stats.EffectChanged -= RefreshEffect;
        }

        private void Refresh()
        {
            RefreshSkills();
            var s = _stats;
            _level.text = s.IsBound ? $"Lv. {s.Final.Level}" : "Lv. —";
            _hp.text = s.IsBound ? $"{s.Hp} / {s.MaxHp}" : "—";
            _mp.text = s.IsBound ? $"{s.Mp} / {s.MaxMp}" : "—";
            _exp.text = s.IsBound ? $"EXP   {s.Experience} / {s.ExpToNext}" : "EXP   —";
            Fill(_hpFill, s.IsBound ? s.Hp : 0, s.MaxHp, 277);
            Fill(_mpFill, s.Mp, s.MaxMp, 277);
            Fill(_expFill, s.Experience, s.ExpToNext, 1657);
        }

        private static void Fill(RectTransform bar, long current, long max, float width)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0;
            bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * ratio);
        }
    }
}

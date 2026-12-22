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

        [SerializeField] private RectTransform _statusPanel;
        [SerializeField] private Sprite _attackUp, _regen, _slow, _poison, _intimidate;
        private const int IntimidateBuffId = 5;
        private readonly Image[] _badges = new Image[(int)BuffSlot.Count];
        private readonly Text[] _effects = new Text[(int)BuffSlot.Count];

        [SerializeField] private Text _activeSkill;
        [SerializeField] private Text _slamSkill;
        private Image _activeIcon, _slamIcon;

        private void RefreshSkills()
        {
            if (!_stats.IsBound)
            {
                _activeSkill.text = "";
                _activeIcon.color = Color.white;
                _slamSkill.transform.parent.gameObject.SetActive(false);
                return;
            }
            var profile = _stats.Definition;
            bool slam = profile.SlamId != 0;
            _slamSkill.transform.parent.gameObject.SetActive(slam);
            ShowSkill(_activeSkill, _activeIcon, slam ? "E" : "Q", profile.SkillId_Ref.Name,
                _stats.Final.ActiveRank, _stats.ActiveCooldown);
            if (slam)
                ShowSkill(_slamSkill, _slamIcon, "Q", profile.SlamId_Ref.Name,
                    _stats.Final.SlamRank, _stats.SlamCooldown);
        }

        private void ShowSkill(Text label, Image icon, string key, string name, SkillRank rank, int seconds)
        {
            bool enough = rank.CanCast(_stats.Mp);
            icon.color = seconds > 0 || !enough ? Color.gray : Color.white;
            string state = seconds > 0 ? $"冷却 {seconds}s" : enough ? $"Lv.{rank.Rank}  {rank.ManaCost} MP" : "魔力不足";
            label.color = !enough ? new Color32(255, 144, 130, 255) :
                seconds > 0 ? new Color32(191, 191, 191, 255) : new Color32(255, 217, 145, 255);
            label.text = $"[{key}] {name}\n{state}";
        }

        private void Awake()
        {
            _activeIcon = _activeSkill.transform.parent.Find("Inset").GetComponent<Image>();
            _slamIcon = _slamSkill.transform.parent.Find("Inset").GetComponent<Image>();
            _slamSkill.transform.parent.gameObject.SetActive(false);
            for (int i = 0; i < _effects.Length; i++)
            {
                var chip = new GameObject(((BuffSlot)i).ToString(), typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)chip.transform;
                rect.SetParent(_statusPanel, false);
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.up;
                rect.sizeDelta = new Vector2(48, 48);
                var bg = _badges[i] = chip.GetComponent<Image>();
                bg.raycastTarget = false;
                bool harmful = i == (int)BuffSlot.Slow || i == (int)BuffSlot.Poison;
                var label = _effects[i] = Instantiate(_level, rect, false);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.right;
                label.rectTransform.sizeDelta = new Vector2(54, 24);
                label.rectTransform.anchoredPosition = new Vector2(6, -6);
                label.alignment = TextAnchor.MiddleRight;
                if (!label.TryGetComponent<Outline>(out var outline))
                    outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(24, 12, 6, 255);
                outline.effectDistance = new Vector2(2, -2);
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
            var badge = _badges[index];
            if (seconds > 0)
            {
                badge.sprite = (BuffSlot)index switch
                {
                    BuffSlot.AttackUp => _attackUp,
                    BuffSlot.Regen => _regen,
                    BuffSlot.Slow => _stats.EffectId(index) == IntimidateBuffId ? _intimidate : _slow,
                    BuffSlot.Poison => _poison,
                    _ => null
                };
                _effects[index].text = $"{seconds}s";
            }
            badge.gameObject.SetActive(seconds > 0);
            float x = 12;
            foreach (var icon in _badges)
            {
                if (!icon.gameObject.activeSelf) continue;
                icon.rectTransform.anchoredPosition = new Vector2(x, -8);
                x += 62;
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
            float progress = s.ExpToNext > 0 ? Mathf.Clamp01((float)s.Experience / s.ExpToNext) : 0f;
            _expFill.anchorMax = new Vector2(progress, 1f);
        }

        private static void Fill(RectTransform bar, long current, long max, float width)
        {
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0;
            bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * ratio);
        }
    }
}

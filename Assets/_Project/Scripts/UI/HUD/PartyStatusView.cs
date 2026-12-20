using System.Collections.Generic;
using Game.Core;
using Game.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;
namespace Game.UI
{
    public sealed class PartyStatusView : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _cardRoots = new RectTransform[3];
        private readonly List<Card> _cards = new(3);
        private RectTransform _map;
        private PartyRoster _party;
        private void Awake()
        {
            _map = transform.Find("04 Minimap") as RectTransform;
            foreach (var root in _cardRoots) if (root) _cards.Add(new Card(root));

        }
        private void OnEnable() => Services.TryGet(out _party);
        private void OnDisable() { _party = null; foreach (var card in _cards) card.Hide(); }
        private void LateUpdate()
        {
            if (_party == null) Services.TryGet(out _party);
            if (_party == null || !_map) return;
            var members = _party.Members;
            int visible = 0;
            if (_map.gameObject.activeInHierarchy) for (int i = 0; i < members.Count && visible < _cards.Count; i++) { var member = members[i]; if (member.Ready) _cards[visible++].Show(member); }
            for (int i = visible; i < _cards.Count; i++) _cards[i].Hide();

        }
        private sealed class Card
        {
            private readonly RectTransform _root, _hpFill, _mpFill, _hpTrack, _mpTrack;
            private readonly Text _level, _hp, _mp;
            private int _number = -1, _lastLevel = -1, _lastHp = -1, _lastMaxHp = -1, _lastMp = -1, _lastMaxMp = -1;
            private bool _down;
            public Card(RectTransform root)
            {
                _root = root;
                _level = root.Find("Level").GetComponent<Text>();
                _hpTrack = (RectTransform)root.Find("HP Track");
                _mpTrack = (RectTransform)root.Find("MP Track");
                _hpFill = (RectTransform)_hpTrack.Find("Fill");
                _mpFill = (RectTransform)_mpTrack.Find("Fill");
                _hp = _hpTrack.Find("Value").GetComponent<Text>();
                _mp = _mpTrack.Find("Value").GetComponent<Text>();
                _root.gameObject.SetActive(false);

            }
            public void Hide() { if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false); }
            public void Show(PartyRoster.Member member)
            {
                if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
                bool down = member.Hp <= 0;
                if (_number != member.Number || _lastLevel != member.Level || _down != down)
                {
                    _number = member.Number; _lastLevel = member.Level; _down = down;
                    _level.text = down ? $"队友{_number} 已倒地" : $"队友{_number} Lv. {_lastLevel}";

                }
                UpdateBar(_hp, _hpFill, _hpTrack, member.Hp, member.MaxHp, ref _lastHp, ref _lastMaxHp);
                UpdateBar(_mp, _mpFill, _mpTrack, member.Mp, member.MaxMp, ref _lastMp, ref _lastMaxMp);

            }
            private static void UpdateBar(Text label, RectTransform fill, RectTransform track, int value, int max, ref int previous, ref int previousMax)
            {
                if (value == previous && max == previousMax) return;
                previous = value; previousMax = max;
                label.text = $"{value} / {max}";
                fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, max > 0 ? track.rect.width * Mathf.Clamp01((float)value / max) : 0);

            }
        }
    }
}
using Game.Core;
using Game.Gameplay.Player;
using Game.Gameplay.Inventory;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Game.UI
{
    public sealed class DialogueView : MonoBehaviour
    {
        private readonly Text[] _choices = new Text[3];
        private Font _font;
        private HudWindowSkin _skin;
        private GroceryShopView _shop;
        private GameObject _shopButton;
        private Text _speaker, _line, _advance;
        private BackpackLauncher _bag;
        private CharacterLauncher _character;
        private DialogueSession _session;
        private DialogueVoicePlayer _voice;
        private float _start, _deadline;
        private NetworkPlayerInventory _player;
        private int _actorId, _reply, _objectiveVersion;
        private MapleConfig.DialogueConfig.DialogueOption _pending;
        private int _shown, _enteredFrame;

        internal void Build(Font font, BackpackLauncher bag, CharacterLauncher character)
        {
            _font = font;
            _bag = bag;
            _character = character;
            _voice = new DialogueVoicePlayer(gameObject);
            _skin = GetComponentInParent<HudWindowSkin>(true);
            _skin.Frame(GetComponent<Image>());
            _skin.Emblem(transform, _skin.Chat);
            var line = new GameObject("Divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            line.gameObject.layer = gameObject.layer;
            line.rectTransform.SetParent(transform, false);
            line.rectTransform.sizeDelta = new Vector2(706, 2);
            line.rectTransform.anchoredPosition = new Vector2(0, 117);
            line.raycastTarget = false;
            _skin.Divider(line);
            _speaker = Label(transform, 26, 606, 44, 147);
            _speaker.alignment = TextAnchor.MiddleLeft;
            _speaker.color = new Color(1, 0.84f, 0.49f);
            _line = Label(transform, 22, 686, 86, 70);
            _line.alignment = TextAnchor.MiddleLeft;
            _line.supportRichText = false;
            for (int i = 0; i < _choices.Length; i++)
            {
                int index = i;
                _choices[i] = Control(686, 0, 2 - i * 48, () => Select(index));
            }
            Control(174, -256, -149, Close).text = "离开  [Esc]";
            var browse = Control(214, -10, -149, OpenShop);
            _skin.Active(browse.transform.parent.GetComponent<Image>());
            browse.color = new Color32(62, 37, 20, 255);
            browse.text = "浏览商品";
            _shopButton = browse.transform.parent.gameObject;
            _advance = Control(210, 238, -149, Advance);
        }

        private Text Label(Transform parent, int size, float width, float height, float y)
        {
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.rectTransform.anchoredPosition = new Vector2(0, y);
            text.gameObject.layer = gameObject.layer;
            text.color = new Color32(255, 239, 210, 255);
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 14;
            text.font = _font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private Text Control(float width, float x, float y, UnityEngine.Events.UnityAction action)
        {
            var box = new GameObject("Choice", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(transform, false);
            box.rectTransform.sizeDelta = new Vector2(width, 40);
            box.rectTransform.anchoredPosition = new Vector2(x, y);
            box.gameObject.layer = gameObject.layer;
            _skin.Button(box);
            WindowButton.Bind(box.transform, action);
            return Label(box.transform, 19, width - 8, 40, 0);
        }

        private void OpenShop()
        {
            if (_actorId != GroceryShop.MerchantId || _pending is not null ||
                !_player || !_player.QuestReady || (_shop && _shop.gameObject.activeSelf)) return;
            _voice.Stop();
            if (!_shop) _shop = GroceryShopView.Create(transform, _font);
            _shop.Open(_player);
        }

        internal void Begin(int id, int actorId, NetworkPlayerInventory player)
        {
            _player = player;
            _actorId = actorId;
            _shopButton.SetActive(actorId == GroceryShop.MerchantId);
            _session = new DialogueSession(Services.Get<IConfigService>().Tables,
                Application.systemLanguage == SystemLanguage.English);
            Enter(player && player.QuestReady ? _session.OpeningNode(id, actorId, player.QuestStates, CanSubmit) : id);
        }

        private void RefreshChoices(int id)
        {
            _objectiveVersion = _player && _player.QuestReady ? _player.ObjectiveVersion : 0;
            _session.Enter(id, _bag && _bag.isActiveAndEnabled, _character && _character.isActiveAndEnabled,
                _player && _player.QuestReady ? _player.QuestStates : (ulong?)null, _actorId, CanSubmit);
        }

        private bool CanSubmit(int id) => _player && _player.QuestReady && _player.CanSubmit(id);

        private void Enter(int id)
        {
            RefreshChoices(id);
            _speaker.text = _session.Speaker;
            _line.text = string.Empty;
            _shown = 0;
            _start = Time.unscaledTime;
            _enteredFrame = Time.frameCount;
            foreach (var choice in _choices) choice.transform.parent.gameObject.SetActive(false);
            _advance.transform.parent.gameObject.SetActive(true);
            _advance.text = "显示全文  [空格]";
            _voice.Play(_session.Voice);
        }

        private void LateUpdate()
        {
            if (_shop && _shop.gameObject.activeSelf) return;
            if (_session == null || _enteredFrame == Time.frameCount) return;
            if (_pending is not null)
            {
                if (!_player || !_player.QuestReady) { Close(); return; }
                if (_reply == _player.QuestReply && Time.unscaledTime < _deadline) return;
                var request = _pending;
                _pending = null;
                if (!QuestRules.Matches(request.Condition, QuestRules.Read(_player.QuestStates, request.QuestId)))
                    Enter(request.NextId);
                else
                {
                    Reveal();
                    _line.text = _reply != _player.QuestReply && _player.IsRewardFull
                        ? "背包空间不足或金币已达上限，奖励尚未领取。"
                        : "未确认任务进度，请靠近 NPC 后重试。";
                }
                return;
            }
            if (_player && _player.QuestReady && _objectiveVersion != _player.ObjectiveVersion)
            {
                RefreshChoices(_session.NodeId);
                if (_shown >= _session.Line.Length) Reveal();
            }
            if (!Services.Get<IInputContextStack>().IsAllowed(InputCapability.Submit)) return;
            var keys = Keyboard.current;
            if (keys != null && keys.spaceKey.wasPressedThisFrame)
            {
                Advance();
                return;
            }
            if (_shown < _session.Line.Length)
            {
                int count = Mathf.Min(_session.Line.Length, Mathf.FloorToInt((Time.unscaledTime - _start) * 28));
                if (count == _session.Line.Length) Reveal();
                else if (count > _shown)
                {
                    _shown = count;
                    _line.text = _session.Line.Substring(0, count);
                }
                return;
            }
            if (keys == null) return;
            if (keys.digit1Key.wasPressedThisFrame) Select(0);
            else if (keys.digit2Key.wasPressedThisFrame) Select(1);
            else if (keys.digit3Key.wasPressedThisFrame) Select(2);
        }

        private void Reveal()
        {
            _enteredFrame = Time.frameCount;
            _line.text = _session.Line;
            _shown = _session.Line.Length;
            int count = _session.Choices.Count;
            for (int i = 0; i < count; i++)
            {
                _choices[i].text = $"[{i + 1}]   " + _session.Text(_session.Choices[i].TextId);
                _choices[i].transform.parent.gameObject.SetActive(true);
            }
            _advance.transform.parent.gameObject.SetActive(count == 0);
            _advance.text = _session.NextId == 0 ? "结束对话  [空格]" : "继续  [空格]";
        }

        private void Advance()
        {
            if (_shown < _session.Line.Length) Reveal();
            else if (_session.Choices.Count == 0)
            {
                if (_session.NextId == 0) Close();
                else Enter(_session.NextId);
            }
        }

        private void Select(int index)
        {
            if (_session == null || _pending is not null || index >= _session.Choices.Count || _shown < _session.Line.Length) return;
            var option = _session.Choices[index];
            if (option.Action == "Next") Enter(option.NextId);
            else if (option.QuestId != 0)
            {
                if (!_player || !_player.QuestReady) { Close(); return; }
                _pending = option;
                _reply = _player.QuestReply;
                _deadline = Time.unscaledTime + 5;
                foreach (var choice in _choices) choice.transform.parent.gameObject.SetActive(false);
                _line.text = "正在确认任务进度…";
                _player.RequestQuest(option.Id);
            }
            else
            {
                Close();
                if (option.Action == "Backpack") _bag.Open();
                else if (option.Action == "Character") _character.Open();
            }
        }

        private void Close() => gameObject.SetActive(false);

        private void OnDisable()
        {
            if (_shop) _shop.gameObject.SetActive(false);
            _voice?.Stop();
            _session = null;
            _pending = null;
            _player = null;
        }
    }
}

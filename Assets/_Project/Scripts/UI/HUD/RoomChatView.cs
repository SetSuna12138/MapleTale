using System.Text;
using Game.Core;
using Game.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class RoomChatView : MonoBehaviour
    {
        private enum Channel { All, Team, System }
        private readonly Text[] _tabs = new Text[3];
        private RectTransform _selectedChannel;
        private readonly StringBuilder _lines = new();
        private Text _history, _hint, _send;
        private ScrollRect _scroll;
        private TMP_InputField _field;
        private TMP_FontAsset _font;
        private Channel _channel;
        private RoomChat _chat;
        private IInputContextStack _input;
        private InputContextHandle _typing;
        private bool _editing;
        private int _lastSubmitFrame = -1;

        private void Awake()
        {
            _selectedChannel = (RectTransform)transform.Find("Selected Channel");
            string[] labels = { "全部", "组队", "系统" };
            for (int i = 0; i < labels.Length; i++)
            {
                var channel = (Channel)i;
                var tab = transform.Find("Tab " + i).GetComponent<Text>();
                _tabs[i] = tab;
                tab.text = labels[i];
                tab.raycastTarget = true;
                var button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = tab;
                ButtonSound.Attach(button, UISound.Tab);
                button.onClick.AddListener(() => SelectChannel(channel));
            }

            _history = transform.Find("Message 0").GetComponent<Text>();
            transform.Find("Message 1").gameObject.SetActive(false);
            transform.Find("Message 2").gameObject.SetActive(false);
            var viewport = Box(transform, "聊天记录", 16, -49, 406, 102);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 26;
            _scroll.viewport = viewport;
            _history.rectTransform.SetParent(viewport, false);
            _history.rectTransform.anchoredPosition = Vector2.zero;
            _history.horizontalOverflow = HorizontalWrapMode.Wrap;
            _history.verticalOverflow = VerticalWrapMode.Overflow;
            _history.resizeTextForBestFit = false;
            _history.supportRichText = true;
            _history.alignment = TextAnchor.UpperLeft;
            _history.color = Color.white;
            _history.raycastTarget = false;
            _scroll.content = _history.rectTransform;

            _hint = transform.Find("Hint").GetComponent<Text>();
            _hint.raycastTarget = false;
            var slot = transform.Find("Input Slot").GetComponent<Image>();
            var input = Box(slot.transform, "组队输入", 6, 0, 326, 39);
            input.gameObject.SetActive(false);
            var background = input.gameObject.AddComponent<Image>();
            background.color = Color.clear;
            var area = Box(input, "Viewport", 41, 0, 279, 39);
            area.gameObject.AddComponent<RectMask2D>();
            var label = Box(area, "Value", 0, 0, area.sizeDelta.x, 39).gameObject.AddComponent<TextMeshProUGUI>();
            _font = TMP_FontAsset.CreateFontAsset(_hint.font);
            label.font = _font ? _font : TMP_Settings.defaultFontAsset;
            label.fontSize = 18;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = false;
            _field = input.gameObject.AddComponent<TMP_InputField>();
            _field.targetGraphic = background;
            _field.textViewport = area;
            _field.textComponent = label;
            _field.richText = false;
            _field.characterLimit = RoomChat.Limit;
            _field.lineType = TMP_InputField.LineType.SingleLine;
            _field.onSelect.AddListener(_ => BeginTyping());
            _field.onDeselect.AddListener(_ => EndTyping());
            _field.onValueChanged.AddListener(_ => UpdateHint());
            _field.onSubmit.AddListener(_ => Submit());
            input.gameObject.SetActive(true);
            _send = Box(slot.transform, "发送", 334, 0, 76, 39).gameObject.AddComponent<Text>();
            _send.font = _hint.font;
            _send.fontSize = 18;
            _send.text = "发送";
            _send.color = new Color(1, .82f, .47f);
            _send.alignment = TextAnchor.MiddleCenter;
            var send = _send.gameObject.AddComponent<Button>();
            send.targetGraphic = _send;
            ButtonSound.Attach(send);
            send.onClick.AddListener(Submit);
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.gameObject.layer = parent.gameObject.layer;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.up;
            box.anchoredPosition = new Vector2(x, y);
            box.sizeDelta = new Vector2(w, h);
            return box;
        }

        private void OnEnable()
        {
            _input = Services.Get<IInputContextStack>();
            if (Services.TryGet(out _chat)) _chat.Changed += Refresh;
            SelectChannel(Channel.All);
        }

        private void OnDisable()
        {
            if (_chat != null) _chat.Changed -= Refresh;
            _chat = null;
            EndTyping();
            if (_field) _field.SetTextWithoutNotify("");
        }

        private void OnDestroy()
        {
            if (_font) Destroy(_font);
        }

        private void SelectChannel(Channel channel)
        {
            EndTyping();
            _channel = channel;
            _selectedChannel.anchoredPosition = _tabs[(int)channel].rectTransform.anchoredPosition;
            for (int i = 0; i < _tabs.Length; i++)
                _tabs[i].color = i == (int)channel ? new Color(.19f, .11f, .05f) : Color.white;
            _field.gameObject.SetActive(channel != Channel.System);
            _send.gameObject.SetActive(channel != Channel.System);
            UpdateHint();
            Refresh();
        }

        private void UpdateHint()
        {
            _hint.text = _channel == Channel.System ? "系统播报 · 只读" :
                _editing || _field.text.Length > 0 ? "" : "组队发言…  [Enter]";
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || _lastSubmitFrame == Time.frameCount || _channel == Channel.System || _editing || _field.isFocused ||
                !_input.IsAllowed(InputCapability.Shortcut)) return;
            if (!keys.enterKey.wasPressedThisFrame && !keys.numpadEnterKey.wasPressedThisFrame) return;
            var current = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (current && current.GetComponentInParent<Selectable>()) return;
            _field.Select();
            _field.ActivateInputField();
        }

        private void BeginTyping()
        {
            if (_editing) return;
            _editing = true;
            _typing = _input.Push(UIInputContexts.Modal(Cancel));
            UpdateHint();
        }

        private bool Cancel()
        {
            _field.DeactivateInputField();
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject == _field.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            EndTyping();
            return true;
        }

        private void EndTyping()
        {
            if (!_editing) return;
            _editing = false;
            _input.Remove(_typing);
            UpdateHint();
        }

        private void Submit()
        {
            if (_input == null || !_input.IsAllowed(InputCapability.Submit)) return;
            if (_channel == Channel.System || _chat == null || _lastSubmitFrame == Time.frameCount) return;
            _lastSubmitFrame = Time.frameCount;
            if (_chat.Send(_field.text)) _field.text = "";
            Cancel();
        }

        private void Refresh()
        {
            _lines.Clear();
            if (_chat != null)
            {
                var list = _chat.History;
                for (int i = 0; i < list.Count; i++)
                {
                    var line = list[i];
                    if ((_channel == Channel.Team && line.System) ||
                        (_channel == Channel.System && !line.System)) continue;
                    if (_lines.Length > 0) _lines.Append('\n');
                    _lines.Append(line.System ? "<color=#FFD183>[系统]</color> " : "<color=#A4E2FF>[组队]</color> ");
                    _lines.Append(line.Message);
                }
            }
            _history.text = _lines.Length == 0 ?
                (_channel == Channel.System ? "暂无系统播报" : "暂无聊天消息") : _lines.ToString();
            float height = Mathf.Max(102, _history.preferredHeight);
            _history.rectTransform.sizeDelta = new Vector2(400, height);
            _scroll.StopMovement();
            _history.rectTransform.anchoredPosition = new Vector2(0, height - 102);
        }
    }
}

using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class AccountEntryView : MonoBehaviour
    {
        private const string Remember = "MapleTale.RememberedAccount";
        private static readonly Color Gold = new Color32(245, 206, 134, 255);
        private static readonly Color Ink = new Color32(57, 32, 14, 255);
        private HudWindowSkin _skin;
        private EntryMenuView _menu;
        private IAccountService _accounts;
        private GameObject _title, _rooms, _root;
        private RectTransform _card;
        private Font _font;
        private TMP_FontAsset _inputFont;
        private Text _message;
        private bool _working, _remember;
        private int _page;

        private void Close()
        {
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_inputFont && _inputFont != TMP_Settings.defaultFontAsset) Destroy(_inputFont);
        }

        private void Start()
        {
            _menu = GetComponent<EntryMenuView>();
            _accounts = Services.Get<IAccountService>();
            _title = transform.Find("Title Panel").gameObject;
            _rooms = transform.Find("Rooms Panel").gameObject;
            _skin = GetComponentInChildren<HudWindowSkin>(true);
            StyleRooms();
            _font = _rooms.GetComponentInChildren<Text>(true).font;
            _remember = PlayerPrefs.HasKey(Remember);
            foreach (var button in _title.GetComponentsInChildren<Button>(true))
            {
                var click = button.onClick;
                for (int i = 0; i < click.GetPersistentEventCount(); i++)
                {
                    if (click.GetPersistentTarget(i) != _menu ||
                        click.GetPersistentMethodName(i) != nameof(EntryMenuView.ShowRooms)) continue;
                    click.SetPersistentListenerState(i, UnityEventCallState.Off);
                    click.AddListener(Open);
                }
            }
            foreach (var button in _rooms.GetComponentsInChildren<Button>(true))
                if (button.name == "Back") button.onClick.AddListener(() =>
                {
                    if (_title.activeSelf && _accounts.Username != null) Open();
                });
        }

        private void StyleRooms()
        {
            var card = _rooms.transform.Find("Room Card");
            _skin.Frame(card.GetComponent<Image>());
            var rule = card.Find("Gold Rule").GetComponent<Image>();
            _skin.Divider(rule);
            rule.rectTransform.anchorMin = rule.rectTransform.anchorMax = new Vector2(.5f, 1);
            rule.rectTransform.pivot = new Vector2(.5f, .5f);
            rule.rectTransform.anchoredPosition = new Vector2(0, -116);
            rule.rectTransform.sizeDelta = new Vector2(448, 4);
            var field = card.Find("Join Code Field");
            _skin.Row(field.GetComponent<Image>());
            _skin.Panel(field.Find("InputField (TMP)").GetComponent<Image>());
            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                var face = button.transform.Find("Button Face").GetComponent<Image>();
                button.GetComponent<Image>().enabled = false;
                face.enabled = true;
                face.raycastTarget = true;
                button.targetGraphic = face;
                bool primary = button.name == "Create Room";
                if (primary) _skin.Active(face);
                else _skin.Button(face);
                button.transform.Find("Label").GetComponent<Graphic>().color = primary ? Ink : Gold;
            }
        }

        private void Open()
        {
            if (_working) return;
            try
            {
                if (!_root)
                {
                    _root = new GameObject("Account", typeof(RectTransform));
                    _root.SetActive(false);
                    var rt = (RectTransform)_root.transform;
                    rt.SetParent(transform, false);
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                    _root.AddComponent<Image>().color = new Color(0, .04f, .04f, .38f);
                    _root.AddComponent<UIPanel>().ConfigureAccount();
                }
                if (!_inputFont) _inputFont = TMP_FontAsset.CreateFontAsset(_font);
                if (!_inputFont) _inputFont = TMP_Settings.defaultFontAsset;
                if (_accounts.Username == null) Login(false, PlayerPrefs.GetString(Remember));
                else Characters();
                _root.SetActive(true);
                _title.SetActive(false);
                _rooms.SetActive(false);
            }
            catch (Exception error)
            {
                if (_root) _root.SetActive(false);
                _menu.ShowTitle();
                Game.Foundation.Log.Error("[Account] Cannot open account panel: " + error);
            }
        }

        private void Page(string heading, string sub)
        {
            if (_card)
            {
                _card.gameObject.SetActive(false);
                Destroy(_card.gameObject);
            }
            _card = Box(_root.transform, "Panel", 0, 0, 640, 640);
            _skin.Frame(_card.gameObject.AddComponent<Image>());
            _skin.Divider(Box(_card, "Divider", 0, 230, 540, 4).gameObject.AddComponent<Image>());
            Label(heading, 0, 260, 540, 38, Gold);
            Label(sub, 0, 206, 610, 19, Color.white);
            _message = Label("", 0, -267, 610, 18, Gold);
        }

        private void Login(bool register, string user)
        {
            Page(register ? "创建本地账号" : "登录枫木村", "账号仅在本机使用    ·    请使用独立密码");
            var name = Field("账号", 131, 24, false);
            name.text = user;
            var pass = Field("密码", 58, 128, true);
            var again = register ? Field("确认密码", -15, 128, true) : null;
            if (!register)
            {
                Text remember = null;
                string Caption() => _remember ? "记住账号（已选）" : "记住账号";
                remember = ActionButton(Caption(), 0, -25, 280, false, () =>
                {
                    _remember = !_remember;
                    remember.text = Caption();
                    if (!_remember) { PlayerPrefs.DeleteKey(Remember); PlayerPrefs.Save(); }
                });
            }
            Label("账号 3–24 位，可用中文、字母、数字和下划线。密码至少 8 位。", 0, -91, 605, 17, Gold);
            ActionButton(register ? "确认注册" : "登录", 0, -148, 510, true,
                () => Submit(name, pass, again));
            ActionButton(register ? "返回登录" : "注册账号", -132, -215, 246, false,
                () => Login(!register, name.text));
            ActionButton("返回标题", 132, -215, 246, false, () =>
            {
                pass.text = "";
                if (again) again.text = "";
                Close();
                _menu.ShowTitle();
            });
        }

        private async void Submit(TMP_InputField user, TMP_InputField pass, TMP_InputField again)
        {
            if (_working) return;
            if (again && pass.text != again.text) { _message.text = "两次密码不一致。"; return; }
            string name = user.text, password = pass.text;
            pass.text = "";
            if (again) again.text = "";
            _working = true;
            _message.text = "正在处理，请稍候…";
            _card.gameObject.AddComponent<CanvasGroup>().interactable = false;
            try
            {
                if (again)
                {
                    await _accounts.RegisterAsync(name, password);
                    if (!this) return;
                    Login(false, name);
                    _message.text = "注册成功，请输入密码登录。";
                }
                else
                {
                    await _accounts.LoginAsync(name, password);
                    if (!this) return;
                    if (_remember) PlayerPrefs.SetString(Remember, _accounts.Username);
                    else PlayerPrefs.DeleteKey(Remember);
                    PlayerPrefs.Save();
                    _page = 0;
                    Characters();
                }
            }
            catch (Exception e) { if (this) Error(e); }
            finally
            {
                _working = false;
                if (this && _card && _card.TryGetComponent<CanvasGroup>(out var group))
                    Destroy(group);
            }
        }

        private void Characters()
        {
            var list = _accounts.Characters();
            int pages = Mathf.Max(1, (list.Count + 3) / 4);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            Page("选择角色", $"{_accounts.Username}    ·    本机主场等级    ·    {_page + 1} / {pages}");
            for (int i = 0; i < 4 && _page * 4 + i < list.Count; i++)
            {
                var role = list[_page * 4 + i];
                ActionButton($"{role.Name}     Lv.{role.Level}    {role.Profession}      进入", 0, 132 - i * 71, 548, true,
                    () =>
                    {
                        _accounts.Select(role.Id);
                        Close();
                        _menu.ShowRooms();
                        _menu.SetStatus($"当前角色    {role.Name}");
                    });
            }
            if (list.Count == 0) Label("还没有角色，先创建一位冒险者吧。", 0, 45, 540, 23, Gold);
            if (_page > 0) ActionButton("上一页", -202, -146, 144, false, () => { _page--; Characters(); });
            if (_page + 1 < pages) ActionButton("下一页", 202, -146, 144, false, () => { _page++; Characters(); });
            ActionButton("创建角色", 0, -146, 224, true, Create);
            ActionButton("切换账号", 0, -214, 224, false, () =>
            {
                _accounts.Logout();
                Login(false, PlayerPrefs.GetString(Remember));
            });
        }

        private void Create()
        {
            Page("创建角色", "冒险者    ·    角色名 1–12 个字符");
            var name = Field("角色名", 98, 12, false);
            Label(_accounts.IsFirstCharacter() ? "首个角色将继承本机已有的房主和访客进度。" :
                "新角色拥有独立的背包、金币、等级与任务进度。", 0, 5, 590, 20, Gold);
            ActionButton("创建", 0, -110, 470, true, () =>
            {
                _accounts.CreateCharacter(name.text);
                _page = (_accounts.Characters().Count - 1) / 4;
                Characters();
            });
            ActionButton("返回", 0, -184, 470, false, Characters);
        }

        private void Try(Action action)
        {
            try { if (!_working) action(); }
            catch (Exception e) { Error(e); }
        }

        private void Error(Exception e)
        {
            UISounds.Queue(UISound.Error);
            if (!_message || !_message.gameObject.activeInHierarchy) Login(false, "");
            _message.text = e is ArgumentException ? e.Message : "账号数据库读取失败，请检查控制台。";
            if (!(e is ArgumentException)) Game.Foundation.Log.Error("[Account] " + e.Message);
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        private Text Label(string text, float x, float y, float width, int size, Color color)
        {
            var label = Box(_card, "Label", x, y, width, 54).gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.text = text;
            return label;
        }

        private Text ActionButton(string text, float x, float y, float width, bool primary, Action action)
        {
            var rt = Box(_card, text, x, y, width, 54);
            var image = rt.gameObject.AddComponent<Image>();
            if (primary) _skin.Active(image);
            else _skin.Button(image);
            var button = rt.gameObject.AddComponent<Button>();
            ButtonSound.Attach(button, primary ? UISound.Confirm : UISound.Click);
            button.targetGraphic = image;
            button.onClick.AddListener(() => Try(action));
            var label = Label(text, 0, 0, width - 8, 22, primary ? Ink : Gold);
            label.transform.SetParent(rt, false);
            return label;
        }

        private TMP_InputField Field(string caption, int y, int limit, bool password)
        {
            Label(caption, -192, y, 126, 22, Gold);
            var rt = Box(_card, caption, 68, y, 374, 54);
            rt.gameObject.SetActive(false);
            var image = rt.gameObject.AddComponent<Image>();
            _skin.Row(image);
            var area = Box(rt, "Viewport", 0, 0, 344, 48);
            area.gameObject.AddComponent<RectMask2D>();
            var label = Box(area, "Value", 0, 0, 344, 48).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _inputFont;
            label.fontSize = 22;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.richText = false;
            var field = rt.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.textViewport = area;
            field.textComponent = label;
            field.richText = false;
            field.characterLimit = limit;
            field.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            rt.gameObject.SetActive(true);
            return field;
        }
    }
}

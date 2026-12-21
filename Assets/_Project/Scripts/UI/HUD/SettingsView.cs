using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class SettingsView : MonoBehaviour
    {
        private static readonly Color Gold = new Color32(246, 199, 119, 255);
        private static readonly Color Cream = new Color32(248, 232, 206, 255);
        private HudWindowSkin _skin;
        private readonly List<Vector2Int> _sizes = new();
        private readonly Text[] _values = new Text[5];
        private Font _font;
        private Text _notice, _applyLabel, _copyLabel;
        private static readonly string[] VolumeNames = { "主音量", "音乐", "环境", "战斗", "动作", "界面", "语音", "剧情演出" };
        private readonly Slider[] _volumes = new Slider[VolumeNames.Length];
        private readonly Text[] _volumeLabels = new Text[VolumeNames.Length];
        private RectTransform _graphicsPage, _audioPage;
        private Button _graphicsTab, _audioTab;
        private IAudioService _audio;
        private string[] _qualities;
        private int _size, _quality, _rate, _sync, _seconds;
        private bool _windowed, _preview;
        private Vector2Int _oldSize;
        private FullScreenMode _oldMode;
        private float _deadline;
        private FullScreenMode Mode => _windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;

        internal void Build(Text code, Button leave, HudWindowSkin skin)
        {
            _skin = skin;
            _font = code.font;
            var background = GetComponent<Image>();
            skin.Frame(background);
            background.raycastTarget = true;
            skin.Emblem(transform, skin.Gear);
            Label("设置", 90, 14, 220, 52, 36, Cream, TextAnchor.MiddleLeft);
            ActionButton("×", 704, 18, 44, Close);
            Line(79);

            _graphicsTab = ActionButton("画面", 238, 18, 144, () => { SelectPage(false); UISounds.Queue(UISound.Tab); });
            _audioTab = ActionButton("声音", 398, 18, 144, () => { SelectPage(true); UISounds.Queue(UISound.Tab); });
            _graphicsPage = CreatePage("Graphics");
            _audioPage = CreatePage("Audio");
            for (int i = 0; i < VolumeNames.Length; i++) BuildVolume(i);
            Label("音量调整即时生效", 34, 456, 512, 44, 17, Cream, TextAnchor.MiddleLeft, _audioPage);
            ActionButton("恢复默认音量", 562, 456, 186, ResetVolumes, _audioPage);
            BuildGraphics();
            BuildRoom(code, leave);
        }

        private RectTransform CreatePage(string name)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private void SelectPage(bool audio)
        {
            if (_preview) return;
            _graphicsPage.gameObject.SetActive(!audio);
            _audioPage.gameObject.SetActive(audio);
            _skin.Active((audio ? _audioTab : _graphicsTab).image);
            _skin.Button((audio ? _graphicsTab : _audioTab).image);
            Color dark = new Color32(55, 32, 15, 255);
            _graphicsTab.GetComponentInChildren<Text>(true).color = audio ? Cream : dark;
            _audioTab.GetComponentInChildren<Text>(true).color = audio ? dark : Cream;
            if (audio) ReadVolumes();
        }

        private void BuildVolume(int index)
        {
            float y = 89 + index * 45;
            Label(VolumeNames[index], 34, y, 150, 40, 21, Cream, TextAnchor.MiddleLeft, _audioPage);
            _volumeLabels[index] = Label("", 648, y, 100, 40, 21, Gold, parent: _audioPage);
            var track = ImageAt(VolumeNames[index], _audioPage, 210, y + 2, 418, 36, Color.white);
            _skin.Row(track);
            track.raycastTarget = true;
            var fill = ImageAt("Fill", track.transform, 0, 0, 370, 40, Color.white);
            _skin.Active(fill);
            var handle = ImageAt("Handle", track.transform, 0, 0, 14, 40, Color.white);
            _skin.Button(handle);
            fill.rectTransform.anchorMin = handle.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = handle.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.pivot = handle.rectTransform.pivot = Vector2.one * .5f;
            fill.rectTransform.sizeDelta = Vector2.zero;
            handle.rectTransform.sizeDelta = new Vector2(14, 0);
            fill.rectTransform.anchoredPosition = handle.rectTransform.anchoredPosition = Vector2.zero;
            var slider = _volumes[index] = track.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(value =>
            {
                _audio.SetVolume((AudioBus)index, value / 100f);
                _volumeLabels[index].text = $"{value:0}%";
            });
        }

        private void ReadVolumes()
        {
            _audio = Services.Get<IAudioService>();
            for (int i = 0; i < _volumes.Length; i++)
            {
                int value = Mathf.RoundToInt(_audio.GetVolume((AudioBus)i) * 100);
                _volumes[i].SetValueWithoutNotify(value);
                _volumeLabels[i].text = $"{value}%";
            }
        }

        private void ResetVolumes()
        {
            _audio.ResetVolumes();
            UISounds.Queue(UISound.Confirm);
            ReadVolumes();
        }

        private void BuildGraphics()
        {
            string[] names = { "分辨率", "显示模式", "画面质量", "帧率上限", "垂直同步" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                float y = 104 + i * 72;
                _skin.Row(ImageAt("Value", _graphicsPage, 318, y, 370, 44, Color.white));
                Label(names[i], 34, y, 202, 44, 21, Cream, TextAnchor.MiddleLeft, _graphicsPage);
                ActionButton("<", 258, y, 58, () => Change(index, -1), _graphicsPage);
                _values[i] = Label("", 320, y, 366, 44, 21, Gold, parent: _graphicsPage);
                ActionButton(">", 690, y, 58, () => Change(index, 1), _graphicsPage);
            }
            _notice = Label("", 34, 456, 512, 48, 17, Cream, TextAnchor.MiddleLeft, _graphicsPage);
            var apply = ActionButton("应用设置", 562, 456, 186, Apply, _graphicsPage);
            _applyLabel = apply.GetComponentInChildren<Text>(true);
            _skin.Active(apply.image);
            _applyLabel.color = new Color32(55, 32, 15, 255);
        }

        private void BuildRoom(Text code, Button leave)
        {
            Line(523);
            Label("当前房间", 34, 535, 222, 44, 22, Gold, TextAnchor.MiddleLeft);
            Label("房间码", 34, 595, 116, 48, 20, Cream, TextAnchor.MiddleLeft);
            Place(code.rectTransform, 144, 595, 164, 48);
            code.fontSize = 22;
            code.alignment = TextAnchor.MiddleLeft;
            _copyLabel = ActionButton("复制", 314, 597, 100, () =>
            {
                GUIUtility.systemCopyBuffer = code.text;
                _copyLabel.text = "已复制";
            }).GetComponentInChildren<Text>(true);
            Place((RectTransform)leave.transform, 438, 595, 310, 49);
            leave.GetComponent<Image>().color = Color.clear;
            _skin.Button(leave.image);
            leave.image.color = new Color(1f, .69f, .61f);
        }

        private void OnEnable()
        {
            _copyLabel.text = "复制";
            SelectPage(false);
            ReadGraphics();
        }

        private void ReadGraphics(bool restoring = false)
        {
            if (!restoring)
            {
                _oldSize = new Vector2Int(Screen.width, Screen.height);
                _oldMode = Screen.fullScreenMode;
            }
            _windowed = _oldMode == FullScreenMode.Windowed;
            _sizes.Clear();
            foreach (var resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (size.x >= 800 && size.y >= 600 && !_sizes.Contains(size)) _sizes.Add(size);
            }
            if (!_sizes.Contains(_oldSize)) _sizes.Add(_oldSize);
            _size = _sizes.IndexOf(_oldSize);
            _qualities = QualitySettings.names;
            _quality = QualitySettings.GetQualityLevel();
            _rate = Mathf.Max(0, Array.IndexOf(ClientSettings.FrameRates, Application.targetFrameRate));
            _sync = QualitySettings.vSyncCount;
            _applyLabel.text = "应用设置";
            _notice.text = Application.isEditor ? "分辨率与显示模式请在独立客户端验证" : "画面调整后请应用";
            Refresh();
        }

        private void Change(int index, int step)
        {
            if (_preview) return;
            int Cycle(int value, int count) => (value + step + count) % count;
            switch (index)
            {
                case 0: _size = Cycle(_size, _sizes.Count); break;
                case 1: _windowed = !_windowed; break;
                case 2: _quality = Cycle(_quality, _qualities.Length); break;
                case 3:
                    _sync = 0;
                    _rate = Cycle(_rate, ClientSettings.FrameRates.Length);
                    break;
                case 4: _sync = _sync == 0 ? 1 : 0; break;
            }
            _notice.text = Application.isEditor && index < 2 ? "分辨率与显示模式请在独立客户端验证" : "点击应用设置以保存画面调整";
            Refresh();
        }

        private void Refresh()
        {
            var size = _sizes[_size];
            int fps = ClientSettings.FrameRates[_rate];
            _values[0].text = $"{size.x} × {size.y}";
            _values[1].text = _windowed ? "窗口" : "无边框全屏";
            _values[2].text = _qualities[_quality] switch { "Mobile" => "性能", "PC" => "高画质", var name => name };
            _values[3].text = _sync > 0 ? "跟随垂直同步" : fps < 0 ? "不限" : $"{fps} FPS";
            _values[4].text = _sync > 0 ? "开启" : "关闭";
        }

        private void Apply()
        {
            bool displayChange = _sizes[_size] != _oldSize || Mode != _oldMode;
            if (!Application.isEditor && !_preview && displayChange)
            {
                _preview = true;
                _audioTab.interactable = false;
                _deadline = Time.unscaledTime + 15;
                _seconds = 0;
                _applyLabel.text = "保留设置";
                ClientSettings.SetDisplay(_sizes[_size], Mode);
                return;
            }
            _preview = false;
            _audioTab.interactable = true;
            ClientSettings.SaveGraphics(_quality, ClientSettings.FrameRates[_rate], _sync, _sizes[_size], Mode);
            ReadGraphics();
            _notice.text = Application.isEditor && displayChange ? "画质与帧率已保存，显示模式需在客户端调整" : "设置已保存";
        }

        private void LateUpdate()
        {
            var size = ((RectTransform)transform.parent).rect.size;
            transform.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(size.x / 810f, size.y / 712f));
        }

        private void Update()
        {
            if (!_preview) return;
            int seconds = Mathf.CeilToInt(_deadline - Time.unscaledTime);
            if (seconds <= 0)
            {
                Revert();
                ReadGraphics(true);
                _notice.text = "已恢复原显示设置";
                return;
            }
            if (seconds == _seconds) return;
            _seconds = seconds;
            _notice.text = $"请确认显示效果，{seconds} 秒后自动恢复";
        }

        private void Revert()
        {
            if (!_preview) return;
            _preview = false;
            _audioTab.interactable = true;
            ClientSettings.SetDisplay(_oldSize, _oldMode);
        }

        private void OnDisable() => Revert();

        private void Close() => gameObject.SetActive(false);

        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        private T Create<T>(string name, Transform parent, float x, float y, float w, float h, Color color) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            var graphic = go.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        private Image ImageAt(string name, Transform parent, float x, float y, float w, float h, Color color)
            => Create<Image>(name, parent, x, y, w, h, color);

        private void Line(float y) => _skin.Divider(ImageAt("Divider", transform, 32, y, 716, 2, Color.white));

        private Text Label(string value, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, Transform parent = null)
        {
            var label = Create<Text>("Label", parent ? parent : transform, x, y, w, h, color);
            label.font = _font;
            label.fontSize = size;
            label.alignment = align;
            label.text = value;
            return label;
        }

        private Button ActionButton(string value, float x, float y, float w, UnityAction click, Transform parent = null)
        {
            var image = ImageAt(value, parent ? parent : transform, x, y, w, 44, Color.white);
            _skin.Button(image);
            Label(value, 0, 0, w, 44, value == "×" ? 30 : 20, Cream, parent: image.transform);
            return WindowButton.Bind(image.transform, click);
        }
    }
}

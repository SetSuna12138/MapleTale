using Game.Core;
using Game.Gameplay.Combat;
using System.Text;
using System.Collections.Generic;
using Game.Core.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class BestiaryView : MonoBehaviour
    {
        private static readonly Color32 Gold = new(241, 190, 110, 255);
        private static readonly Color32 Ink = new(49, 37, 30, 255);
        private static readonly Color32 Dark = new(62, 53, 49, 255);
        private static readonly Color32 Cream = new(255, 240, 213, 255);
        private readonly Image[] _tabs = new Image[2];
        private readonly Image[] _items = new Image[MonsterCatalog.Entries.Length];
        private Transform _content;
        private Font _font;
        private Text _title, _details, _note, _status;
        private RawImage _preview;
        private Transform _stage;
        private Camera _camera;
        private RenderTexture _texture;
        private GameObject _model;
        private int _generation, _selected;
        private float _angle, _focusHeight;
        private bool _boss;
        internal Material Silhouette { private get; set; }
        private BestiaryProgress _journal;
        private Text _summary;

        private void Awake()
        {
            ((RectTransform)transform).sizeDelta = new Vector2(980, 660);
            var title = transform.Find("Header/Title").GetComponent<Text>();
            title.text = "怪物图鉴";
            _font = title.font;
            WindowButton.Bind(transform.Find("Header/ClosePlaceholder"), () => gameObject.SetActive(false));
            _content = transform.Find("Content");
            _tabs[0] = ButtonAt("小怪", 0, 0, 144, 46, () => Filter(false));
            _tabs[1] = ButtonAt("BOSS", 150, 0, 144, 46, () => Filter(true));
            var dots = Services.Get<IRedDotService>();
            RedDotGraphic.Attach(_tabs[0].transform, dots.Register(RedDotKeys.Monsters));
            RedDotGraphic.Attach(_tabs[1].transform, dots.Register(RedDotKeys.Bosses));
            for (int i = 0; i < _items.Length; i++)
            {
                int index = i;
                _items[i] = ButtonAt("条目 " + (i + 1), 0, 64, 294, 54, () => Select(index));
                var entry = MonsterCatalog.Entries[i];
                if (entry.EnemyId > 0)
                    RedDotGraphic.Attach(_items[i].transform, dots.Register(RedDotKeys.Species(entry.EnemyId, entry.Boss)));
            }
            var bg = GraphicAt<Image>("Display", 316, 0, 616, 510);
            bg.color = new Color32(29, 45, 44, 255);
            _title = Label("Name", 330, 10, 588, 44, 28);
            _title.color = Gold;
            _preview = GraphicAt<RawImage>("Model", 441, 58, 366, 314);
            _status = Label("Status", 350, 160, 550, 84, 19);
            ButtonAt("＜", 342, 186, 54, 54, () => Rotate(-45));
            ButtonAt("＞", 852, 186, 54, 54, () => Rotate(45));
            _details = Label("Stats", 328, 376, 592, 63, 20);
            _note = Label("Notes", 332, 444, 584, 48, 18);
            _summary = Label("Discovery", 0, 512, 932, 48, 18);
            _summary.color = Gold;
            _note.resizeTextForBestFit = true;
            _note.resizeTextMinSize = 13;
            _note.resizeTextMaxSize = 18;
            _note.color = new Color32(181, 216, 196, 255);
        }

        private T GraphicAt<T>(string id, float x, float y, float w, float h) where T : Graphic
        {
            var go = new GameObject(id, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(_content, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private Text Label(string id, float x, float y, float w, float h, int size)
        {
            var label = GraphicAt<Text>(id, x, y, w, h);
            label.font = _font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Cream;
            return label;
        }

        private Image ButtonAt(string caption, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
        {
            var image = GraphicAt<Image>(caption, x, y, w, h);
            image.color = Dark;
            var label = Label("Label", 0, 0, w, h, 21);
            label.rectTransform.SetParent(image.transform, false);
            label.text = caption;
            WindowButton.Bind(image.transform, action);
            return image;
        }

        private static void Highlight(Image button, bool selected)
        {
            button.color = selected ? Gold : Dark;
            button.GetComponentInChildren<Text>(true).color = selected ? Ink : Cream;
        }

        private void OnEnable()
        {
            _journal = Services.Get<BestiaryProgress>();
            _journal.Changed += OnDiscovery;
            UpdateList();
            _stage = new GameObject("Bestiary stage").transform;
            _stage.position = new Vector3(0, 5000, 0);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_stage.gameObject, gameObject.scene);
            _camera = new GameObject("Bestiary lens", typeof(Camera)).GetComponent<Camera>();
            _camera.transform.SetParent(_stage, false);
            _camera.cullingMask = 1 << 31;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(29, 45, 44, 255);
            _camera.orthographic = true;
            _camera.farClipPlane = 12;
            _camera.allowHDR = false;
            _camera.useOcclusionCulling = false;
            _texture = new RenderTexture(732, 628, 24);
            _camera.targetTexture = _texture;
            _preview.texture = _texture;
            Filter(_boss);
        }

        private void OnDiscovery(int id)
        {
            UpdateList();
            if (MonsterCatalog.Entries[_selected].EnemyId == id) Select(_selected, true);
        }

        private void UpdateList()
        {
            int seen = 0, defeated = 0, total = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                var entry = MonsterCatalog.Entries[i];
                var stage = _journal.Get(entry.EnemyId);
                if (entry.EnemyId != 0) total++;
                if (stage != Discovery.Unknown) seen++;
                if (stage == Discovery.Defeated) defeated++;
                _items[i].GetComponentInChildren<Text>(true).text = stage == Discovery.Unknown
                    ? $"No. {i + 1:00}     ？？？"
                    : entry.Name + (stage == Discovery.Defeated ? "   ·   已击杀" : "   ·   已遇见");
            }
            _summary.text = $"已投放物种      遭遇  {seen} / {total}          击杀  {defeated} / {total}";
        }

        private static string Drops(int enemyId)
        {
            var tables = Services.Get<IConfigService>().Tables;
            var line = new StringBuilder();
            foreach (var row in tables.TbDrop.DataList)
            {
                if (row.EnemyId != enemyId) continue;
                if (line.Length > 0) line.Append("     ");
                line.Append(tables.TbItem.Get(row.ItemId).Name).Append(" ×").Append(row.MinCount);
                if (row.MaxCount != row.MinCount) line.Append("–").Append(row.MaxCount);
                line.Append($" ({row.Chance / 100f:0.##}%)");
            }
            return line.Length == 0 ? "暂无配置掉落" : "掉落   " + line;
        }

        private void Filter(bool bosses)
        {
            _boss = bosses;
            Highlight(_tabs[0], !bosses);
            Highlight(_tabs[1], bosses);
            int first = -1, count = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                bool visible = MonsterCatalog.Entries[i].Boss == bosses;
                _items[i].gameObject.SetActive(visible);
                if (!visible) continue;
                if (first < 0) first = i;
                _items[i].rectTransform.anchoredPosition = new Vector2(0, -64 - count++ * 63);
            }
            Select(_items[_selected].gameObject.activeSelf ? _selected : first);
        }

        private void Rotate(float step)
        {
            _angle += step;
            float distance = 5;
            Vector3 focus = _stage.position + Vector3.up * _focusHeight;
            _camera.transform.rotation = Quaternion.Euler(12, _angle, 0);
            _camera.transform.position = focus - _camera.transform.forward * distance;
        }

        private async void Select(int index, bool refresh = false)
        {
            if (!refresh && _selected == index && _model) return;
            int ticket = ++_generation;
            Highlight(_items[_selected], false);
            Highlight(_items[index], true);
            _selected = index;
            var entry = MonsterCatalog.Entries[index];
            var enemy = Services.Get<IConfigService>().Tables.TbEnemy.GetOrDefault(entry.EnemyId);
            var stage = _journal.Get(entry.EnemyId);
            bool hidden = stage == Discovery.Unknown;
            _camera.backgroundColor = hidden ? new Color32(108, 132, 124, 255) : new Color32(29, 45, 44, 255);
            _title.text = hidden ? "未发现" : enemy is null ? entry.Name : enemy.Name;
            if (stage == Discovery.Defeated && enemy is not null)
            {
                _details.text = $"Lv. {enemy.Level}    {enemy.Rank}    ·    击败经验 {enemy.ExpReward}\n生命  {enemy.MaxHp}      基础攻击  {enemy.BaseAttack}      防御  {enemy.Defense}";
                _note.text = Drops(entry.EnemyId);
            }
            else
            {
                _details.text = hidden ? "未知物种" : entry.Note;
                _note.text = entry.EnemyId == 0 ? "尚未投放" :
                    hidden ? "在野外靠近它，解锁外观与名称" : "首次击杀后解锁属性和掉落信息";
            }
            _status.text = "正在载入模型…";
            ReleaseModel();
            var handle = Addressables.InstantiateAsync(entry.Address, _stage, false);
            bool retained = false;
            try
            {
                var model = await handle.Task;
                if (!this || ticket != _generation) return;
                if (!model) throw new System.InvalidOperationException(entry.Address);
                foreach (var part in model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 31;
                var size = MonsterCatalog.Fit(model, 2, 2.6f);
                if (hidden)
                {
                    if (!Silhouette) throw new System.InvalidOperationException("Missing bestiary silhouette material");
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        var slots = renderer.sharedMaterials;
                        for (int i = 0; i < slots.Length; i++) slots[i] = Silhouette;
                        renderer.sharedMaterials = slots;
                    }
                }
                _focusHeight = size.y * .5f;
                _camera.orthographicSize = Mathf.Max(size.y * .64f, Mathf.Max(size.x, size.z) * .6f);
                _angle = 146;
                Rotate(0);
                _status.text = "";
                _model = model;
                retained = true;
                if (_journal.IsUnread(entry.EnemyId))
                    StartCoroutine(ConfirmViewed(ticket, entry.EnemyId, stage));
            }
            catch (System.Exception e)
            {
                if (this && ticket == _generation) { _status.text = "模型载入失败，点击条目重试"; Debug.LogException(e, this); }
            }
            finally
            {
                if (!retained && handle.IsValid())
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded) Addressables.ReleaseInstance(handle);
                    else Addressables.Release(handle);
                }
            }
        }

        private System.Collections.IEnumerator ConfirmViewed(int ticket, int id, Discovery stage)
        {
            var stack = Services.Get<IUIStack>();
            var panel = GetComponent<UIPanel>();
            float visibleTime = 0;
            while (ticket == _generation && _model)
            {
                yield return null;
                if (ticket != _generation || !_model) yield break;
                if (!Application.isFocused || !ReferenceEquals(stack.Peek(UILayer.Window), panel) ||
                    stack.Peek(UILayer.Popup) != null || stack.Peek(UILayer.System) != null ||
                    _preview.canvasRenderer.GetInheritedAlpha() <= 0 ||
                    !_preview.isActiveAndEnabled || _preview.canvasRenderer.cull)
                {
                    visibleTime = 0;
                    continue;
                }
                visibleTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
                if (visibleTime < .5f) continue;
                _journal.MarkViewed(id, stage);
                yield break;
            }
        }

        private void ReleaseModel()
        {
            if (_model) Addressables.ReleaseInstance(_model);
            _model = null;
        }

        private void OnDisable()
        {
            if (_journal != null) _journal.Changed -= OnDiscovery;
            _generation++;
            ReleaseModel();
            _camera.enabled = false;
            _camera.targetTexture = null;
            _preview.texture = null;
            _texture.Release();
            Destroy(_texture);
            Destroy(_stage.gameObject);
        }
    }
}

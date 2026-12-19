using System.Collections.Generic;
using Game.Core;
using Game.Gameplay;
using Game.Gameplay.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [DefaultExecutionOrder(10001)]
    public sealed class NpcHud : MonoBehaviour
    {
        [SerializeField] private Text _fontSource;
        [SerializeField] private float _showDistance = 18;
        [SerializeField] private RectTransform _questPanel;
        [SerializeField] private MinimapView _minimap;
        [SerializeField] private HudFoldButton _questFold;
        private QuestTracker _quests;
        private readonly List<(NpcActor Actor, Text Label, string Mark)> _tags = new();
        private NpcInteractions _npcs;
        private LocalPlayerAnchor _player;
        private RectTransform _root;
        private Camera _uiCamera;
        private Text _prompt;
        private DialogueView _view;
        private GameObject _dialog;
        private NpcActor _talking, _hint;
        private static readonly Color Gold = new(1, 0.84f, 0.49f);

        private void Awake()
        {
            _root = (RectTransform)transform;
            RedDotView.Attach(_questFold.transform, Services.Get<IRedDotService>().Register(RedDotKeys.Tasks));
            _quests = new QuestTracker(_questPanel, _minimap, gameObject.AddComponent<QuestDetails>());
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            _uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var hint = Box("Talk prompt", transform, new Vector2(360, 50), new Vector2(0, 142));
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.2f);
            _prompt = Label(hint.transform, 22, 350, 48, Vector2.zero);
            hint.gameObject.SetActive(false);

            var panel = Box("NPC dialogue", transform, new Vector2(780, 376), Vector2.zero);
            _dialog = panel.gameObject;
            _dialog.SetActive(false);
            _dialog.AddComponent<UIPanel>().ConfigureDialogue();
            _view = _dialog.AddComponent<DialogueView>();
            _view.Build(_fontSource.font, GetComponent<BackpackLauncher>(), GetComponent<CharacterLauncher>());
        }

        private static Image Box(string label, Transform parent, Vector2 size, Vector2 offset)
        {
            var box = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(parent, false);
            box.rectTransform.sizeDelta = size;
            box.rectTransform.anchoredPosition = offset;
            box.color = new Color(0.1f, 0.08f, 0.07f, 0.96f);
            box.raycastTarget = false;
            return box;
        }

        private Text Label(Transform parent, int size, float width, float height, Vector2 offset)
        {
            var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            label.rectTransform.anchoredPosition = offset;
            label.font = _fontSource.font;
            label.fontSize = size;
            label.color = Gold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private void OnEnable()
        {
            _npcs = Services.Get<NpcInteractions>();
            _player = Services.Get<LocalPlayerAnchor>();
            _npcs.Requested += Open;
        }

        private void OnDisable()
        {
            if (_npcs != null) _npcs.Requested -= Open;
            _quests.Refresh(null);
            Close();
            _hint = null;
            _prompt.transform.parent.gameObject.SetActive(false);
            foreach (var tag in _tags) tag.Label.enabled = false;
        }

        private void Open(NpcActor actor)
        {
            _talking = actor;
            _dialog.SetActive(true);
            _view.Begin(actor.Data.DialogueId, actor.Data.Id, _player.Target.GetComponentInParent<Game.Gameplay.Player.NetworkPlayerInventory>());
        }

        private void Close()
        {
            _dialog.SetActive(false);
            _talking = null;
        }

        private void LateUpdate()
        {
            var player = _player.Target;
            _quests.Refresh(player);
            if (_dialog.activeSelf && (player == null || !_talking || !_talking.isActiveAndEnabled ||
                Vector3.Distance(player.position, _talking.transform.position) > _talking.Data.InteractionRange))
                Close();

            var hint = _dialog.activeSelf || player == null ? null : _npcs.Nearby;
            if (!ReferenceEquals(hint, _hint))
            {
                _hint = hint;
                _prompt.transform.parent.gameObject.SetActive(hint != null);
                if (hint != null) _prompt.text = $"[F / Y]  与{hint.Data.Name}交谈";
            }

            var camera = Camera.main;
            int used = 0;
            if (camera != null && player != null)
            {
                var actors = _npcs.Actors;
                for (int i = 0; i < actors.Count; i++)
                {
                    var actor = actors[i];
                    if ((actor.transform.position - player.position).sqrMagnitude > _showDistance * _showDistance)
                        continue;
                    var screen = camera.WorldToScreenPoint(actor.LabelPosition);
                    if (screen.z <= 0 || !camera.pixelRect.Contains(screen)) continue;
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _uiCamera, out var local))
                        continue;
                    ShowTag(used++, actor, local);
                }
            }
            for (int i = used; i < _tags.Count; i++) _tags[i].Label.enabled = false;
        }

        private void ShowTag(int index, NpcActor actor, Vector2 local)
        {
            if (index == _tags.Count)
            {
                var label = Label(transform, 21, 270, 108, Vector2.zero);
                label.gameObject.AddComponent<Outline>().effectColor = new Color(0.08f, 0.04f, 0.02f, 0.9f);
                label.rectTransform.pivot = new Vector2(0.5f, 0);
                label.alignment = TextAnchor.LowerCenter;
                label.transform.SetAsFirstSibling();
                _tags.Add((null, label, null));
            }

            var tag = _tags[index];
            var mark = _quests.Mark(actor.Data.Id);
            if (tag.Actor != actor || tag.Mark != mark)
            {
                tag.Label.text = (mark == null ? "" : $"<color=#FFDC48><size=34>{mark}</size></color>\n") +
                    $"<size=17>{actor.Data.Title}</size>\n<color=#D3FFDC>{actor.Data.Name}</color>";
                _tags[index] = (actor, tag.Label, mark);
            }
            tag.Label.rectTransform.localPosition = local;
            tag.Label.enabled = true;
        }
    }
}

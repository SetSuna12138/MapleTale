using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // 可独立选择显示层、遮挡策略和输入策略。现有控制器仍通过 SetActive 开关窗口。
    [DisallowMultipleComponent]
    public sealed class UIPanel : MonoBehaviour, IUIView
    {
        private enum Policy { None, Modal, Inventory }

        [SerializeField] private UILayer _layer;
        [SerializeField] private bool _coversBelow;
        [SerializeField] private Policy _policy;
        [SerializeField] private EntryMenuView _backToTitle;
        [SerializeField] private TMP_InputField _editing;

        private Canvas _canvas;
        private CanvasGroup _group;
        private IUIStack _stack;
        private IInputContextStack _input;
        private UIHandle _handle;
        private InputContextHandle _context;
        private bool _covered;
        private bool _interactable;
        private bool _blocks;

        private bool _dismissible;

        internal void ConfigureAccount()
        {
            _layer = UILayer.Window;
            _policy = Policy.Modal;
        }

        internal void ConfigureDialogue()
        {
            _layer = UILayer.Popup;
            _policy = Policy.Modal;
            _dismissible = true;
        }

        internal void ConfigureInventory()
        {
            _layer = UILayer.Window;
            _policy = Policy.Inventory;
        }

        private void Awake()
        {
            if (!TryGetComponent(out _canvas))
            {
                _canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            if (!_canvas.isRootCanvas)
                _canvas.overrideSorting = true;
            if (!TryGetComponent(out _group))
                _group = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            if (_policy == Policy.Inventory)
                UISounds.Queue(TryGetComponent<BackpackView>(out _) ? UISound.BackpackOpen :
                    TryGetComponent<AreaMapView>(out _) ? UISound.MapOpen : UISound.WindowOpen);
            if (Services.TryGet(out _stack))
                _handle = _stack.Push(this, _layer, _coversBelow);
            if (_policy == Policy.None || !Services.TryGet(out _input))
                return;

            _context = _input.Push(_policy == Policy.Inventory
                ? UIInputContexts.Inventory(Cancel)
                : UIInputContexts.Modal(_dismissible || _backToTitle != null ? Cancel : null));
        }

        private bool Cancel()
        {
            if (_editing != null && _editing.isFocused)
                _editing.DeactivateInputField();
            else if (_backToTitle != null)
                _backToTitle.ShowTitle();
            else
                gameObject.SetActive(false);
            return true;
        }

        private void OnDisable()
        {
            if (_policy == Policy.Inventory && !gameObject.activeSelf &&
                (!transform.parent || transform.parent.gameObject.activeInHierarchy))
                UISounds.Queue(UISound.WindowClose);
            _input?.Remove(_context);
            _context = default;
            _stack?.Close(_handle);
            _handle = null;
        }

        public void BringToFront() => _stack?.BringToFront(_handle);

        void IUIView.OnOpen() { }
        void IUIView.SetOrder(int order) => _canvas.sortingOrder = order;

        void IUIView.OnClose()
        {
            Restore();
            if (isActiveAndEnabled)
                gameObject.SetActive(false);
        }

        void IUIView.OnCovered()
        {
            _covered = true;
            _interactable = _group.interactable;
            _blocks = _group.blocksRaycasts;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }

        void IUIView.OnRevealed() => Restore();

        private void Restore()
        {
            if (!_covered || _group == null)
                return;
            _covered = false;
            _group.interactable = _interactable;
            _group.blocksRaycasts = _blocks;
        }
    }
}

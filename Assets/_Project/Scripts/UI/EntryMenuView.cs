using Game.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class EntryMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject _backdrop;
        [SerializeField] private GameObject _titlePanel;
        [SerializeField] private GameObject _roomPanel;
        [SerializeField] private GameObject _sessionPanel;
        [SerializeField] private Button _start;
        [SerializeField] private Button _create;
        [SerializeField] private Button _join;
        [SerializeField] private Button _back;
        [SerializeField] private Button _leave;
        [SerializeField] private TMP_InputField _joinCode;
        [SerializeField] private Text _roomStatus;
        [SerializeField] private Text _sessionStatus;
        [SerializeField] private RectTransform[] _shortcutTargets;

        private bool _busy;
        private bool _connected;
        private SessionLoadingView _loading;

        private void OnEnable() => PlayerInputReader.RegisterMouseAttackFilter(ConsumesMousePress);
        private void OnDisable() => PlayerInputReader.UnregisterMouseAttackFilter(ConsumesMousePress);

        private bool ConsumesMousePress(Vector2 position)
        {
            if (!_sessionPanel.activeInHierarchy)
                return false;

            foreach (var target in _shortcutTargets)
            {
                if (target.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(target, position))
                    return true;
            }
            return false;
        }

        private void Start()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
                ButtonSound.Attach(button, button == _back ? UISound.Cancel : UISound.Click);
            ShowTitle();
        }

        public void ShowTitle()
        {
            if (_busy)
                return;

            _roomPanel.SetActive(false);
            _titlePanel.SetActive(true);
            _joinCode.text = string.Empty;
            _roomStatus.text = string.Empty;
            Select(_start.gameObject);
        }

        public void ShowRooms()
        {
            _titlePanel.SetActive(false);
            _roomPanel.SetActive(true);
            Select(_create.gameObject);
        }

        public void SetStatus(string status)
        {
            _roomStatus.text = status;
            _sessionStatus.text = status;
        }

        public void SetBusy(bool busy)
        {
            _busy = busy;
            if (!_connected)
            {
                if (busy)
                {
                    if (!_loading)
                        _loading = SessionLoadingView.Create(transform, _backdrop, _sessionPanel, _roomStatus.font, _leave);
                    _loading.Show();
                }
                else if (_loading) _loading.Hide();
            }
            _create.interactable = !busy;
            _join.interactable = !busy;
            _back.interactable = !busy;
            _joinCode.interactable = !busy;
            _leave.interactable = !busy;

            if (!busy && _roomPanel.activeSelf)
                Select(_create.gameObject);
        }

        public void SetConnected(bool connected)
        {
            _connected = connected;
            _roomPanel.SetActive(!connected);
            if (connected && _loading && _loading.gameObject.activeSelf)
                _loading.WaitForPlayer();
            else
            {
                _sessionPanel.SetActive(connected);
                if (_loading) _loading.Hide();
                _backdrop.SetActive(!connected);
            }
            Select(connected ? null : _create.gameObject);
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(target);
        }
    }
}

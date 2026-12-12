using Game.Gameplay.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class GrayboxRoundResultView : MonoBehaviour
    {
        [SerializeField] private GrayboxEncounter _encounter;
        [SerializeField] private GameObject _overlayPrefab;

        private GameObject _overlay;
        private TMP_Text _label;
        private Button _retryButton;

        private void Awake()
        {
            _overlay = Instantiate(_overlayPrefab);
            _label = _overlay.transform.Find("RoundResultLabel").GetComponent<TMP_Text>();
            _retryButton = _overlay.GetComponentInChildren<Button>(true);
            _overlay.SetActive(false);
        }

        private void OnEnable()
        {
            _encounter.OnResultChanged += ApplyResult;
            _retryButton.onClick.AddListener(OnRetryClicked);
            ApplyResult(_encounter.PresentedResult);
        }

        private void OnDisable()
        {
            _encounter.OnResultChanged -= ApplyResult;
            _retryButton.onClick.RemoveListener(OnRetryClicked);
            _overlay.SetActive(false);
        }

        private void OnDestroy() => Destroy(_overlay);

        private void ApplyResult(GrayboxRoundResult result)
        {
            if (result == GrayboxRoundResult.InProgress)
            {
                _overlay.SetActive(false);
                return;
            }

            _label.SetText(result == GrayboxRoundResult.Victory ? "VICTORY" : "DEFEAT");
            _retryButton.interactable = true;
            _retryButton.gameObject.SetActive(result == GrayboxRoundResult.Defeat && _encounter.CanRetry);
            _overlay.SetActive(true);
        }

        private void OnRetryClicked()
        {
            if (_encounter.RequestRetry())
                _retryButton.interactable = false;
        }
    }
}

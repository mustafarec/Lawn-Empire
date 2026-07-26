using System.Collections;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace LawnEmpire.UI
{
    public sealed class PrototypeUIController : MonoBehaviour
    {
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private Text completionPercentageText;
        [SerializeField] private Button restartButton;
        [SerializeField] private CanvasGroup completionCanvasGroup;
        [SerializeField] private RectTransform completionCard;

        private Coroutine _completionAnimation;

        public event Action RestartRequested;

        public bool IsConfigured =>
            progressText != null &&
            progressFill != null &&
            completionPanel != null &&
            completionPercentageText != null &&
            restartButton != null &&
            completionCanvasGroup != null &&
            completionCard != null;
        public bool IsCompletionVisible => completionPanel != null && completionPanel.activeSelf;
        public Button RestartButton => restartButton;
        public GameObject CompletionPanel => completionPanel;
        public Text ProgressText => progressText;
        public Image ProgressFill => progressFill;
        public Text CompletionPercentageText => completionPercentageText;

        public void Configure(
            Text percentageText,
            Image fill,
            GameObject panel,
            Text completionPercentage,
            Button restart,
            CanvasGroup canvasGroup,
            RectTransform card)
        {
            progressText = percentageText;
            progressFill = fill;
            completionPanel = panel;
            completionPercentageText = completionPercentage;
            restartButton = restart;
            completionCanvasGroup = canvasGroup;
            completionCard = card;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("PrototypeUIController has missing UI references.", this);
                enabled = false;
                return;
            }

            restartButton.onClick.AddListener(HandleRestartClicked);
            completionPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(HandleRestartClicked);
            }
        }

        public void SetProgress(float normalizedProgress)
        {
            float clamped = Mathf.Clamp01(normalizedProgress);
            progressFill.fillAmount = clamped;
            int percentage = Mathf.RoundToInt(clamped * 100f);
            progressText.text = $"{percentage}%";
            completionPercentageText.text = $"Final mowing: {percentage}%";
        }

        public void ShowCompletion(bool visible)
        {
            if (_completionAnimation != null)
            {
                StopCoroutine(_completionAnimation);
                _completionAnimation = null;
            }

            if (!visible)
            {
                completionPanel.SetActive(false);
                completionCanvasGroup.alpha = 0f;
                completionCard.localScale = Vector3.one;
                return;
            }

            completionPanel.SetActive(true);
            _completionAnimation = StartCoroutine(AnimateCompletion());
        }

        private void HandleRestartClicked()
        {
            RestartRequested?.Invoke();
        }

        private IEnumerator AnimateCompletion()
        {
            const float duration = 0.22f;
            float elapsed = 0f;
            completionCanvasGroup.alpha = 0f;
            completionCard.localScale = Vector3.one * 0.94f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                completionCanvasGroup.alpha = progress;
                completionCard.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, progress);
                yield return null;
            }

            completionCanvasGroup.alpha = 1f;
            completionCard.localScale = Vector3.one;
            _completionAnimation = null;
        }
    }
}

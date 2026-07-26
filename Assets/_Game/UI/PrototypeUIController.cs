using System;
using System.Collections;
using LawnEmpire.Input;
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
        [SerializeField] private Text completionBadgeText;
        [SerializeField] private CanvasGroup gameplayHudCanvasGroup;
        [SerializeField] private VirtualJoystickInputSource joystick;

        private Coroutine _completionAnimation;

        public event Action RestartRequested;

        public bool IsConfigured =>
            progressText != null &&
            progressFill != null &&
            completionPanel != null &&
            completionPercentageText != null &&
            restartButton != null &&
            completionCanvasGroup != null &&
            completionCard != null &&
            completionBadgeText != null &&
            gameplayHudCanvasGroup != null &&
            joystick != null;
        public bool IsCompletionVisible => completionPanel != null && completionPanel.activeSelf;
        public Button RestartButton => restartButton;
        public GameObject CompletionPanel => completionPanel;
        public Text ProgressText => progressText;
        public Image ProgressFill => progressFill;
        public Text CompletionPercentageText => completionPercentageText;
        public Text CompletionBadgeText => completionBadgeText;
        public bool IsGameplayPresentationVisible =>
            gameplayHudCanvasGroup != null &&
            gameplayHudCanvasGroup.alpha > 0.001f &&
            joystick != null &&
            joystick.IsPresentationVisible;

        public void Configure(
            Text percentageText,
            Image fill,
            GameObject panel,
            Text completionPercentage,
            Button restart,
            CanvasGroup canvasGroup,
            RectTransform card,
            Text badge,
            CanvasGroup hudCanvasGroup,
            VirtualJoystickInputSource virtualJoystick)
        {
            progressText = percentageText;
            progressFill = fill;
            completionPanel = panel;
            completionPercentageText = completionPercentage;
            restartButton = restart;
            completionCanvasGroup = canvasGroup;
            completionCard = card;
            completionBadgeText = badge;
            gameplayHudCanvasGroup = hudCanvasGroup;
            joystick = virtualJoystick;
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
            SetGameplayPresentationVisible(true);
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
            completionPercentageText.text = $"{percentage}%";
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

        public void SetGameplayPresentationVisible(bool visible)
        {
            if (gameplayHudCanvasGroup != null)
            {
                gameplayHudCanvasGroup.alpha = visible ? 1f : 0f;
                gameplayHudCanvasGroup.blocksRaycasts = visible;
                gameplayHudCanvasGroup.interactable = visible;
            }

            joystick?.SetPresentationVisible(visible);
        }

        private void HandleRestartClicked()
        {
            RestartRequested?.Invoke();
        }

        private IEnumerator AnimateCompletion()
        {
            const float cardDuration = 0.24f;
            float elapsed = 0f;
            completionCanvasGroup.alpha = 0f;
            completionCard.localScale = Vector3.one * 0.94f;

            while (elapsed < cardDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cardDuration));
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

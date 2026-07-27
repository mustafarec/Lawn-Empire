using System;
using System.Collections;
using LawnEmpire.Gameplay.Jobs;
using UnityEngine;
using UnityEngine.UI;

namespace LawnEmpire.UI
{
    public sealed class JobResultUIController : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform card;
        [SerializeField] private Text completionText;
        [SerializeField] private Text elapsedText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text parTimeText;
        [SerializeField] private Text distanceTargetText;
        [SerializeField] private Text baseRewardText;
        [SerializeField] private Text performanceBonusText;
        [SerializeField] private Text firstCompletionBonusText;
        [SerializeField] private Text totalCashText;
        [SerializeField] private Text reputationText;
        [SerializeField] private Text newBestText;
        [SerializeField] private Text[] stars;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button returnButton;

        private Coroutine _animation;

        public event Action ReplayRequested;
        public event Action ReturnRequested;

        public bool IsConfigured =>
            overlay != null &&
            canvasGroup != null &&
            card != null &&
            completionText != null &&
            elapsedText != null &&
            distanceText != null &&
            parTimeText != null &&
            distanceTargetText != null &&
            baseRewardText != null &&
            performanceBonusText != null &&
            firstCompletionBonusText != null &&
            totalCashText != null &&
            reputationText != null &&
            newBestText != null &&
            stars != null &&
            stars.Length == 3 &&
            replayButton != null &&
            returnButton != null;
        public bool IsVisible => overlay != null && overlay.activeSelf;
        public JobResult DisplayedResult { get; private set; }
        public Button ReplayButton => replayButton;
        public Button ReturnButton => returnButton;

        public void Configure(
            GameObject resultOverlay,
            CanvasGroup group,
            RectTransform resultCard,
            Text completion,
            Text elapsed,
            Text distance,
            Text parTime,
            Text distanceTarget,
            Text baseReward,
            Text performanceBonus,
            Text firstBonus,
            Text totalCash,
            Text reputation,
            Text newBest,
            Text[] starLabels,
            Button replay,
            Button returnToCompany)
        {
            overlay = resultOverlay;
            canvasGroup = group;
            card = resultCard;
            completionText = completion;
            elapsedText = elapsed;
            distanceText = distance;
            parTimeText = parTime;
            distanceTargetText = distanceTarget;
            baseRewardText = baseReward;
            performanceBonusText = performanceBonus;
            firstCompletionBonusText = firstBonus;
            totalCashText = totalCash;
            reputationText = reputation;
            newBestText = newBest;
            stars = starLabels;
            replayButton = replay;
            returnButton = returnToCompany;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("JobResultUIController has missing UI references.", this);
                enabled = false;
                return;
            }

            replayButton.onClick.AddListener(HandleReplay);
            returnButton.onClick.AddListener(HandleReturn);
        }

        private void OnDestroy()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(HandleReplay);
            }

            if (returnButton != null)
            {
                returnButton.onClick.RemoveListener(HandleReturn);
            }
        }

        public void Show(JobResult result)
        {
            if (!IsConfigured || result == null)
            {
                return;
            }

            DisplayedResult = result;
            completionText.text = result.CompletedTaskCount <= 1
                ? "All Tasks Complete"
                : $"All {result.CompletedTaskCount} Tasks Complete";
            elapsedText.text = $"Active Time  {FormatTime(result.ElapsedActiveSeconds)}";
            distanceText.text = result.TrimmerTravelDistance > 0f
                ? $"Mower  {result.MowerTravelDistance:0} m   Trimmer  {result.TrimmerTravelDistance:0} m"
                : $"Mower Distance  {result.MowerTravelDistance:0} m";
            parTimeText.text =
                $"Par Time  {FormatTime(result.ParTimeSeconds)}  {(result.UnderParTime ? "Met" : "Missed")}";
            distanceTargetText.text =
                $"Efficiency  {result.EfficiencyDistance:0}/{result.DistanceTarget:0} m  {(result.UnderDistanceTarget ? "Met" : "Missed")}";
            baseRewardText.text = $"Base Reward  +${result.BaseCash:N0}";
            performanceBonusText.text = $"Performance Bonus  +${result.PerformanceCash:N0}";
            firstCompletionBonusText.text = result.FirstCompletionCash > 0
                ? $"First Completion  +${result.FirstCompletionCash:N0}"
                : "First Completion  Already claimed";
            totalCashText.text = $"Cash Earned  +${result.TotalCash:N0}";
            reputationText.text = $"Reputation Earned  +{result.ReputationEarned}";
            newBestText.text = BuildNewBestText(result);

            Color earnedColor = new Color(0.96f, 0.68f, 0.12f);
            Color lockedColor = new Color(0.34f, 0.39f, 0.34f);
            for (int index = 0; index < stars.Length; index++)
            {
                stars[index].text = "★";
                stars[index].color = index < result.StarsEarned ? earnedColor : lockedColor;
                stars[index].rectTransform.localScale = Vector3.zero;
            }

            overlay.SetActive(true);
            if (_animation != null)
            {
                StopCoroutine(_animation);
            }

            _animation = StartCoroutine(Animate());
        }

        private void HandleReplay()
        {
            ReplayRequested?.Invoke();
        }

        private void HandleReturn()
        {
            ReturnRequested?.Invoke();
        }

        private IEnumerator Animate()
        {
            const float cardDuration = 0.22f;
            canvasGroup.alpha = 0f;
            card.localScale = Vector3.one * 0.95f;
            float elapsed = 0f;
            while (elapsed < cardDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cardDuration));
                canvasGroup.alpha = progress;
                card.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, progress);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            card.localScale = Vector3.one;
            for (int index = 0; index < stars.Length; index++)
            {
                elapsed = 0f;
                while (elapsed < 0.12f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.12f));
                    stars[index].rectTransform.localScale = Vector3.one * progress;
                    yield return null;
                }

                stars[index].rectTransform.localScale = Vector3.one;
            }

            _animation = null;
        }

        private static string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        }

        private static string BuildNewBestText(JobResult result)
        {
            if (result.NewBestStars || result.NewBestTime || result.NewBestDistance)
            {
                return "NEW BEST";
            }

            return "Previous best retained";
        }
    }
}

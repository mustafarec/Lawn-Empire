using System;
using LawnEmpire.Data.Jobs;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LawnEmpire.Gameplay.Jobs
{
    [Serializable]
    public sealed class CompanyJobCardView
    {
        [SerializeField] private Text customerText;
        [SerializeField] private Text jobTitleText;
        [SerializeField] private Text propertyDescriptionText;
        [SerializeField] private Text paymentText;
        [SerializeField] private Text difficultyText;
        [SerializeField] private Text bestStarsText;
        [SerializeField] private Text lockText;
        [SerializeField] private Button startButton;

        public Button StartButton => startButton;
        public Text LockText => lockText;

        public void Configure(
            Text customer,
            Text jobTitle,
            Text propertyDescription,
            Text payment,
            Text difficulty,
            Text bestStars,
            Text lockedRequirement,
            Button start)
        {
            customerText = customer;
            jobTitleText = jobTitle;
            propertyDescriptionText = propertyDescription;
            paymentText = payment;
            difficultyText = difficulty;
            bestStarsText = bestStars;
            lockText = lockedRequirement;
            startButton = start;
        }

        public void Refresh(JobDefinition job, PlayerProfile profile, bool unlocked, bool moderateDifficulty)
        {
            JobProgress progress = profile.FindJobProgress(job.StableId);
            customerText.text = job.Customer.DisplayName;
            jobTitleText.text = job.DisplayTitle;
            propertyDescriptionText.text = job.Property.Description;
            paymentText.text = $"Base Payment  ${job.BaseCashReward:N0}";
            difficultyText.text = moderateDifficulty ? "Estimated Difficulty  Moderate" : "Estimated Difficulty  Easy";
            bestStarsText.text = progress == null || progress.BestStars <= 0
                ? "Best Result  New Job"
                : $"Best Result  {new string('\u2605', progress.BestStars)}";
            lockText.text = unlocked ? "AVAILABLE" : $"LOCKED: {JobUnlockRules.GetRequirementText(job)}";
            startButton.interactable = unlocked;
            startButton.GetComponentInChildren<Text>().text = unlocked ? "START JOB" : "LOCKED";
        }
    }

    public sealed class CompanyHubController : MonoBehaviour
    {
        [SerializeField] private Text companyLevelText;
        [SerializeField] private Text reputationText;
        [SerializeField] private Image reputationFill;
        [SerializeField] private Text cashText;
        [SerializeField] private CompanyJobCardView[] jobCards = Array.Empty<CompanyJobCardView>();
        [SerializeField] private bool legacySingleCardConfiguration;

        private GameAppController _app;
        private bool _transitionRequested;

        public bool IsConfigured =>
            companyLevelText != null &&
            reputationText != null &&
            reputationFill != null &&
            cashText != null &&
            ((jobCards != null &&
              jobCards.Length >= 2 &&
              jobCards[0]?.StartButton != null &&
              jobCards[1]?.StartButton != null) ||
             (legacySingleCardConfiguration &&
              jobCards != null &&
              jobCards.Length == 1 &&
              jobCards[0]?.StartButton != null));
        public Button StartJobButton => jobCards != null && jobCards.Length > 0 ? jobCards[0]?.StartButton : null;
        public Button SecondJobButton => jobCards != null && jobCards.Length > 1 ? jobCards[1]?.StartButton : null;
        public Text CashText => cashText;
        public Text ReputationText => reputationText;
        public JobDefinition DisplayedJob => _app?.JobCatalog.DefaultJob;

        public void Configure(
            Text level,
            Text reputation,
            Image reputationProgress,
            Text cash,
            CompanyJobCardView[] cards)
        {
            companyLevelText = level;
            reputationText = reputation;
            reputationFill = reputationProgress;
            cashText = cash;
            jobCards = cards ?? Array.Empty<CompanyJobCardView>();
            legacySingleCardConfiguration = false;
        }

        public void Configure(
            Text level,
            Text reputation,
            Image reputationProgress,
            Text cash,
            Text customer,
            Text jobTitle,
            Text propertyDescription,
            Text payment,
            Text difficulty,
            Text bestStars,
            Button startButton)
        {
            CompanyJobCardView card = new CompanyJobCardView();
            card.Configure(
                customer,
                jobTitle,
                propertyDescription,
                payment,
                difficulty,
                bestStars,
                bestStars,
                startButton);
            Configure(level, reputation, reputationProgress, cash, new[] { card });
            legacySingleCardConfiguration = true;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("CompanyHubController requires two configured commercial job cards.", this);
                enabled = false;
                return;
            }

            for (int index = 0; index < jobCards.Length; index++)
            {
                int selectedIndex = index;
                jobCards[index].StartButton.onClick.AddListener(() => HandleStartJob(selectedIndex));
            }
        }

        private void Start()
        {
            _app = GameAppController.Instance;
            if (_app == null)
            {
                Debug.LogWarning("Company Hub was opened without Boot; returning to Boot.", this);
                SceneManager.LoadScene("Boot");
                return;
            }

            _app.MarkCompanyHubOpened();
            Refresh();
        }

        public void Refresh()
        {
            if (_app == null)
            {
                return;
            }

            PlayerProfile profile = _app.Profile;
            companyLevelText.text = $"Company Level {_app.CompanyLevel}";
            reputationText.text = $"{profile.Reputation} REP";
            reputationFill.fillAmount = _app.CompanyLevelProgress;
            cashText.text = $"${profile.Cash:N0}";
            JobDefinition[] jobs = _app.JobCatalog.Jobs;
            for (int index = 0; index < jobCards.Length && index < jobs.Length; index++)
            {
                jobCards[index].Refresh(jobs[index], profile, _app.IsJobUnlocked(jobs[index]), index == 1);
            }
        }

        private void HandleStartJob(int index)
        {
            JobDefinition[] jobs = _app?.JobCatalog.Jobs;
            if (_transitionRequested ||
                jobs == null ||
                index < 0 ||
                index >= jobs.Length ||
                !_app.SelectJob(jobs[index].StableId))
            {
                return;
            }

            _transitionRequested = true;
            for (int cardIndex = 0; cardIndex < jobCards.Length; cardIndex++)
            {
                jobCards[cardIndex].StartButton.interactable = false;
            }

            SceneManager.LoadSceneAsync(jobs[index].SceneName, LoadSceneMode.Single);
        }
    }
}

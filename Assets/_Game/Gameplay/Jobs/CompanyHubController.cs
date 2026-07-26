using LawnEmpire.Data.Jobs;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class CompanyHubController : MonoBehaviour
    {
        [SerializeField] private Text companyLevelText;
        [SerializeField] private Text reputationText;
        [SerializeField] private Image reputationFill;
        [SerializeField] private Text cashText;
        [SerializeField] private Text customerText;
        [SerializeField] private Text jobTitleText;
        [SerializeField] private Text propertyDescriptionText;
        [SerializeField] private Text paymentText;
        [SerializeField] private Text difficultyText;
        [SerializeField] private Text bestStarsText;
        [SerializeField] private Button startJobButton;

        private GameAppController _app;
        private JobDefinition _displayedJob;
        private bool _transitionRequested;

        public bool IsConfigured =>
            companyLevelText != null &&
            reputationText != null &&
            reputationFill != null &&
            cashText != null &&
            customerText != null &&
            jobTitleText != null &&
            propertyDescriptionText != null &&
            paymentText != null &&
            difficultyText != null &&
            bestStarsText != null &&
            startJobButton != null;
        public Button StartJobButton => startJobButton;
        public Text CashText => cashText;
        public Text ReputationText => reputationText;
        public JobDefinition DisplayedJob => _displayedJob;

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
            companyLevelText = level;
            reputationText = reputation;
            reputationFill = reputationProgress;
            cashText = cash;
            customerText = customer;
            jobTitleText = jobTitle;
            propertyDescriptionText = propertyDescription;
            paymentText = payment;
            difficultyText = difficulty;
            bestStarsText = bestStars;
            startJobButton = startButton;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("CompanyHubController has missing UI references.", this);
                enabled = false;
                return;
            }

            startJobButton.onClick.AddListener(HandleStartJob);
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
            _displayedJob = _app.JobCatalog.DefaultJob;
            Refresh();
        }

        private void OnDestroy()
        {
            if (startJobButton != null)
            {
                startJobButton.onClick.RemoveListener(HandleStartJob);
            }
        }

        public void Refresh()
        {
            if (_app == null || _displayedJob == null)
            {
                return;
            }

            PlayerProfile profile = _app.Profile;
            JobProgress progress = profile.FindJobProgress(_displayedJob.StableId);
            companyLevelText.text = $"Company Level {_app.CompanyLevel}";
            reputationText.text = $"{profile.Reputation} REP";
            reputationFill.fillAmount = _app.CompanyLevelProgress;
            cashText.text = $"${profile.Cash:N0}";
            customerText.text = _displayedJob.Customer.DisplayName;
            jobTitleText.text = _displayedJob.DisplayTitle;
            propertyDescriptionText.text = _displayedJob.Property.Description;
            paymentText.text = $"Base Payment  ${_displayedJob.BaseCashReward:N0}";
            difficultyText.text = "Estimated Difficulty  Easy";
            bestStarsText.text = progress == null || progress.BestStars <= 0
                ? "Best Result  New Job"
                : $"Best Result  {new string('★', progress.BestStars)}";
            startJobButton.interactable =
                _app.CompanyLevel >= _displayedJob.MinimumCompanyLevel &&
                profile.Reputation >= _displayedJob.MinimumReputation;
        }

        private void HandleStartJob()
        {
            if (_transitionRequested ||
                _app == null ||
                _displayedJob == null ||
                !_app.SelectJob(_displayedJob.StableId))
            {
                return;
            }

            _transitionRequested = true;
            startJobButton.interactable = false;
            SceneManager.LoadSceneAsync(_displayedJob.SceneName, LoadSceneMode.Single);
        }
    }
}

using System;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    public enum JobTaskType
    {
        MowLawn
    }

    [Serializable]
    public struct JobTaskEntry
    {
        [SerializeField] private string stableTaskId;
        [SerializeField] private JobTaskType taskType;
        [SerializeField, Range(0.01f, 1f)] private float requiredCompletion;

        public JobTaskEntry(string taskId, JobTaskType type, float completion)
        {
            stableTaskId = taskId?.Trim() ?? string.Empty;
            taskType = type;
            requiredCompletion = Mathf.Clamp(completion, 0.01f, 1f);
        }

        public string StableTaskId => stableTaskId;
        public JobTaskType TaskType => taskType;
        public float RequiredCompletion => requiredCompletion;
    }

    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Job", fileName = "Job")]
    public sealed class JobDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayTitle;
        [SerializeField] private CustomerDefinition customer;
        [SerializeField] private PropertyDefinition property;
        [SerializeField] private string sceneName;
        [SerializeField] private JobTaskEntry[] requiredTasks = Array.Empty<JobTaskEntry>();
        [SerializeField] private JobRewardDefinition reward;
        [SerializeField] private JobStarCriteria starCriteria;
        [SerializeField, Min(1)] private int minimumCompanyLevel = 1;
        [SerializeField, Min(0)] private int minimumReputation;
        [SerializeField] private bool repeatable = true;

        public string StableId => stableId;
        public string DisplayTitle => displayTitle;
        public CustomerDefinition Customer => customer;
        public PropertyDefinition Property => property;
        public string SceneName => sceneName;
        public JobTaskEntry[] RequiredTasks => requiredTasks;
        public JobRewardDefinition Reward => reward;
        public JobStarCriteria StarCriteria => starCriteria;
        public int MinimumCompanyLevel => Mathf.Max(1, minimumCompanyLevel);
        public int MinimumReputation => Mathf.Max(0, minimumReputation);
        public bool Repeatable => repeatable;
        public int BaseCashReward => reward == null ? 0 : reward.Rules.BaseCash;
        public int BaseReputationReward => reward == null ? 0 : reward.Rules.FirstCompletionReputation;
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(stableId) &&
            !string.IsNullOrWhiteSpace(displayTitle) &&
            customer != null &&
            property != null &&
            !string.IsNullOrWhiteSpace(sceneName) &&
            requiredTasks != null &&
            requiredTasks.Length > 0 &&
            reward != null &&
            starCriteria != null;

        public void Configure(
            string id,
            string title,
            CustomerDefinition customerDefinition,
            PropertyDefinition propertyDefinition,
            string safeSceneName,
            JobTaskEntry[] tasks,
            JobRewardDefinition rewardDefinition,
            JobStarCriteria criteria,
            int requiredCompanyLevel,
            int requiredReputation,
            bool canRepeat)
        {
            stableId = id?.Trim() ?? string.Empty;
            displayTitle = title?.Trim() ?? string.Empty;
            customer = customerDefinition;
            property = propertyDefinition;
            sceneName = safeSceneName?.Trim() ?? string.Empty;
            requiredTasks = tasks ?? Array.Empty<JobTaskEntry>();
            reward = rewardDefinition;
            starCriteria = criteria;
            minimumCompanyLevel = Mathf.Max(1, requiredCompanyLevel);
            minimumReputation = Mathf.Max(0, requiredReputation);
            repeatable = canRepeat;
        }
    }
}

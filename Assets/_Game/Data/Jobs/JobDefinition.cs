using System;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    public enum JobTaskType
    {
        MowLawn,
        TrimEdges
    }

    [Serializable]
    public struct JobTaskEntry
    {
        [SerializeField] private string stableTaskId;
        [SerializeField] private string displayName;
        [SerializeField] private JobTaskType taskType;
        [SerializeField] private ToolDefinition tool;
        [SerializeField, Range(0.01f, 1f)] private float requiredCompletion;

        public JobTaskEntry(
            string taskId,
            string taskDisplayName,
            JobTaskType type,
            ToolDefinition taskTool,
            float completion)
        {
            stableTaskId = taskId?.Trim() ?? string.Empty;
            displayName = taskDisplayName?.Trim() ?? string.Empty;
            taskType = type;
            tool = taskTool;
            requiredCompletion = Mathf.Clamp(completion, 0.01f, 1f);
        }

        public JobTaskEntry(string taskId, JobTaskType type, float completion)
            : this(taskId, type == JobTaskType.MowLawn ? "Mowing" : "Edge Trimming", type, null, completion)
        {
        }

        public string StableTaskId => stableTaskId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? taskType.ToString() : displayName;
        public JobTaskType TaskType => taskType;
        public ToolDefinition Tool => tool;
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
        [SerializeField] private string requiredCompletedJobId;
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
        public string RequiredCompletedJobId => requiredCompletedJobId;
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
            HasValidTaskConfiguration() &&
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
            string completionRequirement,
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
            requiredCompletedJobId = completionRequirement?.Trim() ?? string.Empty;
            repeatable = canRepeat;
        }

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
            Configure(
                id,
                title,
                customerDefinition,
                propertyDefinition,
                safeSceneName,
                tasks,
                rewardDefinition,
                criteria,
                requiredCompanyLevel,
                requiredReputation,
                string.Empty,
                canRepeat);
        }

        public bool HasValidTaskConfiguration()
        {
            if (requiredTasks == null || requiredTasks.Length == 0)
            {
                return false;
            }

            for (int index = 0; index < requiredTasks.Length; index++)
            {
                if (string.IsNullOrWhiteSpace(requiredTasks[index].StableTaskId))
                {
                    return false;
                }

                for (int other = index + 1; other < requiredTasks.Length; other++)
                {
                    if (string.Equals(
                        requiredTasks[index].StableTaskId,
                        requiredTasks[other].StableTaskId,
                        StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace LawnEmpire.Services
{
    public static class AnalyticsEvents
    {
        public const string CompanyHubOpened = "company_hub_opened";
        public const string JobSelected = "job_selected";
        public const string JobStarted = "job_started";
        public const string JobAbandoned = "job_abandoned";
        public const string MowingThresholdReached = "mowing_threshold_reached";
        public const string JobCompleted = "job_completed";
        public const string JobResultViewed = "job_result_viewed";
        public const string JobReplayed = "job_replayed";
        public const string RewardApplied = "reward_applied";
        public const string CompanyLevelChanged = "company_level_changed";
        public const string SaveCreated = "save_created";
        public const string SaveLoaded = "save_loaded";
        public const string SaveRecovered = "save_recovered";
        public const string JobTaskStarted = "job_task_started";
        public const string JobTaskCompleted = "job_task_completed";
        public const string ToolActivated = "tool_activated";
        public const string EdgeSegmentTrimmed = "edge_segment_trimmed";
        public const string MultiTaskJobCompleted = "multi_task_job_completed";
        public const string JobUnlocked = "job_unlocked";
    }

    public interface IAnalyticsService
    {
        void Track(string eventName, IReadOnlyDictionary<string, string> properties = null);
    }

    public sealed class DevelopmentAnalyticsService : IAnalyticsService
    {
        public void Track(string eventName, IReadOnlyDictionary<string, string> properties = null)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                return;
            }

            if (properties == null || properties.Count == 0)
            {
                Debug.Log($"[Analytics:local] {eventName}");
                return;
            }

            List<string> values = new List<string>(properties.Count);
            foreach (KeyValuePair<string, string> property in properties)
            {
                values.Add($"{property.Key}={property.Value}");
            }

            Debug.Log($"[Analytics:local] {eventName} {string.Join(" ", values)}");
        }
    }
}

using LawnEmpire.Data.Jobs;
using UnityEngine;
using UnityEngine.UI;

namespace LawnEmpire.UI
{
    public sealed class JobHudController : MonoBehaviour
    {
        [SerializeField] private Text jobTitleText;
        [SerializeField] private Text elapsedTimeText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text taskNameText;
        [SerializeField] private Text taskIndexText;
        [SerializeField] private Text taskProgressText;
        [SerializeField] private Text overallProgressText;
        [SerializeField] private Text toolText;
        [SerializeField] private Text transitionText;
        [SerializeField] private CanvasGroup canvasGroup;

        private int _lastDisplayedSecond = -1;
        private int _lastDisplayedDistance = -1;

        public bool IsConfigured =>
            jobTitleText != null &&
            elapsedTimeText != null &&
            distanceText != null &&
            canvasGroup != null;
        public Text ElapsedTimeText => elapsedTimeText;
        public Text DistanceText => distanceText;

        public void Configure(Text title, Text elapsed, Text distance, CanvasGroup group)
        {
            jobTitleText = title;
            elapsedTimeText = elapsed;
            distanceText = distance;
            canvasGroup = group;
        }

        public void Configure(
            Text title,
            Text elapsed,
            Text distance,
            Text taskName,
            Text taskIndex,
            Text taskProgress,
            Text overallProgress,
            Text tool,
            Text transition,
            CanvasGroup group)
        {
            Configure(title, elapsed, distance, group);
            taskNameText = taskName;
            taskIndexText = taskIndex;
            taskProgressText = taskProgress;
            overallProgressText = overallProgress;
            toolText = tool;
            transitionText = transition;
        }

        public void Initialize(JobDefinition job)
        {
            jobTitleText.text = job == null ? "Residential Job" : job.DisplayTitle;
            SetVisible(true);
            UpdateMetrics(0f, 0f);
            if (transitionText != null)
            {
                transitionText.gameObject.SetActive(false);
            }
        }

        public void UpdateMetrics(float elapsedSeconds, float mowerDistance)
        {
            int second = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds));
            if (second != _lastDisplayedSecond)
            {
                _lastDisplayedSecond = second;
                elapsedTimeText.text = $"{second / 60:00}:{second % 60:00}";
            }

            int distance = Mathf.Max(0, Mathf.RoundToInt(mowerDistance));
            if (distance != _lastDisplayedDistance)
            {
                _lastDisplayedDistance = distance;
                distanceText.text = $"{distance} m";
            }
        }

        public void SetTask(
            string taskName,
            int taskIndex,
            int taskCount,
            string toolLabel,
            float taskProgress,
            float overallProgress)
        {
            if (taskNameText != null)
            {
                taskNameText.text = taskName;
            }

            if (taskIndexText != null)
            {
                taskIndexText.text = $"Task {taskIndex + 1}/{Mathf.Max(1, taskCount)}";
            }

            if (toolText != null)
            {
                toolText.text = string.IsNullOrWhiteSpace(toolLabel) ? "Tool" : toolLabel;
            }

            UpdateProgress(taskProgress, overallProgress);
            if (transitionText != null)
            {
                transitionText.gameObject.SetActive(false);
            }
        }

        public void UpdateProgress(float taskProgress, float overallProgress)
        {
            if (taskProgressText != null)
            {
                taskProgressText.text = $"Task  {Mathf.RoundToInt(Mathf.Clamp01(taskProgress) * 100f)}%";
            }

            if (overallProgressText != null)
            {
                overallProgressText.text = $"Overall  {Mathf.RoundToInt(Mathf.Clamp01(overallProgress) * 100f)}%";
            }
        }

        public void ShowTransition(string completedTaskName)
        {
            if (transitionText == null)
            {
                return;
            }

            transitionText.text = $"{completedTaskName} Complete";
            transitionText.gameObject.SetActive(true);
        }

        public void SetVisible(bool visible)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }
}

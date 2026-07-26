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

        public void Initialize(JobDefinition job)
        {
            jobTitleText.text = job == null ? "Residential Job" : job.DisplayTitle;
            SetVisible(true);
            UpdateMetrics(0f, 0f);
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

        public void SetVisible(bool visible)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }
}

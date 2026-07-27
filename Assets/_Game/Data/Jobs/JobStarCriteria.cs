using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Star Criteria", fileName = "JobStarCriteria")]
    public sealed class JobStarCriteria : ScriptableObject
    {
        [SerializeField, Min(1f)] private float parCompletionTimeSeconds = 150f;
        [SerializeField, Min(1f)] private float efficiencyDistanceTarget = 155f;

        public float ParCompletionTimeSeconds => Mathf.Max(1f, parCompletionTimeSeconds);
        public float EfficiencyDistanceTarget => Mathf.Max(1f, efficiencyDistanceTarget);
        public float ParMowerDistance => EfficiencyDistanceTarget;

        public void Configure(float parTimeSeconds, float parDistance)
        {
            parCompletionTimeSeconds = Mathf.Max(1f, parTimeSeconds);
            efficiencyDistanceTarget = Mathf.Max(1f, parDistance);
        }

        private void OnValidate()
        {
            Configure(parCompletionTimeSeconds, efficiencyDistanceTarget);
        }
    }
}

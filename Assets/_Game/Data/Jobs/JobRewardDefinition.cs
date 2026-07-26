using LawnEmpire.Gameplay.Jobs;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Reward", fileName = "JobReward")]
    public sealed class JobRewardDefinition : ScriptableObject
    {
        [SerializeField, Min(0)] private int baseCashReward = 120;
        [SerializeField, Min(0)] private int performanceCashPerAdditionalStar = 15;
        [SerializeField, Min(0)] private int firstCompletionCashBonus = 50;
        [SerializeField, Min(0)] private int firstCompletionReputation = 20;
        [SerializeField, Min(0)] private int repeatReputation = 2;

        public RewardRules Rules => new RewardRules(
            baseCashReward,
            performanceCashPerAdditionalStar,
            firstCompletionCashBonus,
            firstCompletionReputation,
            repeatReputation);

        public void Configure(
            int baseCash,
            int performanceCashPerStar,
            int firstCashBonus,
            int firstReputation,
            int configuredRepeatReputation)
        {
            baseCashReward = Mathf.Max(0, baseCash);
            performanceCashPerAdditionalStar = Mathf.Max(0, performanceCashPerStar);
            firstCompletionCashBonus = Mathf.Max(0, firstCashBonus);
            firstCompletionReputation = Mathf.Max(0, firstReputation);
            repeatReputation = Mathf.Max(0, configuredRepeatReputation);
        }

        private void OnValidate()
        {
            Configure(
                baseCashReward,
                performanceCashPerAdditionalStar,
                firstCompletionCashBonus,
                firstCompletionReputation,
                repeatReputation);
        }
    }
}

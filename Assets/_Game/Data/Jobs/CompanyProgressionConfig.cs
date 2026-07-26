using System;
using LawnEmpire.Gameplay.Jobs;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Company Progression", fileName = "CompanyProgression")]
    public sealed class CompanyProgressionConfig : ScriptableObject
    {
        [SerializeField] private int[] reputationThresholds = { 0, 100 };

        public int[] ReputationThresholds => reputationThresholds;

        public void Configure(int[] thresholds)
        {
            reputationThresholds = CompanyLevelCalculator.NormalizeThresholds(thresholds);
        }

        private void OnValidate()
        {
            reputationThresholds = CompanyLevelCalculator.NormalizeThresholds(reputationThresholds);
        }
    }
}

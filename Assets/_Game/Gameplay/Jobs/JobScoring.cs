using System;
using System.Collections.Generic;

namespace LawnEmpire.Gameplay.Jobs
{
    public readonly struct StarEvaluation
    {
        public StarEvaluation(int stars, bool completed, bool underParTime, bool underDistanceTarget)
        {
            Stars = stars;
            Completed = completed;
            UnderParTime = underParTime;
            UnderDistanceTarget = underDistanceTarget;
        }

        public int Stars { get; }
        public bool Completed { get; }
        public bool UnderParTime { get; }
        public bool UnderDistanceTarget { get; }
    }

    public static class JobScoringCalculator
    {
        public static StarEvaluation Calculate(
            bool completed,
            float elapsedActiveSeconds,
            float mowerDistance,
            float parTimeSeconds,
            float distanceTarget)
        {
            if (!completed)
            {
                return new StarEvaluation(0, false, false, false);
            }

            float safeElapsed = Math.Max(0f, elapsedActiveSeconds);
            float safeDistance = Math.Max(0f, mowerDistance);
            bool underParTime = parTimeSeconds > 0f && safeElapsed <= parTimeSeconds;
            bool underDistanceTarget = distanceTarget > 0f && safeDistance <= distanceTarget;
            int stars = 1;
            if (underParTime)
            {
                stars = 2;
                if (underDistanceTarget)
                {
                    stars = 3;
                }
            }

            return new StarEvaluation(stars, true, underParTime, underDistanceTarget);
        }
    }

    public readonly struct RewardRules
    {
        public RewardRules(
            int baseCash,
            int performanceCashPerAdditionalStar,
            int firstCompletionCashBonus,
            int firstCompletionReputation,
            int repeatReputation)
        {
            BaseCash = Math.Max(0, baseCash);
            PerformanceCashPerAdditionalStar = Math.Max(0, performanceCashPerAdditionalStar);
            FirstCompletionCashBonus = Math.Max(0, firstCompletionCashBonus);
            FirstCompletionReputation = Math.Max(0, firstCompletionReputation);
            RepeatReputation = Math.Max(0, repeatReputation);
        }

        public int BaseCash { get; }
        public int PerformanceCashPerAdditionalStar { get; }
        public int FirstCompletionCashBonus { get; }
        public int FirstCompletionReputation { get; }
        public int RepeatReputation { get; }
    }

    public readonly struct RewardBreakdown
    {
        public RewardBreakdown(int baseCash, int performanceCash, int firstCompletionCash, int reputation)
        {
            BaseCash = baseCash;
            PerformanceCash = performanceCash;
            FirstCompletionCash = firstCompletionCash;
            Reputation = reputation;
        }

        public int BaseCash { get; }
        public int PerformanceCash { get; }
        public int FirstCompletionCash { get; }
        public int TotalCash => JobRewardCalculator.SaturatingAdd(BaseCash, PerformanceCash, FirstCompletionCash);
        public int Reputation { get; }
    }

    public static class JobRewardCalculator
    {
        public static RewardBreakdown Calculate(RewardRules rules, bool firstCompletion, int earnedStars)
        {
            int safeStars = Math.Max(1, Math.Min(3, earnedStars));
            int performanceCash = SaturatingMultiply(
                rules.PerformanceCashPerAdditionalStar,
                safeStars - 1);
            return new RewardBreakdown(
                rules.BaseCash,
                performanceCash,
                firstCompletion ? rules.FirstCompletionCashBonus : 0,
                firstCompletion ? rules.FirstCompletionReputation : rules.RepeatReputation);
        }

        public static int SaturatingAdd(params int[] values)
        {
            long total = 0;
            foreach (int value in values)
            {
                total += Math.Max(0, value);
                if (total >= int.MaxValue)
                {
                    return int.MaxValue;
                }
            }

            return (int)total;
        }

        private static int SaturatingMultiply(int value, int multiplier)
        {
            long result = (long)Math.Max(0, value) * Math.Max(0, multiplier);
            return result >= int.MaxValue ? int.MaxValue : (int)result;
        }
    }

    public static class CompanyLevelCalculator
    {
        public static int CalculateLevel(int reputation, IReadOnlyList<int> thresholds)
        {
            int safeReputation = Math.Max(0, reputation);
            int level = 1;
            if (thresholds == null)
            {
                return level;
            }

            for (int index = 1; index < thresholds.Count; index++)
            {
                if (safeReputation < Math.Max(0, thresholds[index]))
                {
                    break;
                }

                level = index + 1;
            }

            return level;
        }

        public static float CalculateProgressToNextLevel(int reputation, IReadOnlyList<int> thresholds)
        {
            int level = CalculateLevel(reputation, thresholds);
            if (thresholds == null || level >= thresholds.Count)
            {
                return 1f;
            }

            int lower = Math.Max(0, thresholds[level - 1]);
            int upper = Math.Max(lower + 1, thresholds[level]);
            return Math.Max(0f, Math.Min(1f, (float)(Math.Max(0, reputation) - lower) / (upper - lower)));
        }

        public static int[] NormalizeThresholds(int[] thresholds)
        {
            if (thresholds == null || thresholds.Length == 0)
            {
                return new[] { 0, 100 };
            }

            SortedSet<int> normalized = new SortedSet<int> { 0 };
            foreach (int threshold in thresholds)
            {
                normalized.Add(Math.Max(0, threshold));
            }

            int[] result = new int[normalized.Count];
            normalized.CopyTo(result);
            return result.Length == 1 ? new[] { 0, 100 } : result;
        }
    }
}

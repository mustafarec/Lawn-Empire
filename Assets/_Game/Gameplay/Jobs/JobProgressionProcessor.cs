using LawnEmpire.Data.Jobs;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class JobResult
    {
        public string RunId { get; internal set; }
        public string JobId { get; internal set; }
        public bool IsValid { get; internal set; }
        public bool RewardApplied { get; internal set; }
        public bool FirstCompletion { get; internal set; }
        public int StarsEarned { get; internal set; }
        public bool UnderParTime { get; internal set; }
        public bool UnderDistanceTarget { get; internal set; }
        public float ElapsedActiveSeconds { get; internal set; }
        public float MowerTravelDistance { get; internal set; }
        public float TrimmerTravelDistance { get; internal set; }
        public float EfficiencyDistance { get; internal set; }
        public float ManualLawnProgress { get; internal set; }
        public float FinalLawnProgress { get; internal set; }
        public float ParTimeSeconds { get; internal set; }
        public float DistanceTarget { get; internal set; }
        public int BaseCash { get; internal set; }
        public int PerformanceCash { get; internal set; }
        public int FirstCompletionCash { get; internal set; }
        public int TotalCash { get; internal set; }
        public int ReputationEarned { get; internal set; }
        public bool NewBestStars { get; internal set; }
        public bool NewBestTime { get; internal set; }
        public bool NewBestDistance { get; internal set; }
        public int CompletedTaskCount { get; internal set; }
    }

    public static class JobProgressionProcessor
    {
        public static JobResult Process(PlayerProfile profile, JobDefinition job, JobSessionSnapshot run)
        {
            JobResult result = CreateResult(job, run);
            if (profile == null ||
                job == null ||
                !job.IsConfigured ||
                !run.AllTasksCompleted ||
                run.FinalLawnProgress < 0.9999f ||
                !string.Equals(job.StableId, run.JobId, System.StringComparison.Ordinal))
            {
                return result;
            }

            StarEvaluation stars = JobScoringCalculator.Calculate(
                true,
                run.ElapsedActiveSeconds,
                run.TotalToolDistance,
                job.StarCriteria.ParCompletionTimeSeconds,
                job.StarCriteria.ParMowerDistance);
            result.IsValid = true;
            result.StarsEarned = stars.Stars;
            result.UnderParTime = stars.UnderParTime;
            result.UnderDistanceTarget = stars.UnderDistanceTarget;

            JobProgress progress = profile.GetOrCreateJobProgress(job.StableId);
            if (string.Equals(progress.LastRewardedRunId, run.RunId, System.StringComparison.Ordinal))
            {
                return result;
            }

            bool firstCompletion = !progress.Completed;
            if (!firstCompletion && !job.Repeatable)
            {
                return result;
            }

            RewardBreakdown reward = JobRewardCalculator.Calculate(job.Reward.Rules, firstCompletion, stars.Stars);
            result.RewardApplied = true;
            result.FirstCompletion = firstCompletion;
            result.BaseCash = reward.BaseCash;
            result.PerformanceCash = reward.PerformanceCash;
            result.FirstCompletionCash = reward.FirstCompletionCash;
            result.TotalCash = reward.TotalCash;
            result.ReputationEarned = reward.Reputation;
            result.NewBestStars = stars.Stars > progress.BestStars;
            result.NewBestTime = progress.BestCompletionTimeSeconds < 0f ||
                                 run.ElapsedActiveSeconds < progress.BestCompletionTimeSeconds;
            result.NewBestDistance = progress.BestEfficiencyDistance < 0f ||
                                     run.TotalToolDistance < progress.BestEfficiencyDistance;

            profile.AddRewards(reward.TotalCash, reward.Reputation);
            progress.Completed = true;
            progress.FirstCompletionRewardClaimed |= firstCompletion;
            progress.LastRewardedRunId = run.RunId;
            if (result.NewBestStars)
            {
                progress.BestStars = stars.Stars;
            }

            if (result.NewBestTime)
            {
                progress.BestCompletionTimeSeconds = run.ElapsedActiveSeconds;
            }

            if (result.NewBestDistance)
            {
                progress.BestEfficiencyDistance = run.TotalToolDistance;
                progress.BestMowerDistance = run.MowerTravelDistance;
                progress.BestTrimmerDistance = run.TrimmerTravelDistance;
            }

            return result;
        }

        private static JobResult CreateResult(JobDefinition job, JobSessionSnapshot run)
        {
            return new JobResult
            {
                RunId = run.RunId,
                JobId = run.JobId,
                ElapsedActiveSeconds = run.ElapsedActiveSeconds,
                MowerTravelDistance = run.MowerTravelDistance,
                TrimmerTravelDistance = run.TrimmerTravelDistance,
                EfficiencyDistance = run.TotalToolDistance,
                CompletedTaskCount = run.CompletedTaskCount,
                ManualLawnProgress = run.ManualLawnProgress,
                FinalLawnProgress = run.FinalLawnProgress,
                ParTimeSeconds = job?.StarCriteria == null ? 0f : job.StarCriteria.ParCompletionTimeSeconds,
                DistanceTarget = job?.StarCriteria == null ? 0f : job.StarCriteria.EfficiencyDistanceTarget
            };
        }
    }
}

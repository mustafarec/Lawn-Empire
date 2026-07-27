using System;
using System.Collections.Generic;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class JobProgress
    {
        public JobProgress(string jobId)
        {
            JobId = jobId;
        }

        public string JobId { get; }
        public bool Completed { get; internal set; }
        public int BestStars { get; internal set; }
        public float BestCompletionTimeSeconds { get; internal set; } = -1f;
        public float BestMowerDistance { get; internal set; } = -1f;
        public float BestTrimmerDistance { get; internal set; } = -1f;
        public float BestEfficiencyDistance { get; internal set; } = -1f;
        public bool FirstCompletionRewardClaimed { get; internal set; }
        public string LastRewardedRunId { get; internal set; } = string.Empty;
    }

    public sealed class PlayerSettings
    {
        public bool HapticsEnabled { get; set; }
    }

    public sealed class PlayerProfile
    {
        private readonly Dictionary<string, JobProgress> _jobProgress =
            new Dictionary<string, JobProgress>(StringComparer.Ordinal);

        public int Cash { get; private set; }
        public int Reputation { get; private set; }
        public int CompanyLevel { get; private set; } = 1;
        public PlayerSettings Settings { get; } = new PlayerSettings();
        public IEnumerable<JobProgress> JobProgressEntries => _jobProgress.Values;

        public JobProgress FindJobProgress(string jobId)
        {
            return !string.IsNullOrWhiteSpace(jobId) && _jobProgress.TryGetValue(jobId, out JobProgress progress)
                ? progress
                : null;
        }

        public bool HasCompleted(string jobId)
        {
            return FindJobProgress(jobId)?.Completed == true;
        }

        internal JobProgress GetOrCreateJobProgress(string jobId)
        {
            if (!_jobProgress.TryGetValue(jobId, out JobProgress progress))
            {
                progress = new JobProgress(jobId);
                _jobProgress.Add(jobId, progress);
            }

            return progress;
        }

        internal void AddRewards(int cash, int reputation)
        {
            Cash = JobRewardCalculator.SaturatingAdd(Cash, cash);
            Reputation = JobRewardCalculator.SaturatingAdd(Reputation, reputation);
        }

        internal void SetCompanyLevel(int level)
        {
            CompanyLevel = Math.Max(1, level);
        }

        internal void RestoreBalances(int cash, int reputation, int companyLevel, bool hapticsEnabled)
        {
            Cash = Math.Max(0, cash);
            Reputation = Math.Max(0, reputation);
            CompanyLevel = Math.Max(1, companyLevel);
            Settings.HapticsEnabled = hapticsEnabled;
        }

        internal void RestoreJobProgress(
            string jobId,
            bool completed,
            int bestStars,
            float bestCompletionTimeSeconds,
            float bestMowerDistance,
            bool firstCompletionRewardClaimed,
            string lastRewardedRunId)
        {
            RestoreJobProgress(
                jobId,
                completed,
                bestStars,
                bestCompletionTimeSeconds,
                bestMowerDistance,
                -1f,
                bestMowerDistance,
                firstCompletionRewardClaimed,
                lastRewardedRunId);
        }

        internal void RestoreJobProgress(
            string jobId,
            bool completed,
            int bestStars,
            float bestCompletionTimeSeconds,
            float bestMowerDistance,
            float bestTrimmerDistance,
            float bestEfficiencyDistance,
            bool firstCompletionRewardClaimed,
            string lastRewardedRunId)
        {
            if (string.IsNullOrWhiteSpace(jobId))
            {
                return;
            }

            JobProgress progress = GetOrCreateJobProgress(jobId);
            progress.Completed = completed;
            progress.BestStars = Math.Max(0, Math.Min(3, bestStars));
            progress.BestCompletionTimeSeconds = bestCompletionTimeSeconds < 0f ? -1f : bestCompletionTimeSeconds;
            progress.BestMowerDistance = bestMowerDistance < 0f ? -1f : bestMowerDistance;
            progress.BestTrimmerDistance = bestTrimmerDistance < 0f ? -1f : bestTrimmerDistance;
            progress.BestEfficiencyDistance = bestEfficiencyDistance < 0f ? -1f : bestEfficiencyDistance;
            progress.FirstCompletionRewardClaimed = firstCompletionRewardClaimed;
            progress.LastRewardedRunId = lastRewardedRunId ?? string.Empty;
        }
    }
}

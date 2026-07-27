using System;

namespace LawnEmpire.Gameplay.Jobs
{
    public enum JobSessionState
    {
        Selected,
        Active,
        Paused,
        Completed,
        Abandoned
    }

    public readonly struct JobSessionSnapshot
    {
        public JobSessionSnapshot(
            string runId,
            string jobId,
            double startTimestamp,
            double completionTimestamp,
            float elapsedActiveSeconds,
            float mowerTravelDistance,
            float manualLawnProgress,
            float finalLawnProgress,
            bool completed)
            : this(
                runId,
                jobId,
                startTimestamp,
                completionTimestamp,
                elapsedActiveSeconds,
                mowerTravelDistance,
                0f,
                manualLawnProgress,
                finalLawnProgress,
                completed ? 1 : 0,
                1,
                completed)
        {
        }

        public JobSessionSnapshot(
            string runId,
            string jobId,
            double startTimestamp,
            double completionTimestamp,
            float elapsedActiveSeconds,
            float mowerTravelDistance,
            float trimmerTravelDistance,
            float manualLawnProgress,
            float finalLawnProgress,
            int completedTaskCount,
            int requiredTaskCount,
            bool completed)
        {
            RunId = runId;
            JobId = jobId;
            StartTimestamp = startTimestamp;
            CompletionTimestamp = completionTimestamp;
            ElapsedActiveSeconds = elapsedActiveSeconds;
            MowerTravelDistance = mowerTravelDistance;
            TrimmerTravelDistance = trimmerTravelDistance;
            ManualLawnProgress = manualLawnProgress;
            FinalLawnProgress = finalLawnProgress;
            CompletedTaskCount = Math.Max(0, completedTaskCount);
            RequiredTaskCount = Math.Max(1, requiredTaskCount);
            Completed = completed;
        }

        public string RunId { get; }
        public string JobId { get; }
        public double StartTimestamp { get; }
        public double CompletionTimestamp { get; }
        public float ElapsedActiveSeconds { get; }
        public float MowerTravelDistance { get; }
        public float TrimmerTravelDistance { get; }
        public float TotalToolDistance => MowerTravelDistance + TrimmerTravelDistance;
        public float ManualLawnProgress { get; }
        public float FinalLawnProgress { get; }
        public int CompletedTaskCount { get; }
        public int RequiredTaskCount { get; }
        public bool AllTasksCompleted => Completed && CompletedTaskCount >= RequiredTaskCount;
        public bool Completed { get; }
    }

    public sealed class JobSession
    {
        private double _lastActiveTimestamp;

        public JobSession(string jobId, string runId = null)
        {
            if (string.IsNullOrWhiteSpace(jobId))
            {
                throw new ArgumentException("A job session requires a stable job ID.", nameof(jobId));
            }

            JobId = jobId;
            RunId = string.IsNullOrWhiteSpace(runId) ? Guid.NewGuid().ToString("N") : runId;
        }

        public string RunId { get; }
        public string JobId { get; }
        public JobSessionState State { get; private set; } = JobSessionState.Selected;
        public double StartTimestamp { get; private set; }
        public double CompletionTimestamp { get; private set; }
        public float ElapsedActiveSeconds { get; private set; }
        public float MowerTravelDistance { get; private set; }
        public float TrimmerTravelDistance { get; private set; }
        public float ManualLawnProgress { get; private set; }
        public float FinalLawnProgress { get; private set; }
        public int CompletedTaskCount { get; private set; }
        public int RequiredTaskCount { get; private set; } = 1;

        public void ConfigureRequiredTasks(int count)
        {
            if (State == JobSessionState.Selected)
            {
                RequiredTaskCount = Math.Max(1, count);
            }
        }

        public void Start(double monotonicTimestamp)
        {
            if (State != JobSessionState.Selected)
            {
                return;
            }

            StartTimestamp = Math.Max(0d, monotonicTimestamp);
            _lastActiveTimestamp = StartTimestamp;
            State = JobSessionState.Active;
        }

        public void Tick(double monotonicTimestamp, float travelDistanceDelta)
        {
            Tick(monotonicTimestamp, travelDistanceDelta, 0f);
        }

        public void Tick(double monotonicTimestamp, float mowerDistanceDelta, float trimmerDistanceDelta)
        {
            if (State != JobSessionState.Active)
            {
                return;
            }

            AddActiveTime(monotonicTimestamp);
            MowerTravelDistance += Math.Max(0f, mowerDistanceDelta);
            TrimmerTravelDistance += Math.Max(0f, trimmerDistanceDelta);
        }

        public bool MarkTaskCompleted()
        {
            if ((State != JobSessionState.Active && State != JobSessionState.Paused) ||
                CompletedTaskCount >= RequiredTaskCount)
            {
                return false;
            }

            CompletedTaskCount++;
            return true;
        }

        public void Pause(double monotonicTimestamp)
        {
            if (State != JobSessionState.Active)
            {
                return;
            }

            AddActiveTime(monotonicTimestamp);
            State = JobSessionState.Paused;
        }

        public void Resume(double monotonicTimestamp)
        {
            if (State != JobSessionState.Paused)
            {
                return;
            }

            _lastActiveTimestamp = Math.Max(0d, monotonicTimestamp);
            State = JobSessionState.Active;
        }

        public void Complete(double monotonicTimestamp, float manualProgress, float finalProgress)
        {
            if (State != JobSessionState.Active && State != JobSessionState.Paused)
            {
                return;
            }

            if (CompletedTaskCount == 0 && RequiredTaskCount == 1)
            {
                CompletedTaskCount = 1;
            }

            if (CompletedTaskCount < RequiredTaskCount)
            {
                return;
            }

            if (State == JobSessionState.Active)
            {
                AddActiveTime(monotonicTimestamp);
            }

            CompletionTimestamp = Math.Max(StartTimestamp, monotonicTimestamp);
            ManualLawnProgress = Math.Max(0f, Math.Min(1f, manualProgress));
            FinalLawnProgress = Math.Max(0f, Math.Min(1f, finalProgress));
            State = JobSessionState.Completed;
        }

        public void Abandon(double monotonicTimestamp)
        {
            if (State == JobSessionState.Completed || State == JobSessionState.Abandoned)
            {
                return;
            }

            if (State == JobSessionState.Active)
            {
                AddActiveTime(monotonicTimestamp);
            }

            CompletionTimestamp = Math.Max(StartTimestamp, monotonicTimestamp);
            State = JobSessionState.Abandoned;
        }

        public JobSessionSnapshot CreateSnapshot()
        {
            return new JobSessionSnapshot(
                RunId,
                JobId,
                StartTimestamp,
                CompletionTimestamp,
                ElapsedActiveSeconds,
                MowerTravelDistance,
                TrimmerTravelDistance,
                ManualLawnProgress,
                FinalLawnProgress,
                CompletedTaskCount,
                RequiredTaskCount,
                State == JobSessionState.Completed);
        }

        private void AddActiveTime(double monotonicTimestamp)
        {
            double safeTimestamp = Math.Max(_lastActiveTimestamp, monotonicTimestamp);
            ElapsedActiveSeconds += (float)(safeTimestamp - _lastActiveTimestamp);
            _lastActiveTimestamp = safeTimestamp;
        }
    }
}

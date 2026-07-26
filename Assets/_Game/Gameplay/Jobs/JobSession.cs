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
        {
            RunId = runId;
            JobId = jobId;
            StartTimestamp = startTimestamp;
            CompletionTimestamp = completionTimestamp;
            ElapsedActiveSeconds = elapsedActiveSeconds;
            MowerTravelDistance = mowerTravelDistance;
            ManualLawnProgress = manualLawnProgress;
            FinalLawnProgress = finalLawnProgress;
            Completed = completed;
        }

        public string RunId { get; }
        public string JobId { get; }
        public double StartTimestamp { get; }
        public double CompletionTimestamp { get; }
        public float ElapsedActiveSeconds { get; }
        public float MowerTravelDistance { get; }
        public float ManualLawnProgress { get; }
        public float FinalLawnProgress { get; }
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
        public float ManualLawnProgress { get; private set; }
        public float FinalLawnProgress { get; private set; }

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
            if (State != JobSessionState.Active)
            {
                return;
            }

            AddActiveTime(monotonicTimestamp);
            MowerTravelDistance += Math.Max(0f, travelDistanceDelta);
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
                ManualLawnProgress,
                FinalLawnProgress,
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

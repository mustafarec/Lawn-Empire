using System;
using System.Collections;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Services;
using UnityEngine;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class JobTaskSequence
    {
        private readonly bool[] _completed;

        public JobTaskSequence(int taskCount)
        {
            _completed = taskCount > 0 ? new bool[taskCount] : Array.Empty<bool>();
        }

        public int TaskCount => _completed.Length;
        public int CurrentIndex { get; private set; } = -1;
        public bool IsComplete => TaskCount > 0 && CurrentIndex >= TaskCount;

        public bool Start()
        {
            if (TaskCount == 0 || CurrentIndex >= 0)
            {
                return false;
            }

            CurrentIndex = 0;
            return true;
        }

        public bool TryCompleteCurrent()
        {
            if (CurrentIndex < 0 || CurrentIndex >= TaskCount || _completed[CurrentIndex])
            {
                return false;
            }

            _completed[CurrentIndex] = true;
            CurrentIndex++;
            return true;
        }

        public void Reset()
        {
            Array.Clear(_completed, 0, _completed.Length);
            CurrentIndex = -1;
        }
    }

    public interface IJobTaskProgressSource
    {
        float NormalizedProgress { get; }
        event Action<float> ProgressChanged;
    }

    public interface IJobTask
    {
        string StableTaskId { get; }
        string DisplayName { get; }
        ToolDefinition Tool { get; }
        bool IsComplete { get; }
        event Action Completed;
        void ResetTask();
    }

    public interface IJobTaskController : IJobTask, IJobTaskProgressSource
    {
        bool IsActive { get; }
        Transform FollowTarget { get; }
        void Activate(ToolRuntimeContext context);
        void Deactivate();
    }

    public readonly struct ToolRuntimeContext
    {
        public ToolRuntimeContext(JobSession session, Action<string, string> analytics)
        {
            Session = session;
            Analytics = analytics;
        }

        public JobSession Session { get; }
        public Action<string, string> Analytics { get; }
    }

    public sealed class JobTaskCoordinator : MonoBehaviour
    {
        [SerializeField] private JobDefinition job;
        [SerializeField] private MonoBehaviour[] taskControllers = Array.Empty<MonoBehaviour>();
        [SerializeField, Min(0f)] private float transitionDelaySeconds = 0.65f;

        private IJobTaskController[] _tasks = Array.Empty<IJobTaskController>();
        private ToolRuntimeContext _context;
        private bool _started;
        private bool _allCompleted;
        private Coroutine _transition;
        private JobTaskSequence _sequence;

        public event Action<int, IJobTaskController> TaskActivated;
        public event Action<int, IJobTaskController> TaskCompleted;
        public event Action AllTasksCompleted;

        public int CurrentTaskIndex => _sequence?.CurrentIndex ?? -1;
        public int TaskCount => _tasks.Length;
        public IJobTaskController CurrentTask =>
            CurrentTaskIndex >= 0 && CurrentTaskIndex < _tasks.Length ? _tasks[CurrentTaskIndex] : null;
        public float OverallProgress
        {
            get
            {
                if (_tasks.Length == 0)
                {
                    return 0f;
                }

                float total = 0f;
                for (int index = 0; index < _tasks.Length; index++)
                {
                    total += Mathf.Clamp01(_tasks[index].NormalizedProgress);
                }

                return total / _tasks.Length;
            }
        }

        public bool IsConfigured
        {
            get
            {
                if (job == null ||
                    !job.HasValidTaskConfiguration() ||
                    taskControllers == null ||
                    taskControllers.Length != job.RequiredTasks.Length)
                {
                    return false;
                }

                for (int index = 0; index < taskControllers.Length; index++)
                {
                    if (!(taskControllers[index] is IJobTaskController task) ||
                        !string.Equals(task.StableTaskId, job.RequiredTasks[index].StableTaskId, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Configure(JobDefinition definition, MonoBehaviour[] orderedTaskControllers)
        {
            job = definition;
            taskControllers = orderedTaskControllers ?? Array.Empty<MonoBehaviour>();
        }

        public bool Begin(ToolRuntimeContext context)
        {
            if (_started || !BuildTaskArray())
            {
                return false;
            }

            _context = context;
            _started = true;
            _allCompleted = false;
            _sequence = new JobTaskSequence(_tasks.Length);
            _sequence.Start();
            ActivateCurrent();
            return true;
        }

        public void ResetTasks()
        {
            UnsubscribeCurrent();
            for (int index = 0; index < _tasks.Length; index++)
            {
                _tasks[index].Deactivate();
                _tasks[index].ResetTask();
            }

            _sequence?.Reset();
            _started = false;
            _allCompleted = false;
        }

        private bool BuildTaskArray()
        {
            if (!IsConfigured)
            {
                Debug.LogError("JobTaskCoordinator task order does not match its JobDefinition.", this);
                return false;
            }

            _tasks = new IJobTaskController[taskControllers.Length];
            for (int index = 0; index < taskControllers.Length; index++)
            {
                _tasks[index] = (IJobTaskController)taskControllers[index];
            }

            return true;
        }

        private void ActivateCurrent()
        {
            IJobTaskController current = CurrentTask;
            if (current == null || current.IsComplete)
            {
                return;
            }

            current.Completed += HandleCurrentCompleted;
            current.Activate(_context);
            _context.Analytics?.Invoke(AnalyticsEvents.JobTaskStarted, current.StableTaskId);
            if (current.Tool != null)
            {
                _context.Analytics?.Invoke(AnalyticsEvents.ToolActivated, current.Tool.StableId);
            }

            TaskActivated?.Invoke(CurrentTaskIndex, current);
        }

        private void HandleCurrentCompleted()
        {
            if (_allCompleted || CurrentTask == null || !CurrentTask.IsComplete)
            {
                return;
            }

            IJobTaskController completed = CurrentTask;
            UnsubscribeCurrent();
            completed.Deactivate();
            _context.Analytics?.Invoke(AnalyticsEvents.JobTaskCompleted, completed.StableTaskId);
            TaskCompleted?.Invoke(CurrentTaskIndex, completed);
            if (!_sequence.TryCompleteCurrent())
            {
                return;
            }

            if (!_sequence.IsComplete)
            {
                _transition = StartCoroutine(ActivateAfterTransition());
                return;
            }

            _allCompleted = true;
            AllTasksCompleted?.Invoke();
        }

        private IEnumerator ActivateAfterTransition()
        {
            if (transitionDelaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(transitionDelaySeconds);
            }

            _transition = null;
            ActivateCurrent();
        }

        private void UnsubscribeCurrent()
        {
            if (CurrentTask != null)
            {
                CurrentTask.Completed -= HandleCurrentCompleted;
            }
        }

        private void OnDestroy()
        {
            if (_transition != null)
            {
                StopCoroutine(_transition);
            }

            UnsubscribeCurrent();
        }
    }
}

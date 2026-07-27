using System;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using UnityEngine;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class MowingJobTaskController : MonoBehaviour, IJobTaskController
    {
        [SerializeField] private string stableTaskId = "mow_lawn";
        [SerializeField] private string displayName = "Mowing";
        [SerializeField] private ToolDefinition tool;
        [SerializeField] private PrototypeGameFlow flow;
        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController movement;
        [SerializeField] private GameObject mowerRoot;

        private bool _complete;

        public event Action<float> ProgressChanged;
        public event Action Completed;

        public string StableTaskId => stableTaskId;
        public string DisplayName => displayName;
        public ToolDefinition Tool => tool;
        public float NormalizedProgress => lawn == null || !lawn.IsInitialized ? 0f : lawn.Grid.Progress;
        public bool IsComplete => _complete;
        public bool IsActive { get; private set; }
        public Transform FollowTarget => movement == null ? null : movement.transform;
        public float ManualProgress { get; private set; }

        public void Configure(
            string taskId,
            string taskName,
            ToolDefinition taskTool,
            PrototypeGameFlow mowingFlow,
            LawnGridController lawnController,
            MowerMovementController mowerMovement,
            GameObject mowerGameplayRoot)
        {
            stableTaskId = taskId?.Trim() ?? string.Empty;
            displayName = taskName?.Trim() ?? string.Empty;
            tool = taskTool;
            flow = mowingFlow;
            lawn = lawnController;
            movement = mowerMovement;
            mowerRoot = mowerGameplayRoot;
        }

        private void Awake()
        {
            if (flow != null)
            {
                flow.CompletionThresholdReached += HandleThreshold;
                flow.CompletionPresented += HandleCompletion;
            }

            if (lawn != null)
            {
                lawn.ProgressChanged += HandleProgress;
            }
        }

        public void Activate(ToolRuntimeContext context)
        {
            if (_complete || IsActive)
            {
                return;
            }

            IsActive = true;
            mowerRoot?.SetActive(true);
            movement?.SetInputEnabled(true);
        }

        public void Deactivate()
        {
            IsActive = false;
            movement?.SetInputEnabled(false);
            if (_complete)
            {
                mowerRoot?.SetActive(false);
            }
        }

        public void ResetTask()
        {
            _complete = false;
            ManualProgress = 0f;
        }

        private void HandleProgress(float progress)
        {
            if (IsActive)
            {
                ProgressChanged?.Invoke(Mathf.Clamp01(progress));
            }
        }

        private void HandleThreshold(float progress)
        {
            if (IsActive)
            {
                ManualProgress = Mathf.Clamp01(progress);
            }
        }

        private void HandleCompletion()
        {
            if (!IsActive || _complete)
            {
                return;
            }

            _complete = true;
            ProgressChanged?.Invoke(1f);
            Completed?.Invoke();
        }

        private void OnDestroy()
        {
            if (flow != null)
            {
                flow.CompletionThresholdReached -= HandleThreshold;
                flow.CompletionPresented -= HandleCompletion;
            }

            if (lawn != null)
            {
                lawn.ProgressChanged -= HandleProgress;
            }
        }
    }
}

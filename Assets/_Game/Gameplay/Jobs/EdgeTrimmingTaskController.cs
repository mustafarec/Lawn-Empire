using System;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Trimming;
using LawnEmpire.Input;
using LawnEmpire.Services;
using UnityEngine;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class EdgeTrimmingTaskController : MonoBehaviour, IJobTaskController
    {
        [SerializeField] private string stableTaskId = "trim_edges";
        [SerializeField] private string displayName = "Edge Trimming";
        [SerializeField] private ToolDefinition tool;
        [SerializeField] private EdgePathDefinition edgePaths;
        [SerializeField] private GameObject gameplayRoot;
        [SerializeField] private TrimmerMovementController movement;
        [SerializeField] private EdgeTrimDetector detector;
        [SerializeField] private VirtualJoystickInputSource joystick;

        private EdgeState _state;
        private ToolRuntimeContext _context;
        private bool _complete;

        public event Action<float> ProgressChanged;
        public event Action Completed;

        public string StableTaskId => stableTaskId;
        public string DisplayName => displayName;
        public ToolDefinition Tool => tool;
        public float NormalizedProgress => _state?.Progress ?? 0f;
        public bool IsComplete => _complete;
        public bool IsActive { get; private set; }
        public Transform FollowTarget => movement == null ? null : movement.transform;
        public float TravelDistance => movement == null ? 0f : movement.TravelDistance;

        public void Configure(
            string taskId,
            string taskName,
            ToolDefinition taskTool,
            EdgePathDefinition paths,
            GameObject root,
            TrimmerMovementController trimmerMovement,
            EdgeTrimDetector trimDetector,
            VirtualJoystickInputSource virtualJoystick)
        {
            stableTaskId = taskId?.Trim() ?? string.Empty;
            displayName = taskName?.Trim() ?? string.Empty;
            tool = taskTool;
            edgePaths = paths;
            gameplayRoot = root;
            movement = trimmerMovement;
            detector = trimDetector;
            joystick = virtualJoystick;
        }

        public void Activate(ToolRuntimeContext context)
        {
            if (_complete || IsActive || edgePaths == null)
            {
                return;
            }

            _context = context;
            gameplayRoot?.SetActive(true);
            if (_state == null)
            {
                _state = edgePaths.CreateState();
                detector.Initialize(_state);
                detector.SegmentsTrimmed += HandleSegmentsTrimmed;
            }

            IsActive = true;
            movement.ResetTravel();
            movement.SetInputEnabled(true);
            detector.SetCuttingEnabled(true);
            joystick?.SetPresentationVisible(true);
            ProgressChanged?.Invoke(_state.Progress);
        }

        public void Deactivate()
        {
            IsActive = false;
            movement?.SetInputEnabled(false);
            detector?.SetCuttingEnabled(false);
            joystick?.SetPresentationVisible(false);
        }

        public void ResetTask()
        {
            _complete = false;
            _state?.Reset();
            movement?.ResetTravel();
        }

        private void HandleSegmentsTrimmed(int count)
        {
            if (!IsActive || _state == null || count <= 0)
            {
                return;
            }

            _context.Analytics?.Invoke(AnalyticsEvents.EdgeSegmentTrimmed, count.ToString());
            ProgressChanged?.Invoke(_state.Progress);
            if (!_complete && _state.IsComplete)
            {
                _complete = true;
                detector.SetCuttingEnabled(false);
                movement.SetInputEnabled(false);
                Completed?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (detector != null)
            {
                detector.SegmentsTrimmed -= HandleSegmentsTrimmed;
            }
        }
    }
}

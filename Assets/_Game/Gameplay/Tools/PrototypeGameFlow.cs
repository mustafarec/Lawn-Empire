using System;
using System.Collections;
using LawnEmpire.Data;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Services;
using LawnEmpire.UI;
using UnityEngine;

namespace LawnEmpire.Gameplay.Tools
{
    public enum PrototypeState
    {
        Initializing,
        Playing,
        Completing,
        Completed
    }

    public sealed class PrototypeGameFlow : MonoBehaviour
    {
        private const float CleanupProgressDuration = 0.35f;

        [SerializeField] private LawnPrototypeConfig lawnConfig;
        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController mowerMovement;
        [SerializeField] private MowerCutDetector cutDetector;
        [SerializeField] private PrototypeUIController ui;
        [SerializeField] private MowingFeedbackController feedback;
        [SerializeField] private IsometricFollowCamera followCamera;
        [SerializeField] private bool presentPrototypeCompletion = true;

        private Vector3 _mowerStartPosition;
        private Quaternion _mowerStartRotation;
        private Coroutine _completionSequence;

        public event Action CompletionPresented;
        public event Action<float> CompletionThresholdReached;

        public PrototypeState State { get; private set; } = PrototypeState.Initializing;
        public int CompletionPresentationCount { get; private set; }
        public float LastManualProgress { get; private set; }
        public bool PresentsPrototypeCompletion => presentPrototypeCompletion;
        public bool IsConfigured =>
            lawnConfig != null &&
            lawn != null &&
            mowerMovement != null &&
            cutDetector != null &&
            ui != null &&
            followCamera != null;

        public void Configure(
            LawnPrototypeConfig config,
            LawnGridController lawnController,
            MowerMovementController movement,
            MowerCutDetector detector,
            PrototypeUIController uiController,
            MowingFeedbackController feedbackController,
            IsometricFollowCamera camera)
        {
            lawnConfig = config;
            lawn = lawnController;
            mowerMovement = movement;
            cutDetector = detector;
            ui = uiController;
            feedback = feedbackController;
            followCamera = camera;
        }

        public void SetPrototypeCompletionPresentation(bool shouldPresent)
        {
            presentPrototypeCompletion = shouldPresent;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("PrototypeGameFlow has missing required references.", this);
                enabled = false;
                return;
            }

            _mowerStartPosition = mowerMovement.transform.position;
            _mowerStartRotation = mowerMovement.transform.rotation;
            lawn.ProgressChanged += HandleProgressChanged;
            ui.RestartRequested += RestartPrototype;
        }

        private void Start()
        {
            RestartPrototype();
        }

        private void OnDestroy()
        {
            if (lawn != null)
            {
                lawn.ProgressChanged -= HandleProgressChanged;
            }

            if (ui != null)
            {
                ui.RestartRequested -= RestartPrototype;
            }
        }

        public void RestartPrototype()
        {
            if (!IsConfigured || !lawn.IsInitialized)
            {
                Debug.LogError("Cannot restart mowing prototype before required systems are initialized.", this);
                return;
            }

            if (_completionSequence != null)
            {
                StopCoroutine(_completionSequence);
                _completionSequence = null;
            }

            State = PrototypeState.Initializing;
            CompletionPresentationCount = 0;
            LastManualProgress = 0f;
            lawn.ResetLawn();
            mowerMovement.ResetTo(_mowerStartPosition, _mowerStartRotation);
            feedback?.ResetFeedback();
            followCamera.ResetCompletionOverview();
            ui.SetGameplayPresentationVisible(true);
            ui.SetProgress(0f);
            ui.ShowCompletion(false);
            cutDetector.SetCuttingEnabled(true);
            mowerMovement.SetInputEnabled(true);
            State = PrototypeState.Playing;
        }

        private void HandleProgressChanged(float progress)
        {
            if (State != PrototypeState.Completing)
            {
                ui.SetProgress(progress);
            }

            if (State != PrototypeState.Playing || !lawn.Grid.IsComplete(lawnConfig.CompletionThreshold))
            {
                return;
            }

            State = PrototypeState.Completing;
            mowerMovement.SetInputEnabled(false);
            cutDetector.SetCuttingEnabled(false);
            feedback?.ResetFeedback();
            ui.SetGameplayPresentationVisible(false);
            LastManualProgress = progress;
            CompletionThresholdReached?.Invoke(progress);
            _completionSequence = StartCoroutine(CompletePresentation(progress));
        }

        private IEnumerator CompletePresentation(float displayedProgress)
        {
            lawn.CompleteRemainingCells();
            float elapsed = 0f;
            while (elapsed < CleanupProgressDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / CleanupProgressDuration));
                ui.SetProgress(Mathf.Lerp(displayedProgress, 1f, normalized));
                yield return null;
            }

            ui.SetProgress(1f);
            followCamera.BeginCompletionOverview();

            elapsed = 0f;
            while (elapsed < followCamera.CompletionRevealDelay)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            State = PrototypeState.Completed;
            CompletionPresentationCount++;
            if (presentPrototypeCompletion)
            {
                ui.ShowCompletion(true);
            }

            CompletionPresented?.Invoke();
            _completionSequence = null;
        }
    }
}

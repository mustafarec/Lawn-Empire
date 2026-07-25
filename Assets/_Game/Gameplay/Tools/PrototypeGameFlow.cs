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
        Completed
    }

    public sealed class PrototypeGameFlow : MonoBehaviour
    {
        [SerializeField] private LawnPrototypeConfig lawnConfig;
        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController mowerMovement;
        [SerializeField] private MowerCutDetector cutDetector;
        [SerializeField] private PrototypeUIController ui;
        [SerializeField] private MowingFeedbackController feedback;

        private Vector3 _mowerStartPosition;
        private Quaternion _mowerStartRotation;

        public PrototypeState State { get; private set; } = PrototypeState.Initializing;
        public bool IsConfigured => lawnConfig != null && lawn != null && mowerMovement != null && cutDetector != null && ui != null;

        public void Configure(
            LawnPrototypeConfig config,
            LawnGridController lawnController,
            MowerMovementController movement,
            MowerCutDetector detector,
            PrototypeUIController uiController,
            MowingFeedbackController feedbackController)
        {
            lawnConfig = config;
            lawn = lawnController;
            mowerMovement = movement;
            cutDetector = detector;
            ui = uiController;
            feedback = feedbackController;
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

            State = PrototypeState.Initializing;
            lawn.ResetLawn();
            mowerMovement.ResetTo(_mowerStartPosition, _mowerStartRotation);
            feedback?.ResetFeedback();
            ui.SetProgress(0f);
            ui.ShowCompletion(false);
            cutDetector.SetCuttingEnabled(true);
            mowerMovement.SetInputEnabled(true);
            State = PrototypeState.Playing;
        }

        private void HandleProgressChanged(float progress)
        {
            ui.SetProgress(progress);
            if (State != PrototypeState.Playing || !lawn.Grid.IsComplete(lawnConfig.CompletionThreshold))
            {
                return;
            }

            State = PrototypeState.Completed;
            mowerMovement.SetInputEnabled(false);
            cutDetector.SetCuttingEnabled(false);
            feedback?.ResetFeedback();
            ui.ShowCompletion(true);
        }
    }
}

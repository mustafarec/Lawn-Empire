using LawnEmpire.Data;
using UnityEngine;

namespace LawnEmpire.Services
{
    public sealed class MowingFeedbackController : MonoBehaviour
    {
        [SerializeField] private FeedbackConfig config;
        [SerializeField] private ParticleSystem cutParticles;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private MonoBehaviour cameraFeedbackSource;

        private IAudioFeedback _audio;
        private IHapticFeedback _haptics;
        private ICameraFeedback _camera;
        private float _nextFeedbackTime;

        public bool IsConfigured => config != null;

        public void Configure(FeedbackConfig feedbackConfig, ParticleSystem particles, AudioSource source, MonoBehaviour cameraFeedback)
        {
            config = feedbackConfig;
            cutParticles = particles;
            audioSource = source;
            cameraFeedbackSource = cameraFeedback;
        }

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError("MowingFeedbackController requires a feedback config.", this);
                enabled = false;
                return;
            }

            _audio = new OptionalAudioFeedback(audioSource, config.MowingClip);
            _haptics = new NoOpHapticFeedback();
            _camera = cameraFeedbackSource as ICameraFeedback;
        }

        public void ReportCut(int newlyCutCells, Vector3 worldPosition)
        {
            if (newlyCutCells <= 0 || Time.unscaledTime < _nextFeedbackTime)
            {
                return;
            }

            _nextFeedbackTime = Time.unscaledTime + config.MinimumInterval;
            if (cutParticles != null)
            {
                cutParticles.transform.position = worldPosition;
                cutParticles.Emit(Mathf.Min(newlyCutCells * 2, 20));
            }

            _audio?.PlayCut();
            if (config.HapticsEnabled)
            {
                _haptics.PlayLightImpact();
            }

            _camera?.Bump(config.CameraBumpStrength, config.CameraBumpDuration);
        }

        public void ResetFeedback()
        {
            _nextFeedbackTime = 0f;
            if (cutParticles != null)
            {
                cutParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            _audio?.ResetFeedback();
            _camera?.ResetFeedback();
        }
    }
}

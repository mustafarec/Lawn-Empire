using LawnEmpire.Data;
using LawnEmpire.Services;
using UnityEngine;

namespace LawnEmpire.Gameplay.Player
{
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricFollowCamera : MonoBehaviour, ICameraFeedback
    {
        [SerializeField] private CameraConfig config;
        [SerializeField] private Transform target;
        [SerializeField] private Transform lawnCenter;

        private Camera _camera;
        private Vector3 _velocity;
        private float _orthographicVelocity;
        private float _bumpStrength;
        private float _bumpRemaining;
        private float _bumpDuration;

        public bool IsConfigured => config != null && target != null && lawnCenter != null;
        public bool CompletionOverviewActive { get; private set; }
        public int CompletionActivationCount { get; private set; }
        public Vector3 CurrentFocus { get; private set; }
        public float CompletionRevealDelay => config == null ? 0f : config.CompletionRevealDelay;
        public float CompletionBumpStrength => config == null ? 0f : config.CompletionBumpStrength;
        public float CompletionBumpDuration => config == null ? 0f : config.CompletionBumpDuration;
        public bool IsFeedbackActive => _bumpStrength > 0f && _bumpRemaining > 0f;
        public bool IsCurrentFocusInsideFramingBounds =>
            config != null &&
            lawnCenter != null &&
            Mathf.Abs(CurrentFocus.x - lawnCenter.position.x) <= config.FramingHalfExtents.x + 0.001f &&
            Mathf.Abs(CurrentFocus.z - lawnCenter.position.z) <= config.FramingHalfExtents.y + 0.001f;

        public void Configure(CameraConfig cameraConfig, Transform followTarget, Transform lawnCenterTarget)
        {
            config = cameraConfig;
            target = followTarget;
            lawnCenter = lawnCenterTarget;
        }

        public void SetFollowTarget(Transform followTarget)
        {
            if (followTarget == null)
            {
                return;
            }

            target = followTarget;
            CompletionOverviewActive = false;
            SnapToTarget();
        }

        private void Start()
        {
            if (!IsConfigured)
            {
                Debug.LogError("IsometricFollowCamera requires a camera config, mower target, and lawn centre.", this);
                enabled = false;
                return;
            }

            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = config.OrthographicSize;
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (!IsConfigured)
            {
                return;
            }

            CurrentFocus = CompletionOverviewActive ? lawnCenter.position : CalculateFollowFocus();
            Vector3 desiredPosition = CurrentFocus + config.Offset;
            Vector3 smoothedPosition = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _velocity,
                config.Damping,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
            Vector3 bump = Vector3.zero;

            if (_bumpRemaining > 0f)
            {
                _bumpRemaining = Mathf.Max(0f, _bumpRemaining - Time.unscaledDeltaTime);
                float normalized = _bumpDuration <= 0f ? 0f : _bumpRemaining / _bumpDuration;
                bump = transform.right * (Mathf.Sin(Time.unscaledTime * 80f) * _bumpStrength * normalized);
            }

            transform.position = smoothedPosition + bump;
            transform.rotation = Quaternion.LookRotation(CurrentFocus + config.LookTargetOffset - transform.position, Vector3.up);

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            float desiredSize = CompletionOverviewActive ? config.CompletionOrthographicSize : config.OrthographicSize;
            _camera.orthographicSize = Mathf.SmoothDamp(
                _camera.orthographicSize,
                desiredSize,
                ref _orthographicVelocity,
                config.Damping * 2f,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
        }

        public void BeginCompletionOverview()
        {
            if (CompletionOverviewActive)
            {
                return;
            }

            CompletionOverviewActive = true;
            CompletionActivationCount++;
            Bump(config.CompletionBumpStrength, config.CompletionBumpDuration);
        }

        public void ResetCompletionOverview()
        {
            CompletionOverviewActive = false;
            CompletionActivationCount = 0;
            ResetFeedback();
            if (IsConfigured && isActiveAndEnabled)
            {
                SnapToTarget();
            }
        }

        public void Bump(float strength, float duration)
        {
            if (strength <= 0f || duration <= 0f)
            {
                return;
            }

            _bumpStrength = Mathf.Max(_bumpStrength, strength);
            _bumpDuration = Mathf.Max(0.01f, duration);
            _bumpRemaining = _bumpDuration;
        }

        public void ResetFeedback()
        {
            _bumpStrength = 0f;
            _bumpRemaining = 0f;
        }

        private Vector3 CalculateFollowFocus()
        {
            Vector3 mowerFocus = target.position + target.forward * config.ForwardVisibility;
            Vector3 focus = Vector3.Lerp(lawnCenter.position, mowerFocus, config.MowerTargetWeight);
            Vector2 extents = config.FramingHalfExtents;
            focus.x = Mathf.Clamp(focus.x, lawnCenter.position.x - extents.x, lawnCenter.position.x + extents.x);
            focus.z = Mathf.Clamp(focus.z, lawnCenter.position.z - extents.y, lawnCenter.position.z + extents.y);
            focus.y = lawnCenter.position.y;
            return focus;
        }

        private void SnapToTarget()
        {
            CurrentFocus = CompletionOverviewActive ? lawnCenter.position : CalculateFollowFocus();
            transform.position = CurrentFocus + config.Offset;
            transform.rotation = Quaternion.LookRotation(CurrentFocus + config.LookTargetOffset - transform.position, Vector3.up);
            _velocity = Vector3.zero;
            _orthographicVelocity = 0f;
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            _camera.orthographicSize = CompletionOverviewActive
                ? config.CompletionOrthographicSize
                : config.OrthographicSize;
        }
    }
}

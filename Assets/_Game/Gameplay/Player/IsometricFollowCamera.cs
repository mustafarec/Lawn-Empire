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

        private Vector3 _velocity;
        private float _bumpStrength;
        private float _bumpRemaining;
        private float _bumpDuration;

        public bool IsConfigured => config != null && target != null;

        public void Configure(CameraConfig cameraConfig, Transform followTarget)
        {
            config = cameraConfig;
            target = followTarget;
        }

        private void Start()
        {
            if (!IsConfigured)
            {
                Debug.LogError("IsometricFollowCamera requires a camera config and target.", this);
                enabled = false;
                return;
            }

            Camera cameraComponent = GetComponent<Camera>();
            cameraComponent.orthographic = true;
            cameraComponent.orthographicSize = config.OrthographicSize;
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (!IsConfigured)
            {
                return;
            }

            Vector3 desiredPosition = target.position + config.Offset;
            Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, desiredPosition, ref _velocity, config.Damping);
            Vector3 bump = Vector3.zero;

            if (_bumpRemaining > 0f)
            {
                _bumpRemaining = Mathf.Max(0f, _bumpRemaining - Time.unscaledDeltaTime);
                float normalized = _bumpDuration <= 0f ? 0f : _bumpRemaining / _bumpDuration;
                bump = transform.right * (Mathf.Sin(Time.unscaledTime * 80f) * _bumpStrength * normalized);
            }

            transform.position = smoothedPosition + bump;
            transform.rotation = Quaternion.LookRotation(target.position + config.LookTargetOffset - transform.position, Vector3.up);
        }

        public void Bump(float strength, float duration)
        {
            _bumpStrength = Mathf.Max(_bumpStrength, strength);
            _bumpDuration = Mathf.Max(0.01f, duration);
            _bumpRemaining = _bumpDuration;
        }

        public void ResetFeedback()
        {
            _bumpStrength = 0f;
            _bumpRemaining = 0f;
        }

        private void SnapToTarget()
        {
            transform.position = target.position + config.Offset;
            transform.rotation = Quaternion.LookRotation(target.position + config.LookTargetOffset - transform.position, Vector3.up);
            _velocity = Vector3.zero;
        }
    }
}

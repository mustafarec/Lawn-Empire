using LawnEmpire.Data.Jobs;
using LawnEmpire.Input;
using UnityEngine;

namespace LawnEmpire.Gameplay.Trimming
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrimmerMovementController : MonoBehaviour
    {
        [SerializeField] private TrimmerConfig config;
        [SerializeField] private MovementInputRouter input;

        private Rigidbody _rigidbody;
        private Vector3 _lastPosition;

        public bool InputEnabled { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float TravelDistance { get; private set; }

        public void Configure(TrimmerConfig trimmerConfig, MovementInputRouter movementInput)
        {
            config = trimmerConfig;
            input = movementInput;
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.useGravity = false;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _rigidbody.constraints =
                RigidbodyConstraints.FreezePositionY |
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationZ;
            _lastPosition = transform.position;
        }

        public void SetInputEnabled(bool enabled)
        {
            InputEnabled = enabled;
            _lastPosition = transform.position;
            if (!enabled && _rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                CurrentSpeed = 0f;
            }
        }

        public void ResetTravel()
        {
            TravelDistance = 0f;
            _lastPosition = transform.position;
        }

        private void FixedUpdate()
        {
            if (config == null || input == null)
            {
                return;
            }

            Vector2 value = InputEnabled ? input.ReadMovement() : Vector2.zero;
            Vector3 direction = new Vector3(value.x, 0f, value.y);
            Vector3 targetVelocity = direction * config.MaximumSpeed;
            Vector3 current = _rigidbody.linearVelocity;
            Vector3 horizontal = Vector3.MoveTowards(
                new Vector3(current.x, 0f, current.z),
                targetVelocity,
                config.Acceleration * Time.fixedDeltaTime);
            _rigidbody.linearVelocity = new Vector3(horizontal.x, current.y, horizontal.z);
            CurrentSpeed = horizontal.magnitude;
            if (direction.sqrMagnitude > 0.001f)
            {
                _rigidbody.MoveRotation(Quaternion.RotateTowards(
                    _rigidbody.rotation,
                    Quaternion.LookRotation(direction, Vector3.up),
                    config.TurningSpeed * Time.fixedDeltaTime));
            }

            Vector3 position = _rigidbody.position;
            Vector3 delta = position - _lastPosition;
            delta.y = 0f;
            if (InputEnabled)
            {
                TravelDistance += delta.magnitude;
            }

            _lastPosition = position;
        }
    }
}

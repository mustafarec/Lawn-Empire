using LawnEmpire.Data;
using LawnEmpire.Input;
using UnityEngine;

namespace LawnEmpire.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MowerMovementController : MonoBehaviour
    {
        [SerializeField] private MowerConfig config;
        [SerializeField] private MovementInputRouter input;

        private Rigidbody _rigidbody;

        public bool InputEnabled { get; private set; }
        public bool IsConfigured => config != null && input != null;
        public float CurrentSpeed { get; private set; }
        public float ConfiguredMaximumForwardSpeed => config == null ? 0f : config.MaximumForwardSpeed;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            if (!IsConfigured)
            {
                Debug.LogError("MowerMovementController requires a mower config and movement input router.", this);
                enabled = false;
                return;
            }

            if (config.MovementUpdateStrategy != MowerMovementUpdateStrategy.FixedUpdate)
            {
                Debug.LogError($"Unsupported mower movement update strategy: {config.MovementUpdateStrategy}.", this);
                enabled = false;
                return;
            }

            _rigidbody.collisionDetectionMode = config.CollisionDetection;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.useGravity = false;
            _rigidbody.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            InputEnabled = true;
        }

        public void Configure(MowerConfig mowerConfig, MovementInputRouter movementInput)
        {
            config = mowerConfig;
            input = movementInput;
        }

        public void SetInputEnabled(bool isEnabled)
        {
            InputEnabled = isEnabled;
            if (!isEnabled && _rigidbody != null)
            {
                Vector3 velocity = _rigidbody.linearVelocity;
                _rigidbody.linearVelocity = new Vector3(0f, velocity.y, 0f);
                CurrentSpeed = 0f;
            }
        }

        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody>();
            }

            _rigidbody.position = position;
            _rigidbody.rotation = rotation;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            CurrentSpeed = 0f;
        }

        private void FixedUpdate()
        {
            Vector2 movement = InputEnabled ? input.ReadMovement() : Vector2.zero;
            Vector3 currentVelocity = _rigidbody.linearVelocity;
            Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            Vector3 targetDirection = new Vector3(movement.x, 0f, movement.y);
            Vector3 targetVelocity = targetDirection * config.MaximumForwardSpeed;
            float rate = targetVelocity.sqrMagnitude > currentHorizontal.sqrMagnitude ? config.Acceleration : config.Deceleration;
            Vector3 horizontalVelocity = Vector3.MoveTowards(currentHorizontal, targetVelocity, rate * Time.fixedDeltaTime);
            _rigidbody.linearVelocity = new Vector3(horizontalVelocity.x, currentVelocity.y, horizontalVelocity.z);
            CurrentSpeed = horizontalVelocity.magnitude;

            if (targetDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(targetDirection, Vector3.up);
            Quaternion rotation = Quaternion.RotateTowards(_rigidbody.rotation, targetRotation, config.TurningResponsiveness * Time.fixedDeltaTime);
            _rigidbody.MoveRotation(rotation);
        }
    }
}

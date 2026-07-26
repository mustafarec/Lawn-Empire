using UnityEngine;

namespace LawnEmpire.Gameplay.Player
{
    public sealed class MowerPresentation : MonoBehaviour
    {
        [SerializeField] private MowerMovementController movement;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform[] wheels;

        private Vector3 _baseLocalPosition;
        private Vector3 _lastPosition;

        public bool IsConfigured => movement != null && visualRoot != null && wheels != null && wheels.Length == 4;

        public void Configure(MowerMovementController movementController, Transform modelRoot, Transform[] wheelTransforms)
        {
            movement = movementController;
            visualRoot = modelRoot;
            wheels = wheelTransforms;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("MowerPresentation requires movement, visual root, and four wheel references.", this);
                enabled = false;
                return;
            }

            _baseLocalPosition = visualRoot.localPosition;
            _lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            Vector3 displacement = transform.position - _lastPosition;
            float signedDistance = Mathf.Clamp(Vector3.Dot(displacement, transform.forward), -0.5f, 0.5f);
            float wheelDegrees = signedDistance * Mathf.Rad2Deg / 0.23f;
            for (int index = 0; index < wheels.Length; index++)
            {
                wheels[index].Rotate(Vector3.up, wheelDegrees, Space.Self);
            }

            float speed = movement.ConfiguredMaximumForwardSpeed <= 0f
                ? 0f
                : movement.CurrentSpeed / movement.ConfiguredMaximumForwardSpeed;
            visualRoot.localPosition = _baseLocalPosition + Vector3.up * (Mathf.Sin(Time.unscaledTime * 16f) * 0.012f * speed);
            _lastPosition = transform.position;
        }

        private void OnDisable()
        {
            if (visualRoot != null)
            {
                visualRoot.localPosition = _baseLocalPosition;
            }
        }
    }
}

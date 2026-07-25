using UnityEngine;

namespace LawnEmpire.Data
{
    public enum MowerMovementUpdateStrategy
    {
        FixedUpdate
    }

    [CreateAssetMenu(menuName = "Lawn Empire/Prototype/Mower Config", fileName = "MowerConfig")]
    public sealed class MowerConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float maximumForwardSpeed = 4.5f;
        [SerializeField, Min(0.1f)] private float acceleration = 12f;
        [SerializeField, Min(0.1f)] private float deceleration = 16f;
        [SerializeField, Min(1f)] private float turningResponsiveness = 540f;
        [SerializeField, Min(0.1f)] private float cuttingWidth = 1.4f;
        [SerializeField] private CollisionDetectionMode collisionDetection = CollisionDetectionMode.ContinuousSpeculative;
        [SerializeField] private MowerMovementUpdateStrategy movementUpdateStrategy = MowerMovementUpdateStrategy.FixedUpdate;

        public float MaximumForwardSpeed => maximumForwardSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float TurningResponsiveness => turningResponsiveness;
        public float CuttingWidth => cuttingWidth;
        public CollisionDetectionMode CollisionDetection => collisionDetection;
        public MowerMovementUpdateStrategy MovementUpdateStrategy => movementUpdateStrategy;

        private void OnValidate()
        {
            maximumForwardSpeed = Mathf.Max(0.1f, maximumForwardSpeed);
            acceleration = Mathf.Max(0.1f, acceleration);
            deceleration = Mathf.Max(0.1f, deceleration);
            turningResponsiveness = Mathf.Max(1f, turningResponsiveness);
            cuttingWidth = Mathf.Max(0.1f, cuttingWidth);
        }
    }
}

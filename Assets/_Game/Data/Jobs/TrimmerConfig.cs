using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Trimmer Config", fileName = "TrimmerConfig")]
    public sealed class TrimmerConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float maximumSpeed = 5.5f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(1f)] private float turningSpeed = 540f;
        [SerializeField, Min(0.05f)] private float trimmingRadius = 0.5f;

        public float MaximumSpeed => Mathf.Max(0.1f, maximumSpeed);
        public float Acceleration => Mathf.Max(0.1f, acceleration);
        public float TurningSpeed => Mathf.Max(1f, turningSpeed);
        public float TrimmingRadius => Mathf.Max(0.05f, trimmingRadius);

        public void Configure(float speed, float movementAcceleration, float turning, float radius)
        {
            maximumSpeed = Mathf.Max(0.1f, speed);
            acceleration = Mathf.Max(0.1f, movementAcceleration);
            turningSpeed = Mathf.Max(1f, turning);
            trimmingRadius = Mathf.Max(0.05f, radius);
        }
    }
}

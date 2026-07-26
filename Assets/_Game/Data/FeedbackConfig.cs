using UnityEngine;

namespace LawnEmpire.Data
{
    [CreateAssetMenu(menuName = "Lawn Empire/Prototype/Feedback Config", fileName = "FeedbackConfig")]
    public sealed class FeedbackConfig : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float minimumInterval = 0.08f;
        [SerializeField, Min(0f)] private float cameraBumpStrength = 0.04f;
        [SerializeField, Min(0.01f)] private float cameraBumpDuration = 0.08f;
        [SerializeField] private AudioClip mowingClip;
        [SerializeField] private bool hapticsEnabled;

        public float MinimumInterval => minimumInterval;
        public float CameraBumpStrength => cameraBumpStrength;
        public float CameraBumpDuration => cameraBumpDuration;
        public AudioClip MowingClip => mowingClip;
        public bool HapticsEnabled => hapticsEnabled;

        private void OnValidate()
        {
            minimumInterval = Mathf.Max(0.01f, minimumInterval);
            cameraBumpStrength = Mathf.Max(0f, cameraBumpStrength);
            cameraBumpDuration = Mathf.Max(0.01f, cameraBumpDuration);
        }
    }
}

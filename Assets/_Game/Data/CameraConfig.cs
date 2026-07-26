using UnityEngine;

namespace LawnEmpire.Data
{
    [CreateAssetMenu(menuName = "Lawn Empire/Prototype/Camera Config", fileName = "CameraConfig")]
    public sealed class CameraConfig : ScriptableObject
    {
        [SerializeField] private Vector3 offset = new Vector3(5.7f, 12.2f, -7.4f);
        [SerializeField] private Vector3 lookTargetOffset = new Vector3(0f, 0.4f, 1.55f);
        [SerializeField, Min(0.01f)] private float damping = 0.16f;
        [SerializeField, Min(1f)] private float orthographicSize = 8.6f;
        [SerializeField, Range(0f, 1f)] private float mowerTargetWeight = 0.72f;
        [SerializeField, Min(0f)] private float forwardVisibility = 1.25f;
        [SerializeField] private Vector2 framingHalfExtents = new Vector2(2.55f, 4.3f);
        [SerializeField, Min(1f)] private float completionOrthographicSize = 10.8f;
        [SerializeField, Min(0f)] private float completionRevealDelay = 0.7f;
        [SerializeField, Range(0f, 0.04f)] private float completionBumpStrength = 0.012f;
        [SerializeField, Range(0.01f, 0.12f)] private float completionBumpDuration = 0.055f;

        public Vector3 Offset => offset;
        public Vector3 LookTargetOffset => lookTargetOffset;
        public float Damping => damping;
        public float OrthographicSize => orthographicSize;
        public float MowerTargetWeight => mowerTargetWeight;
        public float ForwardVisibility => forwardVisibility;
        public Vector2 FramingHalfExtents => framingHalfExtents;
        public float CompletionOrthographicSize => completionOrthographicSize;
        public float CompletionRevealDelay => completionRevealDelay;
        public float CompletionBumpStrength => completionBumpStrength;
        public float CompletionBumpDuration => completionBumpDuration;

        private void OnValidate()
        {
            damping = Mathf.Max(0.01f, damping);
            orthographicSize = Mathf.Max(1f, orthographicSize);
            mowerTargetWeight = Mathf.Clamp01(mowerTargetWeight);
            forwardVisibility = Mathf.Max(0f, forwardVisibility);
            framingHalfExtents.x = Mathf.Max(0f, framingHalfExtents.x);
            framingHalfExtents.y = Mathf.Max(0f, framingHalfExtents.y);
            completionOrthographicSize = Mathf.Max(orthographicSize, completionOrthographicSize);
            completionRevealDelay = Mathf.Max(0f, completionRevealDelay);
            completionBumpStrength = Mathf.Clamp(completionBumpStrength, 0f, 0.04f);
            completionBumpDuration = Mathf.Clamp(completionBumpDuration, 0.01f, 0.12f);
            offset.y = Mathf.Max(1f, offset.y);
        }
    }
}

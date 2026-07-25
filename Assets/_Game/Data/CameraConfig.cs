using UnityEngine;

namespace LawnEmpire.Data
{
    [CreateAssetMenu(menuName = "Lawn Empire/Prototype/Camera Config", fileName = "CameraConfig")]
    public sealed class CameraConfig : ScriptableObject
    {
        [SerializeField] private Vector3 offset = new Vector3(8f, 11f, -8f);
        [SerializeField] private Vector3 lookTargetOffset = new Vector3(0f, 0.4f, 1.5f);
        [SerializeField, Min(0.01f)] private float damping = 0.18f;
        [SerializeField, Min(1f)] private float orthographicSize = 8.5f;

        public Vector3 Offset => offset;
        public Vector3 LookTargetOffset => lookTargetOffset;
        public float Damping => damping;
        public float OrthographicSize => orthographicSize;

        private void OnValidate()
        {
            damping = Mathf.Max(0.01f, damping);
            orthographicSize = Mathf.Max(1f, orthographicSize);
            offset.y = Mathf.Max(1f, offset.y);
        }
    }
}

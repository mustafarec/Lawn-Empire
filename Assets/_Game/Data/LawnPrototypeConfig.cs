using UnityEngine;

namespace LawnEmpire.Data
{
    [CreateAssetMenu(menuName = "Lawn Empire/Prototype/Lawn Config", fileName = "LawnPrototypeConfig")]
    public sealed class LawnPrototypeConfig : ScriptableObject
    {
        [SerializeField, Min(1f)] private float width = 12f;
        [SerializeField, Min(1f)] private float length = 18f;
        [SerializeField, Min(0.1f)] private float logicalCellSize = 0.4f;
        [SerializeField, Range(0.01f, 1f)] private float completionThreshold = 0.97f;
        [SerializeField, Range(0.5f, 1f)] private float visualDensity = 0.995f;

        public float Width => width;
        public float Length => length;
        public float LogicalCellSize => logicalCellSize;
        public float CompletionThreshold => completionThreshold;
        public float VisualDensity => visualDensity;
        public int WidthCells => Mathf.Max(1, Mathf.CeilToInt(width / logicalCellSize));
        public int LengthCells => Mathf.Max(1, Mathf.CeilToInt(length / logicalCellSize));

        private void OnValidate()
        {
            width = Mathf.Max(1f, width);
            length = Mathf.Max(1f, length);
            logicalCellSize = Mathf.Clamp(logicalCellSize, 0.1f, Mathf.Min(width, length));
            completionThreshold = Mathf.Clamp(completionThreshold, 0.01f, 1f);
            visualDensity = Mathf.Clamp(visualDensity, 0.5f, 1f);
        }
    }
}

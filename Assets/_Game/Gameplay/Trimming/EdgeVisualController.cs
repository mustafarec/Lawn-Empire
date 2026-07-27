using LawnEmpire.Data.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace LawnEmpire.Gameplay.Trimming
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class EdgeVisualController : MonoBehaviour
    {
        [SerializeField] private EdgePathDefinition definition;
        [SerializeField] private Material sharedMaterial;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private EdgeState _state;

        public bool IsConfigured => definition != null && sharedMaterial != null;

        public void Configure(EdgePathDefinition paths, Material material)
        {
            definition = paths;
            sharedMaterial = material;
        }

        public void Initialize(EdgeState state)
        {
            _state = state;
            _vertices = new Vector3[state.SegmentCount * 4];
            int[] triangles = new int[state.SegmentCount * 6];
            for (int index = 0; index < state.SegmentCount; index++)
            {
                WriteSegment(index);
                int vertex = index * 4;
                int triangle = index * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 2;
                triangles[triangle + 2] = vertex + 1;
                triangles[triangle + 3] = vertex + 2;
                triangles[triangle + 4] = vertex + 3;
                triangles[triangle + 5] = vertex + 1;
            }

            _mesh = new Mesh { name = "Runtime Edge Batch" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(100f, 5f, 100f));
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
        }

        public void RefreshSegments(int[] changedSegments, int changedCount)
        {
            if (_mesh == null || changedSegments == null)
            {
                return;
            }

            for (int index = 0; index < changedCount; index++)
            {
                int segment = changedSegments[index];
                if (segment < 0 || segment >= _state.SegmentCount)
                {
                    continue;
                }

                WriteSegment(segment);
                int vertexStart = segment * 4;
                _mesh.SetVertexBufferData(
                    _vertices,
                    vertexStart,
                    vertexStart,
                    4,
                    0,
                    MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            }
        }

        private void WriteSegment(int index)
        {
            EdgeSegment segment = _state.GetSegment(index);
            Vector3 tangent = segment.Tangent;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
            bool trimmed = _state.IsTrimmed(index);
            float halfLength = definition.SegmentLength * 0.5f;
            float halfWidth = trimmed ? 0.055f : 0.14f;
            float height = trimmed ? 0.025f : 0.12f + (index % 3) * 0.02f;
            Vector3 center = transform.InverseTransformPoint(segment.Position) + Vector3.up * height;
            int vertex = index * 4;
            _vertices[vertex] = center - tangent * halfLength - side * halfWidth;
            _vertices[vertex + 1] = center + tangent * halfLength - side * halfWidth;
            _vertices[vertex + 2] = center - tangent * halfLength + side * halfWidth;
            _vertices[vertex + 3] = center + tangent * halfLength + side * halfWidth;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}

using LawnEmpire.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace LawnEmpire.Gameplay.Lawn
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LawnGridVisual : MonoBehaviour
    {
        private const float UncutHeight = 0.035f;
        private const float CutHeight = -0.015f;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private int _widthCells;

        public void Initialize(LawnPrototypeConfig config)
        {
            DisposeMesh();

            _widthCells = config.WidthCells;
            int lengthCells = config.LengthCells;
            int cellCount = checked(_widthCells * lengthCells);
            _vertices = new Vector3[cellCount * 4];
            int[] triangles = new int[cellCount * 6];

            float cellSize = config.LogicalCellSize;
            float halfPatch = cellSize * config.VisualDensity * 0.5f;
            float startX = -config.Width * 0.5f + cellSize * 0.5f;
            float startZ = -config.Length * 0.5f + cellSize * 0.5f;

            for (int z = 0; z < lengthCells; z++)
            {
                for (int x = 0; x < _widthCells; x++)
                {
                    int cell = z * _widthCells + x;
                    int vertex = cell * 4;
                    int triangle = cell * 6;
                    float centerX = startX + x * cellSize;
                    float centerZ = startZ + z * cellSize;

                    _vertices[vertex] = new Vector3(centerX - halfPatch, UncutHeight, centerZ - halfPatch);
                    _vertices[vertex + 1] = new Vector3(centerX - halfPatch, UncutHeight, centerZ + halfPatch);
                    _vertices[vertex + 2] = new Vector3(centerX + halfPatch, UncutHeight, centerZ + halfPatch);
                    _vertices[vertex + 3] = new Vector3(centerX + halfPatch, UncutHeight, centerZ - halfPatch);

                    triangles[triangle] = vertex;
                    triangles[triangle + 1] = vertex + 1;
                    triangles[triangle + 2] = vertex + 2;
                    triangles[triangle + 3] = vertex;
                    triangles[triangle + 4] = vertex + 2;
                    triangles[triangle + 5] = vertex + 3;
                }
            }

            _mesh = new Mesh
            {
                name = "Runtime Lawn Grid",
                indexFormat = _vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        public void SetCellCutState(int x, int z, bool isCut)
        {
            int vertex = (z * _widthCells + x) * 4;
            float height = isCut ? CutHeight : UncutHeight;
            _vertices[vertex].y = height;
            _vertices[vertex + 1].y = height;
            _vertices[vertex + 2].y = height;
            _vertices[vertex + 3].y = height;
        }

        public void ApplyChanges()
        {
            _mesh.vertices = _vertices;
        }

        public void ResetVisual(int lengthCells)
        {
            for (int z = 0; z < lengthCells; z++)
            {
                for (int x = 0; x < _widthCells; x++)
                {
                    SetCellCutState(x, z, false);
                }
            }

            ApplyChanges();
        }

        private void OnDestroy()
        {
            DisposeMesh();
        }

        private void DisposeMesh()
        {
            if (_mesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_mesh);
            }

            _mesh = null;
        }
    }
}

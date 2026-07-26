using LawnEmpire.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace LawnEmpire.Gameplay.Lawn
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LawnGridVisual : MonoBehaviour
    {
        private const float UncutHeightMin = 0.055f;
        private const float UncutHeightMax = 0.078f;
        private const float CutHeight = 0.012f;
        private static readonly Color32 UncutDark = new Color32(50, 132, 42, 255);
        private static readonly Color32 UncutLight = new Color32(88, 174, 58, 255);
        private static readonly Color32 CutDark = new Color32(42, 103, 37, 255);
        private static readonly Color32 CutLight = new Color32(61, 125, 43, 255);

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Color32[] _colors;
        private int _widthCells;

        public void Initialize(LawnPrototypeConfig config)
        {
            DisposeMesh();

            _widthCells = config.WidthCells;
            int lengthCells = config.LengthCells;
            int cellCount = checked(_widthCells * lengthCells);
            _vertices = new Vector3[cellCount * 4];
            _colors = new Color32[cellCount * 4];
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
                    float height = GetUncutHeight(x, z);

                    _vertices[vertex] = new Vector3(centerX - halfPatch, height, centerZ - halfPatch);
                    _vertices[vertex + 1] = new Vector3(centerX - halfPatch, height, centerZ + halfPatch);
                    _vertices[vertex + 2] = new Vector3(centerX + halfPatch, height, centerZ + halfPatch);
                    _vertices[vertex + 3] = new Vector3(centerX + halfPatch, height, centerZ - halfPatch);
                    SetCellColor(vertex, GetUncutColor(x, z));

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
            _mesh.colors32 = _colors;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        public void SetCellCutState(int x, int z, bool isCut)
        {
            int vertex = (z * _widthCells + x) * 4;
            float height = isCut ? CutHeight : GetUncutHeight(x, z);
            _vertices[vertex].y = height;
            _vertices[vertex + 1].y = height;
            _vertices[vertex + 2].y = height;
            _vertices[vertex + 3].y = height;
            SetCellColor(vertex, isCut ? GetCutColor(x, z) : GetUncutColor(x, z));
        }

        public void ApplyChanges()
        {
            _mesh.vertices = _vertices;
            _mesh.colors32 = _colors;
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
            _vertices = null;
            _colors = null;
        }

        private static float GetUncutHeight(int x, int z)
        {
            return Mathf.Lerp(UncutHeightMin, UncutHeightMax, GetVariation(x, z));
        }

        private static Color32 GetUncutColor(int x, int z)
        {
            float stripe = (z & 3) < 2 ? 0.08f : -0.04f;
            return Color32.Lerp(UncutDark, UncutLight, Mathf.Clamp01(0.2f + GetVariation(x, z) * 0.65f + stripe));
        }

        private static Color32 GetCutColor(int x, int z)
        {
            float stripe = ((x + z / 3) & 1) == 0 ? 0.08f : 0f;
            return Color32.Lerp(CutDark, CutLight, 0.32f + stripe);
        }

        private static float GetVariation(int x, int z)
        {
            uint hash = unchecked((uint)(x * 73856093) ^ (uint)(z * 19349663));
            return (hash & 255u) / 255f;
        }

        private void SetCellColor(int vertex, Color32 color)
        {
            _colors[vertex] = color;
            _colors[vertex + 1] = color;
            _colors[vertex + 2] = color;
            _colors[vertex + 3] = color;
        }
    }
}

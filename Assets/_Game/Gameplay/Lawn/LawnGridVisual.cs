using LawnEmpire.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace LawnEmpire.Gameplay.Lawn
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LawnGridVisual : MonoBehaviour
    {
        private static readonly int CutMaskId = Shader.PropertyToID("_CutMask");
        private static readonly int MaskTexelSizeId = Shader.PropertyToID("_MaskTexelSize");
        private static readonly Color32 UncutPixel = new Color32(0, 0, 0, 255);
        private static readonly Color32 CutPixel = new Color32(255, 0, 0, 255);

        private Mesh _mesh;
        private Texture2D _cutMask;
        private Color32[] _uncutPixels;
        private MaterialPropertyBlock _propertyBlock;
        private int _widthCells;
        private int _lengthCells;
        private bool _hasPendingChanges;

        public Texture2D CutMask => _cutMask;
        public int MaskApplyCount { get; private set; }

        public void Initialize(LawnPrototypeConfig config)
        {
            DisposeResources();

            _widthCells = config.WidthCells;
            _lengthCells = config.LengthCells;
            _uncutPixels = new Color32[checked(_widthCells * _lengthCells)];
            for (int index = 0; index < _uncutPixels.Length; index++)
            {
                _uncutPixels[index] = UncutPixel;
            }

            _cutMask = new Texture2D(_widthCells, _lengthCells, TextureFormat.R8, false, true)
            {
                name = "Runtime Lawn Cut Mask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };
            _cutMask.SetPixels32(_uncutPixels);
            _cutMask.Apply(false, false);
            MaskApplyCount = 1;

            int vertexWidth = _widthCells + 1;
            int vertexLength = _lengthCells + 1;
            Vector3[] vertices = new Vector3[vertexWidth * vertexLength];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[_widthCells * _lengthCells * 6];
            for (int z = 0; z < vertexLength; z++)
            {
                float normalizedZ = (float)z / _lengthCells;
                for (int x = 0; x < vertexWidth; x++)
                {
                    float normalizedX = (float)x / _widthCells;
                    int vertex = z * vertexWidth + x;
                    vertices[vertex] = new Vector3(
                        Mathf.Lerp(-config.Width * 0.5f, config.Width * 0.5f, normalizedX),
                        0.025f,
                        Mathf.Lerp(-config.Length * 0.5f, config.Length * 0.5f, normalizedZ));
                    normals[vertex] = Vector3.up;
                    uvs[vertex] = new Vector2(normalizedX, normalizedZ);

                    if (x >= _widthCells || z >= _lengthCells)
                    {
                        continue;
                    }

                    int triangle = (z * _widthCells + x) * 6;
                    triangles[triangle] = vertex;
                    triangles[triangle + 1] = vertex + vertexWidth;
                    triangles[triangle + 2] = vertex + vertexWidth + 1;
                    triangles[triangle + 3] = vertex;
                    triangles[triangle + 4] = vertex + vertexWidth + 1;
                    triangles[triangle + 5] = vertex + 1;
                }
            }

            _mesh = new Mesh
            {
                name = "Runtime Continuous Lawn",
                indexFormat = vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            _mesh.vertices = vertices;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            _propertyBlock = new MaterialPropertyBlock();
            _propertyBlock.SetTexture(CutMaskId, _cutMask);
            _propertyBlock.SetVector(
                MaskTexelSizeId,
                new Vector4(1f / _widthCells, 1f / _lengthCells, _widthCells, _lengthCells));
            GetComponent<MeshRenderer>().SetPropertyBlock(_propertyBlock);
        }

        public void SetCellCutState(int x, int z, bool isCut)
        {
            if (_cutMask == null || x < 0 || x >= _widthCells || z < 0 || z >= _lengthCells)
            {
                return;
            }

            _cutMask.SetPixel(x, z, isCut ? CutPixel : UncutPixel);
            _hasPendingChanges = true;
        }

        public void ApplyChanges()
        {
            if (_cutMask == null || !_hasPendingChanges)
            {
                return;
            }

            _cutMask.Apply(false, false);
            _hasPendingChanges = false;
            MaskApplyCount++;
        }

        public void ResetVisual(int lengthCells)
        {
            if (_cutMask == null)
            {
                return;
            }

            _cutMask.SetPixels32(_uncutPixels);
            _cutMask.Apply(false, false);
            _hasPendingChanges = false;
            MaskApplyCount++;
        }

        public bool IsMaskCut(int x, int z)
        {
            return _cutMask != null &&
                   x >= 0 &&
                   x < _widthCells &&
                   z >= 0 &&
                   z < _lengthCells &&
                   _cutMask.GetPixel(x, z).r > 0.5f;
        }

        private void OnDestroy()
        {
            DisposeResources();
        }

        private void DisposeResources()
        {
            DisposeObject(_mesh);
            DisposeObject(_cutMask);
            _mesh = null;
            _cutMask = null;
            _uncutPixels = null;
            _propertyBlock = null;
            _hasPendingChanges = false;
        }

        private static void DisposeObject(Object item)
        {
            if (item == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(item);
            }
            else
            {
                DestroyImmediate(item);
            }
        }
    }
}

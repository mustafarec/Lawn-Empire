using System;
using LawnEmpire.Data;
using UnityEngine;

namespace LawnEmpire.Gameplay.Lawn
{
    [DefaultExecutionOrder(-100)]
    public sealed class LawnGridController : MonoBehaviour
    {
        [SerializeField] private LawnPrototypeConfig config;
        [SerializeField] private LawnGridVisual visual;

        private LawnGrid _grid;

        public event Action<float> ProgressChanged;
        public event Action<int> CellsCut;

        public LawnPrototypeConfig Config => config;
        public ILawnCutSystem Grid => _grid;
        public bool IsInitialized => _grid != null;
        public bool IsConfigured => config != null && visual != null;

        private void Awake()
        {
            Initialize();
        }

        public void Configure(LawnPrototypeConfig lawnConfig, LawnGridVisual lawnVisual)
        {
            config = lawnConfig;
            visual = lawnVisual;
        }

        public bool Initialize()
        {
            if (_grid != null)
            {
                return true;
            }

            if (!IsConfigured)
            {
                Debug.LogError("LawnGridController requires a lawn config and lawn visual.", this);
                enabled = false;
                return false;
            }

            _grid = new LawnGrid(config.WidthCells, config.LengthCells);
            visual.Initialize(config);
            return true;
        }

        public bool TryCutCell(int x, int z, out Vector3 worldCenter)
        {
            worldCenter = GetCellWorldCenter(x, z);
            if (_grid == null || !_grid.TryCutCell(x, z))
            {
                return false;
            }

            visual.SetCellCutState(x, z, true);
            return true;
        }

        public void CommitCutBatch(int newlyCutCells)
        {
            if (_grid == null || newlyCutCells <= 0)
            {
                return;
            }

            visual.ApplyChanges();
            CellsCut?.Invoke(newlyCutCells);
            ProgressChanged?.Invoke(_grid.Progress);
        }

        public void ResetLawn()
        {
            if (_grid == null)
            {
                return;
            }

            _grid.Reset();
            visual.ResetVisual(_grid.LengthCells);
            ProgressChanged?.Invoke(0f);
        }

        public int CompleteRemainingCells()
        {
            if (_grid == null)
            {
                return 0;
            }

            int newlyCut = 0;
            for (int z = 0; z < _grid.LengthCells; z++)
            {
                for (int x = 0; x < _grid.WidthCells; x++)
                {
                    if (_grid.TryCutCell(x, z))
                    {
                        visual.SetCellCutState(x, z, true);
                        newlyCut++;
                    }
                }
            }

            CommitCutBatch(newlyCut);
            return newlyCut;
        }

        public Vector3 GetCellWorldCenter(int x, int z)
        {
            if (config == null)
            {
                return transform.position;
            }

            return transform.TransformPoint(GetCellLocalCenter(x, z));
        }

        public Vector3 GetCellLocalCenter(int x, int z)
        {
            float localX = -config.Width * 0.5f + (x + 0.5f) * config.LogicalCellSize;
            float localZ = -config.Length * 0.5f + (z + 0.5f) * config.LogicalCellSize;
            return new Vector3(localX, 0f, localZ);
        }

        public void GetCandidateCellRange(Vector3 worldCenter, float radius, out int minX, out int minZ, out int maxX, out int maxZ)
        {
            Vector3 local = transform.InverseTransformPoint(worldCenter);
            float halfWidth = config.Width * 0.5f;
            float halfLength = config.Length * 0.5f;
            float cellSize = config.LogicalCellSize;

            minX = Mathf.Max(0, Mathf.FloorToInt((local.x - radius + halfWidth) / cellSize));
            minZ = Mathf.Max(0, Mathf.FloorToInt((local.z - radius + halfLength) / cellSize));
            maxX = Mathf.Min(_grid.WidthCells - 1, Mathf.FloorToInt((local.x + radius + halfWidth) / cellSize));
            maxZ = Mathf.Min(_grid.LengthCells - 1, Mathf.FloorToInt((local.z + radius + halfLength) / cellSize));
        }
    }
}

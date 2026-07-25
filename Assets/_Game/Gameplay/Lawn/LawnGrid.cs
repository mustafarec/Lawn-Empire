using System;

namespace LawnEmpire.Gameplay.Lawn
{
    public sealed class LawnGrid : ILawnCutSystem
    {
        private readonly bool[] _cutCells;

        public LawnGrid(int widthCells, int lengthCells)
        {
            if (widthCells <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(widthCells), "Lawn width must be greater than zero.");
            }

            if (lengthCells <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lengthCells), "Lawn length must be greater than zero.");
            }

            WidthCells = widthCells;
            LengthCells = lengthCells;
            _cutCells = new bool[checked(widthCells * lengthCells)];
        }

        public int WidthCells { get; }
        public int LengthCells { get; }
        public int TotalCells => _cutCells.Length;
        public int CutCells { get; private set; }
        public float Progress => TotalCells == 0 ? 0f : (float)CutCells / TotalCells;

        public bool IsCut(int x, int z)
        {
            return IsInBounds(x, z) && _cutCells[ToIndex(x, z)];
        }

        public bool TryCutCell(int x, int z)
        {
            if (!IsInBounds(x, z))
            {
                return false;
            }

            int index = ToIndex(x, z);
            if (_cutCells[index])
            {
                return false;
            }

            _cutCells[index] = true;
            CutCells++;
            return true;
        }

        public int CutRectangle(int minX, int minZ, int maxX, int maxZ)
        {
            if (minX > maxX)
            {
                (minX, maxX) = (maxX, minX);
            }

            if (minZ > maxZ)
            {
                (minZ, maxZ) = (maxZ, minZ);
            }

            if (maxX < 0 || maxZ < 0 || minX >= WidthCells || minZ >= LengthCells)
            {
                return 0;
            }

            minX = Math.Max(0, minX);
            minZ = Math.Max(0, minZ);
            maxX = Math.Min(WidthCells - 1, maxX);
            maxZ = Math.Min(LengthCells - 1, maxZ);

            int newlyCut = 0;
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (TryCutCell(x, z))
                    {
                        newlyCut++;
                    }
                }
            }

            return newlyCut;
        }

        public bool IsComplete(float threshold)
        {
            if (threshold <= 0f || threshold > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(threshold), "Completion threshold must be greater than zero and at most one.");
            }

            return Progress >= threshold;
        }

        public void Reset()
        {
            Array.Clear(_cutCells, 0, _cutCells.Length);
            CutCells = 0;
        }

        private bool IsInBounds(int x, int z)
        {
            return x >= 0 && x < WidthCells && z >= 0 && z < LengthCells;
        }

        private int ToIndex(int x, int z)
        {
            return z * WidthCells + x;
        }
    }
}

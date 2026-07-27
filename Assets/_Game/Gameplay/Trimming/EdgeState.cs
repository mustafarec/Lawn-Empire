using System;
using System.Collections.Generic;
using UnityEngine;

namespace LawnEmpire.Gameplay.Trimming
{
    public readonly struct EdgeSegment
    {
        public EdgeSegment(Vector3 position, Vector3 tangent, int pathIndex)
        {
            Position = position;
            Tangent = tangent.sqrMagnitude < 0.001f ? Vector3.forward : tangent.normalized;
            PathIndex = Math.Max(0, pathIndex);
        }

        public Vector3 Position { get; }
        public Vector3 Tangent { get; }
        public int PathIndex { get; }
    }

    public sealed class EdgeState
    {
        private readonly EdgeSegment[] _segments;
        private readonly bool[] _trimmed;
        private readonly Dictionary<long, List<int>> _spatialCells = new Dictionary<long, List<int>>();
        private readonly float _cellSize;
        private int _trimmedCount;

        public EdgeState(EdgeSegment[] segments, float completionThreshold, float cellSize = 0.5f)
        {
            _segments = segments ?? Array.Empty<EdgeSegment>();
            _trimmed = new bool[_segments.Length];
            _cellSize = Mathf.Max(0.1f, cellSize);
            CompletionThreshold = Mathf.Clamp(completionThreshold, 0.01f, 1f);
            BuildSpatialIndex();
        }

        public int SegmentCount => _segments.Length;
        public int TrimmedCount => _trimmedCount;
        public float Progress => SegmentCount == 0 ? 0f : (float)_trimmedCount / SegmentCount;
        public float CompletionThreshold { get; }
        public bool IsComplete => SegmentCount > 0 && Progress >= CompletionThreshold;

        public EdgeSegment GetSegment(int index)
        {
            return index >= 0 && index < SegmentCount ? _segments[index] : default;
        }

        public bool IsTrimmed(int index)
        {
            return index >= 0 && index < SegmentCount && _trimmed[index];
        }

        public bool TryTrim(int index)
        {
            if (index < 0 || index >= SegmentCount || _trimmed[index])
            {
                return false;
            }

            _trimmed[index] = true;
            _trimmedCount++;
            return true;
        }

        public int TrimRegion(Vector3 center, float radius, int[] changedSegments)
        {
            if (radius <= 0f || changedSegments == null || changedSegments.Length == 0)
            {
                return 0;
            }

            int minimumX = Cell(center.x - radius);
            int maximumX = Cell(center.x + radius);
            int minimumZ = Cell(center.z - radius);
            int maximumZ = Cell(center.z + radius);
            float squaredRadius = radius * radius;
            int changedCount = 0;

            for (int x = minimumX; x <= maximumX; x++)
            {
                for (int z = minimumZ; z <= maximumZ; z++)
                {
                    if (!_spatialCells.TryGetValue(CellKey(x, z), out List<int> candidates))
                    {
                        continue;
                    }

                    for (int index = 0; index < candidates.Count && changedCount < changedSegments.Length; index++)
                    {
                        int segmentIndex = candidates[index];
                        Vector3 delta = _segments[segmentIndex].Position - center;
                        delta.y = 0f;
                        if (delta.sqrMagnitude <= squaredRadius && TryTrim(segmentIndex))
                        {
                            changedSegments[changedCount++] = segmentIndex;
                        }
                    }
                }
            }

            return changedCount;
        }

        public void Reset()
        {
            Array.Clear(_trimmed, 0, _trimmed.Length);
            _trimmedCount = 0;
        }

        private void BuildSpatialIndex()
        {
            for (int index = 0; index < _segments.Length; index++)
            {
                long key = CellKey(Cell(_segments[index].Position.x), Cell(_segments[index].Position.z));
                if (!_spatialCells.TryGetValue(key, out List<int> cell))
                {
                    cell = new List<int>();
                    _spatialCells.Add(key, cell);
                }

                cell.Add(index);
            }
        }

        private int Cell(float coordinate)
        {
            return Mathf.FloorToInt(coordinate / _cellSize);
        }

        private static long CellKey(int x, int z)
        {
            return ((long)x << 32) ^ (uint)z;
        }
    }
}

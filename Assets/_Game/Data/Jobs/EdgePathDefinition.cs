using System;
using System.Collections.Generic;
using LawnEmpire.Gameplay.Trimming;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [Serializable]
    public struct EdgePath
    {
        [SerializeField] private string stableId;
        [SerializeField] private Vector3[] points;

        public EdgePath(string id, Vector3[] pathPoints)
        {
            stableId = id?.Trim() ?? string.Empty;
            points = pathPoints ?? Array.Empty<Vector3>();
        }

        public string StableId => stableId;
        public Vector3[] Points => points ?? Array.Empty<Vector3>();
    }

    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Edge Paths", fileName = "EdgePaths")]
    public sealed class EdgePathDefinition : ScriptableObject
    {
        [SerializeField] private EdgePath[] paths = Array.Empty<EdgePath>();
        [SerializeField, Min(0.1f)] private float segmentLength = 0.45f;
        [SerializeField, Range(0.5f, 1f)] private float completionThreshold = 0.95f;

        public EdgePath[] Paths => paths;
        public float SegmentLength => Mathf.Max(0.1f, segmentLength);
        public float CompletionThreshold => Mathf.Clamp(completionThreshold, 0.5f, 1f);

        public void Configure(EdgePath[] orderedPaths, float logicalSegmentLength, float threshold)
        {
            paths = orderedPaths ?? Array.Empty<EdgePath>();
            segmentLength = Mathf.Max(0.1f, logicalSegmentLength);
            completionThreshold = Mathf.Clamp(threshold, 0.5f, 1f);
        }

        public EdgeState CreateState()
        {
            List<EdgeSegment> segments = new List<EdgeSegment>();
            for (int pathIndex = 0; pathIndex < paths.Length; pathIndex++)
            {
                Vector3[] points = paths[pathIndex].Points;
                for (int pointIndex = 1; pointIndex < points.Length; pointIndex++)
                {
                    Vector3 start = points[pointIndex - 1];
                    Vector3 delta = points[pointIndex] - start;
                    float length = delta.magnitude;
                    if (length < 0.001f)
                    {
                        continue;
                    }

                    Vector3 direction = delta / length;
                    int count = Mathf.Max(1, Mathf.CeilToInt(length / SegmentLength));
                    float step = length / count;
                    for (int segmentIndex = 0; segmentIndex < count; segmentIndex++)
                    {
                        segments.Add(new EdgeSegment(
                            start + direction * (step * (segmentIndex + 0.5f)),
                            direction,
                            pathIndex));
                    }
                }
            }

            return new EdgeState(segments.ToArray(), CompletionThreshold, SegmentLength);
        }
    }
}

using LawnEmpire.Data;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Services;
using Unity.Profiling;
using UnityEngine;

namespace LawnEmpire.Gameplay.Tools
{
    [DefaultExecutionOrder(100)]
    public sealed class MowerCutDetector : MonoBehaviour
    {
        private static readonly ProfilerMarker CutMarker = new ProfilerMarker("LawnEmpire.Mowing.CutCells");

        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController mowerMovement;
        [SerializeField] private MowerConfig config;
        [SerializeField] private Transform cuttingOrigin;
        [SerializeField] private MowingFeedbackController feedback;

        public bool CuttingEnabled { get; private set; } = true;
        public bool IsConfigured => lawn != null && mowerMovement != null && config != null && cuttingOrigin != null;

        public void Configure(
            LawnGridController lawnController,
            MowerMovementController movement,
            MowerConfig mowerConfig,
            Transform origin,
            MowingFeedbackController feedbackController)
        {
            lawn = lawnController;
            mowerMovement = movement;
            config = mowerConfig;
            cuttingOrigin = origin;
            feedback = feedbackController;
        }

        public void SetCuttingEnabled(bool isEnabled)
        {
            CuttingEnabled = isEnabled;
        }

        private void FixedUpdate()
        {
            if (!CuttingEnabled || !IsConfigured || !lawn.IsInitialized || mowerMovement.CurrentSpeed < 0.05f)
            {
                return;
            }

            CutAt(cuttingOrigin.position);
        }

        public int CutAt(Vector3 worldCenter)
        {
            using (CutMarker.Auto())
            {
                return CutAtInternal(worldCenter);
            }
        }

        private int CutAtInternal(Vector3 worldCenter)
        {
            float radius = config.CuttingWidth * 0.5f;
            lawn.GetCandidateCellRange(worldCenter, radius, out int minX, out int minZ, out int maxX, out int maxZ);
            if (minX > maxX || minZ > maxZ)
            {
                return 0;
            }

            Vector3 localCenter = lawn.transform.InverseTransformPoint(worldCenter);
            float halfCell = lawn.Config.LogicalCellSize * 0.5f;
            float radiusSquared = radius * radius;
            int newlyCut = 0;
            Vector3 feedbackPositionSum = Vector3.zero;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector3 cellCenter = lawn.GetCellLocalCenter(x, z);
                    float deltaX = Mathf.Max(0f, Mathf.Abs(cellCenter.x - localCenter.x) - halfCell);
                    float deltaZ = Mathf.Max(0f, Mathf.Abs(cellCenter.z - localCenter.z) - halfCell);
                    if (deltaX * deltaX + deltaZ * deltaZ > radiusSquared)
                    {
                        continue;
                    }

                    if (lawn.TryCutCell(x, z, out Vector3 worldCellCenter))
                    {
                        newlyCut++;
                        feedbackPositionSum += worldCellCenter;
                    }
                }
            }

            lawn.CommitCutBatch(newlyCut);
            if (newlyCut > 0 && feedback != null)
            {
                feedback.ReportCut(newlyCut, feedbackPositionSum / newlyCut);
            }

            return newlyCut;
        }
    }
}

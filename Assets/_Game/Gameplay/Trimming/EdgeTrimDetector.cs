using System;
using LawnEmpire.Data.Jobs;
using UnityEngine;

namespace LawnEmpire.Gameplay.Trimming
{
    public sealed class EdgeTrimDetector : MonoBehaviour
    {
        [SerializeField] private Transform trimmingHead;
        [SerializeField] private TrimmerConfig config;
        [SerializeField] private TrimmerMovementController movement;
        [SerializeField] private EdgeVisualController visuals;

        private readonly int[] _changedSegments = new int[32];
        private EdgeState _state;

        public event Action<int> SegmentsTrimmed;

        public bool CuttingEnabled { get; private set; }
        public EdgeState State => _state;

        public void Configure(
            Transform head,
            TrimmerConfig trimmerConfig,
            TrimmerMovementController trimmerMovement,
            EdgeVisualController edgeVisuals)
        {
            trimmingHead = head;
            config = trimmerConfig;
            movement = trimmerMovement;
            visuals = edgeVisuals;
        }

        public void Initialize(EdgeState state)
        {
            _state = state;
            visuals.Initialize(state);
        }

        public void SetCuttingEnabled(bool enabled)
        {
            CuttingEnabled = enabled;
        }

        public int TrimAt(Vector3 worldPosition)
        {
            if (_state == null || config == null)
            {
                return 0;
            }

            int changed = _state.TrimRegion(worldPosition, config.TrimmingRadius, _changedSegments);
            if (changed > 0)
            {
                visuals.RefreshSegments(_changedSegments, changed);
                SegmentsTrimmed?.Invoke(changed);
            }

            return changed;
        }

        private void FixedUpdate()
        {
            if (CuttingEnabled &&
                trimmingHead != null &&
                movement != null &&
                movement.CurrentSpeed > 0.05f)
            {
                TrimAt(trimmingHead.position);
            }
        }
    }
}

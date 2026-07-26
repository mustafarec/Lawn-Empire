using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using UnityEngine;
using UnityEngine.UI;

namespace LawnEmpire.UI
{
    public sealed class PrototypeDebugPanel : MonoBehaviour
    {
        [SerializeField] private bool enabledForDevelopment;
        [SerializeField] private Text debugText;
        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController mower;
        [SerializeField] private PrototypeGameFlow gameFlow;

        private float _nextRefreshTime;

        public bool IsConfigured => debugText != null && lawn != null && mower != null && gameFlow != null;
        public bool EnabledForDevelopment => enabledForDevelopment;

        public void Configure(Text label, LawnGridController lawnController, MowerMovementController mowerController, PrototypeGameFlow flow, bool enabledByDefault)
        {
            debugText = label;
            lawn = lawnController;
            mower = mowerController;
            gameFlow = flow;
            enabledForDevelopment = enabledByDefault;
        }

        private void Awake()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            gameObject.SetActive(false);
#else
            if (!enabledForDevelopment)
            {
                gameObject.SetActive(false);
            }
#endif
        }

        private void Update()
        {
            if (debugText == null || lawn == null || mower == null || gameFlow == null || Time.unscaledTime < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.unscaledTime + 0.25f;
            float progress = lawn.Grid == null ? 0f : lawn.Grid.Progress;
            int cutCells = lawn.Grid == null ? 0 : lawn.Grid.CutCells;
            int totalCells = lawn.Grid == null ? 0 : lawn.Grid.TotalCells;
            debugText.text = $"State: {gameFlow.State}\nCells: {cutCells}/{totalCells}\nProgress: {progress:P1}\nSpeed: {mower.CurrentSpeed:F1}";
        }
    }
}

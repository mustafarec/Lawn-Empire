using System;
using UnityEngine;
using UnityEngine.UI;

namespace LawnEmpire.UI
{
    public sealed class PrototypeUIController : MonoBehaviour
    {
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private Button restartButton;

        public event Action RestartRequested;

        public bool IsConfigured => progressText != null && progressFill != null && completionPanel != null && restartButton != null;
        public bool IsCompletionVisible => completionPanel != null && completionPanel.activeSelf;

        public void Configure(Text percentageText, Image fill, GameObject panel, Button restart)
        {
            progressText = percentageText;
            progressFill = fill;
            completionPanel = panel;
            restartButton = restart;
        }

        private void Awake()
        {
            if (!IsConfigured)
            {
                Debug.LogError("PrototypeUIController has missing UI references.", this);
                enabled = false;
                return;
            }

            restartButton.onClick.AddListener(HandleRestartClicked);
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(HandleRestartClicked);
            }
        }

        public void SetProgress(float normalizedProgress)
        {
            float clamped = Mathf.Clamp01(normalizedProgress);
            progressFill.fillAmount = clamped;
            progressText.text = $"Mowed {Mathf.RoundToInt(clamped * 100f)}%";
        }

        public void ShowCompletion(bool visible)
        {
            completionPanel.SetActive(visible);
        }

        private void HandleRestartClicked()
        {
            RestartRequested?.Invoke();
        }
    }
}

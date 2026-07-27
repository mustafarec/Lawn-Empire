using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Tool", fileName = "Tool")]
    public sealed class ToolDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayName;
        [SerializeField] private string hudLabel;

        public string StableId => stableId;
        public string DisplayName => displayName;
        public string HudLabel => string.IsNullOrWhiteSpace(hudLabel) ? displayName : hudLabel;
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(stableId) &&
            !string.IsNullOrWhiteSpace(displayName);

        public void Configure(string id, string name, string label)
        {
            stableId = id?.Trim() ?? string.Empty;
            displayName = name?.Trim() ?? string.Empty;
            hudLabel = label?.Trim() ?? string.Empty;
        }
    }
}

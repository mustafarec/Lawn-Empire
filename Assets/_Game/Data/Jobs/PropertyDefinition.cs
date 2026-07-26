using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Property", fileName = "Property")]
    public sealed class PropertyDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;

        public string StableId => stableId;
        public string DisplayName => displayName;
        public string Description => description;

        public void Configure(string id, string propertyName, string propertyDescription)
        {
            stableId = id?.Trim() ?? string.Empty;
            displayName = propertyName?.Trim() ?? string.Empty;
            description = propertyDescription?.Trim() ?? string.Empty;
        }
    }
}

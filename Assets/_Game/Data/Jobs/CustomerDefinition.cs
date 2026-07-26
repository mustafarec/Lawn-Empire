using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Customer", fileName = "Customer")]
    public sealed class CustomerDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayName;

        public string StableId => stableId;
        public string DisplayName => displayName;

        public void Configure(string id, string customerName)
        {
            stableId = id?.Trim() ?? string.Empty;
            displayName = customerName?.Trim() ?? string.Empty;
        }
    }
}

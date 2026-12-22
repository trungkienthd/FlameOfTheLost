using UnityEngine;
using System.Collections.Generic;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "ItmCtn_New", menuName = "Data/FlameOfTheLost/World/Environment/Interactable/ItemContainerProfile")]
    public class ItemContainerProfile : FOTLWorldObjectProfile
    {
        // --- Data / Configs ---
        //  1. Inventory
        [Header("Inventory")]
        [SerializeField] private List<ItemContainerItemEntry> _initialItemEntries = new();
        [SerializeField, Min(1)] private int _maximumEntryCount = 20;
        public IReadOnlyList<ItemContainerItemEntry> InitialItems => _initialItemEntries;
        public int MaximumEntryCount => Mathf.Max(1, _maximumEntryCount);
    }
}

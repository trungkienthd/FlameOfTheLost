using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class ItemContainerItemEntry
    {
        // --- Data / Configs ---
        [SerializeField] private ItemProfile _item;
        [SerializeField, Min(1)] private int _quantity = 1;
        public ItemProfile Item => _item;
        public int Quantity => _quantity;

        [SerializeField] private ItemContainerItemRefreshType _refreshType = ItemContainerItemRefreshType.NonRenewable;
        public ItemContainerItemRefreshType RefreshType => _refreshType;
    }
}
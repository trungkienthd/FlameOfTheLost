using System;
using System.Collections.Generic;

namespace FlameOfTheLost
{
    [Serializable]
    public class ItemContainerCollectionSaveData
    {
        public List<ItemContainerCollectionRecord> Records = new();
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlameOfTheLost
{
    public sealed class ItemContainerCollectionController : FOTLSingletonMonoBehaviour<ItemContainerCollectionController>,
        ISaveDataHandler<ItemContainerCollectionSaveData>
    {
        // --- Singleton ---
        protected override bool PersistAcrossScenes => true;

        // --- Configs ---
        private const string MAIN_MENU_SCENE_NAME = "MainMenu";

        // --- Runtime ---
        private readonly Dictionary<(int ContainerId, int ItemId), int> _collectionRecords = new();

        // --- Public APIs ---
        //  1. Collection Queries
        public int GetCollectedQuantity(int containerId, int itemId)
        {
            if (containerId <= 0) return 0;
            if (itemId <= 0) return 0;

            return _collectionRecords.TryGetValue((containerId, itemId), out int quantity)
                ? quantity
                : 0;
        }

        //  2. Reset
        public void ResetCollectionRecords()
        {
            _collectionRecords.Clear();
        }

        //  3. Save Data
        public ItemContainerCollectionSaveData CaptureSaveData()
        {
            ItemContainerCollectionSaveData saveData = new();

            foreach (var pair in _collectionRecords)
            {
                if (pair.Value <= 0) continue;

                saveData.Records.Add
                (
                    new ItemContainerCollectionRecord
                    {
                        ContainerProfileId = pair.Key.ContainerId,
                        ItemProfileId = pair.Key.ItemId,
                        CollectedQuantity = pair.Value
                    }
                );
            }

            return saveData;
        }

        public void RestoreSaveData(ItemContainerCollectionSaveData saveData)
        {
            this.ResetCollectionRecords();

            if (saveData?.Records == null) return;

            foreach (ItemContainerCollectionRecord record in saveData.Records)
            {
                if (record == null) continue;
                if (record.ContainerProfileId <= 0) continue;
                if (record.ItemProfileId <= 0) continue;
                if (record.CollectedQuantity <= 0) continue;

                var key = (record.ContainerProfileId, record.ItemProfileId);

                // Handle duplicated records defensively.
                int existingQuantity = this.GetCollectedQuantity(record.ContainerProfileId, record.ItemProfileId);

                _collectionRecords[key] = Mathf.Max(existingQuantity, record.CollectedQuantity);
            }
        }

        // --- Internal APIs ---
        internal void SetCollectedQuantity(int containerId, int itemId, int collectedQuantity)
        {
            if (containerId <= 0) return;
            if (itemId <= 0) return;

            var key = (containerId, itemId);

            if (collectedQuantity <= 0)
            {
                _collectionRecords.Remove(key);
                return;
            }

            _collectionRecords[key] = collectedQuantity;
        }

        // --- Helpers ---
        private void HandleActiveSceneChanged(Scene previousScene, Scene nextScene)
        {
            if (this != ItemContainerCollectionController.Instance) return;

            if (nextScene.name == ItemContainerCollectionController.MAIN_MENU_SCENE_NAME)
            {
                UnityEngine.Object.Destroy(this.gameObject);
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            SceneManager.activeSceneChanged += this.HandleActiveSceneChanged;
        }
        protected override void UnbindInternalReferences()
        {
            SceneManager.activeSceneChanged -= this.HandleActiveSceneChanged;

            base.UnbindInternalReferences();
        }
        protected override void CleanupStates()
        {
            this.ResetCollectionRecords();

            base.CleanupStates();
        }
    }
}
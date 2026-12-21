using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GameConditionSaveHandler : GameConditionSubBehaviourBase
    {
        // --- Public APIs ---
        //  1. Save Data Capture
        public GameConditionSaveData CaptureSaveData()
        {
            if (!this.EnsureBound()) return null;

            if (!this.GameConditionController.HasValidConfiguration) return null;

            GameConditionSaveData saveData = new();

            foreach (KeyValuePair<GameConditionKey, bool> pair in this.GameConditionController.ConditionStates)
            {
                if (pair.Key == GameConditionKey.None) continue;

                GameConditionPersistenceType persistenceType = this.GameConditionController.GetConditionPersistenceType(pair.Key);

                if (persistenceType != GameConditionPersistenceType.Persistent) continue;

                saveData.States[pair.Key] = pair.Value;
            }

            return saveData;
        }

        //  2. Save Data Restoration
        //      2.1. Ordinary Save Reload
        public void RestoreSaveData(GameConditionSaveData saveData)
        {
            if (!this.EnsureBound()) return;
            if (!this.GameConditionController.HasValidConfiguration) return;

            this.GameConditionController.RestoreConditionStates(saveData?.States);
        }

        //      2.2. Scene Arrival Restoration
        public void RestoreSaveDataForSceneArrival(GameConditionSaveData saveData, string destinationSceneName)
        {
            if (!this.EnsureBound()) return;
            if (!this.GameConditionController.HasValidConfiguration) return;

            if (string.IsNullOrWhiteSpace(destinationSceneName))
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionSaveHandler)}] Cannot restore Game Conditions for scene arrival without a valid destination scene name.", this);
                return;
            }

            this.GameConditionController.RestoreConditionStates(saveData?.States, destinationSceneName);
        }
    }
}
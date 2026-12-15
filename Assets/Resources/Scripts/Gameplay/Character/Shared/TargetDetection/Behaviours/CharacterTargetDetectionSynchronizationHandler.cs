using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterTargetDetectionSynchronizationHandler : CharacterTargetDetectionSubBehaviourBase
    {
        // --- Configs ---
        public float SynchronizationInterval => this.IsBound
            ? this.TargetDetectionHandler.SynchronizationInterval
            : 0.05f;

        // --- Runtime ---
        [Header("Runtime - Synchronization")]
        [SerializeField] private float _nextSynchronizationTime;
        public float NextSynchronizationTime => _nextSynchronizationTime;

        // --- Internal APIs ---
        //  1. Synchronization Scheduling
        internal void Tick()
        {
            if (!this.IsBound) return;

            if (!this.TargetDetectionHandler.CanDetect) return;
            if (this.TargetDetectionHandler.DetectionSourceCount == 0) return;

            if (Time.time < _nextSynchronizationTime) return;

            this.ResynchronizePhysicalTargets();
        }

        internal void RequestPhysicalResynchronization()
        {
            _nextSynchronizationTime = 0f;
        }

        //  2. Physical Synchronization
        internal void ResynchronizePhysicalTargets()
        {
            if (!this.IsBound) return;

            if (!this.TargetDetectionHandler.CanDetect) return;

            foreach (var entry in this.TargetDetectionHandler.DetectedCharactersBySource)
            {
                CharacterTargetDetectionSourceSubBehaviourBase source = entry.Key;

                HashSet<CharacterRootController> characters = entry.Value;

                characters.Clear();

                if (!this.TargetDetectionHandler.IsSourceActive(source)) continue;

                source.CollectDetectedCharacters(characters);

                characters.RemoveWhere(character => !this.TargetDetectionHandler.IsPhysicalCandidate(character));
            }

            _nextSynchronizationTime = Time.time + this.SynchronizationInterval;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnBound(CharacterTargetDetectionHandler brainBehaviour)
        {
            base.OnBound(brainBehaviour);

            this.RequestPhysicalResynchronization();
        }
        protected override void OnUnbinding(CharacterTargetDetectionHandler brainBehaviour)
        {
            this.RequestPhysicalResynchronization();

            base.OnUnbinding(brainBehaviour);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CleanupStates()
        {
            this.RequestPhysicalResynchronization();

            base.CleanupStates();
        }
    }
}
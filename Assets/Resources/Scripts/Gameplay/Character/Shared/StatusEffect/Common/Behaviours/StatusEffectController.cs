using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(StatusEffectFlagHandler))]
    [RequireComponent(typeof(StatusEffectStatModifierHandler))]
    [RequireComponent(typeof(StatusEffectStatPeriodicHandler))]
    public class StatusEffectController : CharacterConfiguredBehaviourBase<StatusEffectGuardConfig>,
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- Data / Configs ---
        //  1. Guard Configuration
        public StatusEffectGuardConfig GuardConfig => this.Config;

        // --- References
        //  1. Sub-behaviours
        private StatusEffectFlagHandler         FlagHandler         => this.CharacterRootController.StatusEffectFlagHandler;
        private StatusEffectStatModifierHandler StatModifierHandler => this.CharacterRootController.StatusEffectStatModifierHandler;
        private StatusEffectStatPeriodicHandler StatPeriodicHandler => this.CharacterRootController.StatusEffectStatPeriodicHandler;

        //  2. VFX References
        [Header("References - VFX")]
        [SerializeField] private GameObject _statusEffectVFXInstancePrefab;
        private GameObject StatusEffectVFXInstancePrefab => _statusEffectVFXInstancePrefab;
        private Transform StatusEffectVFXHolder => this.CharacterRootController?.StatusEffectVFXHolder;

        private readonly Dictionary<uint, StatusEffectVFXHandler> _runtimeVFXMap = new();
        private IReadOnlyDictionary<uint, StatusEffectVFXHandler> RuntimeVFXMap => _runtimeVFXMap;

        // --- Runtime ---
        //  2. SE Lists
        [Header("Runtime - SE Instances")]
        [SerializeField] private List<RuntimeStatusEffect> _runtimeStatusEffects = new();
        public IReadOnlyList<RuntimeStatusEffect> RuntimeStatusEffects => _runtimeStatusEffects;

        private uint _nextRuntimeID = 1;
        private uint NextRuntimeID
        {
            get => _nextRuntimeID;
            set => _nextRuntimeID = value;
        }

        //  3. Death Disable State
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        // --- Events ---
        public event Action OnRuntimeListChanged;     // add/remove/clear/expire
        public event Action OnRuntimeValuesChanged;   // stacks/potency/duration refresh without list size change

        // --- Unity Callbacks ---
        private void Update()
        {
            if (this.IsDeathDisabled) return;

            float dt = Time.deltaTime;

            bool listIsChanged = false;

            // Tick timed effects and remove expired effects.
            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; i--)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];

                if (runtimeStatusEffect == null || runtimeStatusEffect.Profile == null)
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        listIsChanged = true;
                    }

                    continue;
                }

                runtimeStatusEffect.TickDuration(dt);

                if (runtimeStatusEffect.IsExpired)
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        listIsChanged = true;
                    }
                }
            }

            // Enforce existing immunity rules.
            if (this.EnforceImmunityRulesAndPurge())
            {
                listIsChanged = true;
            }

            if (listIsChanged)
            {
                this.OnRuntimeListChanged?.Invoke();

                this.ForceRecomputeAll();
            }
        }

        // --- Public APIs ---
        //  1. Apply or refresh a status effect; returns runtime id
        public uint ApplyStatusEffect(StatusEffectProfile profile, GameObject source, float potency = 1f)
        {
            if (this.IsDeathDisabled) return 0;

            if (profile == null)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(StatusEffectController)}] Attempted to apply NULL profile.");
                return 0;
            }

            if (!this.CanApply(profile)) return 0;

            // Find an active effect from the same source.
            int index = _runtimeStatusEffects.FindIndex
            (
                se => 
                    se != null && 
                    se.IsActive && 
                    se.Profile.Id == profile.Id && 
                    se.Source == source
            );

            // a. Existing effect
            if (index >= 0)
            {
                RuntimeStatusEffect existingEffect = this.RuntimeStatusEffects[index];

                uint runtimeID = existingEffect.RuntimeID;

                this.RefreshExistingStatusEffect(existingEffect, potency);

                this.OnRuntimeValuesChanged?.Invoke();

                if (this.IsDeathDisabled) return 0;

                bool purged = this.EnforceImmunityRulesAndPurge();
                if (purged)
                {
                    this.OnRuntimeListChanged?.Invoke();
                }

                this.ForceRecomputeAll();

                if (this.IsDeathDisabled) return 0;

                if (!this.ContainsRuntimeStatusEffect(runtimeID, existingEffect)) return 0;

                this.EnsureStatusEffectVFX(existingEffect);

                return runtimeID;
            }

            // b. New effect
            RuntimeStatusEffect newStatusEffect = new()
            {
                RuntimeID = this.NextRuntimeID++,
                Profile = profile,
                Source = source,
                Potency = Mathf.Max(0f, potency),
                CurrentStacks = 1
            };

            newStatusEffect.ResetDuration();

            _runtimeStatusEffects.Add(newStatusEffect);

            this.EnforceImmunityRulesAndPurge();

            this.OnRuntimeListChanged?.Invoke();

            this.ForceRecomputeAll();

            if (this.IsDeathDisabled) return 0;

            if (!this.ContainsRuntimeStatusEffect(newStatusEffect.RuntimeID, newStatusEffect)) return 0;

            this.EnsureStatusEffectVFX(newStatusEffect);

            return newStatusEffect.RuntimeID;
        }

        //  2. Check for status effect by ID
        public bool HasStatusEffect(int statusEffectID)
        {
            return _runtimeStatusEffects.Exists
            (
                se =>
                    se != null &&
                    se.IsActive &&
                    se.Profile.Id == statusEffectID
            );
        }

        //  3. Check if a status effect can be applied (immunity rules)
        public bool CanApply(StatusEffectProfile profile)
        {
            if (profile == null) return false;

            // If the incoming effect itself grants an immunity flag, always allow it.
            bool incomingIsImmunity =
                this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreAllStatusEffects)     ||
                this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreDebuffStatusEffects)  ||
                this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreBuffStatusEffects);

            if (incomingIsImmunity) return true;

            // Non-immunity status effects
            //  If IgnoreAll is active, block anything that is not an immunity.
            if (this.HasActiveFlag(StatusEffectFlagTarget.IgnoreAllStatusEffects)) return false;

            //  Debuff/Buff immunity blocks new incoming effects based on Affinity
            bool ignoreDebuff = this.HasActiveFlag(StatusEffectFlagTarget.IgnoreDebuffStatusEffects);
            bool ignoreBuff = this.HasActiveFlag(StatusEffectFlagTarget.IgnoreBuffStatusEffects);

            //  Treat Mixed as both (conservative & consistent with "immune to debuffs/buffs being applied")
            if (ignoreDebuff    && (profile.Affinity == StatusEffectAffinityType.Debuff || profile.Affinity == StatusEffectAffinityType.Mixed)) return false;
            if (ignoreBuff      && (profile.Affinity == StatusEffectAffinityType.Buff   || profile.Affinity == StatusEffectAffinityType.Mixed)) return false;

            return true;
        }

        //  4. Remove Status Effect(s)
        public bool RemoveStatusEffectsFromSource(GameObject source)
        {
            if (source == null) return false;
            return this.RemoveAllFromSource(source);
        }

        //  5. Expose consumer behaviours for accessing in handlers
        public MonoBehaviour[] GetStatusEffectConsumerBehaviours()
        {
            Transform searchRoot = this.CharacterRootController != null
                ? this.CharacterRootController.transform
                : this.transform.root;

            return searchRoot.GetComponentsInChildren<MonoBehaviour>(true);
        }

        //  6. Status Effect removal
        public bool RemoveStatusEffect(uint runtimeID)
        {
            if (runtimeID == 0) return false;

            int index = _runtimeStatusEffects.FindIndex
            (
                se =>
                    se != null &&
                    se.RuntimeID == runtimeID
            );

            if (index < 0) return false;

            if (!this.RemoveRuntimeStatusEffectAt(index)) return false;

            this.OnRuntimeListChanged?.Invoke();

            this.ForceRecomputeAll();

            return true;
        }
        public bool RemoveStatusEffectsByProfileID(int statusEffectID)
        {
            bool removedAny = false;

            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; i--)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];

                if (runtimeStatusEffect == null || runtimeStatusEffect.Profile == null) continue;
                if (runtimeStatusEffect.Profile.Id != statusEffectID) continue;

                if (this.RemoveRuntimeStatusEffectAt(i))
                {
                    removedAny = true;
                }
            }

            if (!removedAny) return false;

            this.OnRuntimeListChanged?.Invoke();

            this.ForceRecomputeAll();

            return true;
        }

        //  7. Interface implementation
        //      7.1. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 20;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.RemoveAllStatusEffectVFXInstances();

            _runtimeStatusEffects.Clear();

            this.NextRuntimeID = 1;

            this.FlagHandler?.ClearAndApply();
            this.StatModifierHandler?.ClearAndApply();
            this.StatPeriodicHandler?.ClearAndApply();

            this.OnRuntimeListChanged?.Invoke();

            this.ForceRecomputeAll();

            // Reapply inherent Character effects.
            this.ApplyInitialStatusEffects();
        }

        //      7.2. ICharacterDeathDisablable implementation
        public int DeathDisablePriority => 50;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.RemoveAllStatusEffectVFXInstances();

            _runtimeStatusEffects.Clear();
            this.NextRuntimeID = 1;

            this.FlagHandler?.ClearAndApply();
            this.StatModifierHandler?.ClearAndApply();
            this.StatPeriodicHandler?.ClearAndApply();

            this.OnRuntimeListChanged?.Invoke();

            this.ForceRecomputeAll();
        }

        // --- Helpers ---
        //  0. Runtime ID Sync (Start)
        private void SyncNextRuntimeID()
        {
            uint maxRuntimeID = 0;

            for (int i = 0; i < this.RuntimeStatusEffects.Count; i++)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];
                if (runtimeStatusEffect == null) continue;

                if (runtimeStatusEffect.RuntimeID > maxRuntimeID)
                {
                    maxRuntimeID = runtimeStatusEffect.RuntimeID;
                }
            }

            this.NextRuntimeID = maxRuntimeID + 1;
        }

        //  1. Runtime SEs Removal
        private bool RemoveRuntimeStatusEffectAt(int index)
        {
            if (index < 0 || index >= this.RuntimeStatusEffects.Count) return false;

            RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[index];
            uint runtimeID = runtimeStatusEffect != null ? runtimeStatusEffect.RuntimeID : 0;

            _runtimeStatusEffects.RemoveAt(index);

            if (runtimeID != 0)
            {
                this.RemoveStatusEffectVFX(runtimeID);
            }

            return true;
        }

        //private bool RemoveByRuntimeID(uint runtimeID)
        //{
        //    int idx = _runtimeStatusEffects.FindIndex(se => se.RuntimeID == runtimeID);
        //    if (idx < 0) return false;

        //    if (!this.RemoveRuntimeStatusEffectAt(idx)) return false;

        //    this.OnRuntimeListChanged?.Invoke();
        //    this.ForceRecomputeAll();
        //    return true;
        //}

        private bool RemoveAllFromSource(GameObject source)
        {
            bool removedAny = false;

            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; i--)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];
                if (runtimeStatusEffect == null || runtimeStatusEffect.Source != source) continue;

                if (this.RemoveRuntimeStatusEffectAt(i))
                {
                    removedAny = true;
                }
            }

            if (!removedAny) return false;

            this.OnRuntimeListChanged?.Invoke();
            this.ForceRecomputeAll();
            return true;
        }

        private bool RemoveAll()
        {
            if (this.RuntimeStatusEffects.Count <= 0) return false;

            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; i--)
            {
                this.RemoveRuntimeStatusEffectAt(i);
            }

            this.OnRuntimeListChanged?.Invoke();
            this.ForceRecomputeAll();
            return true;
        }

        //  2. Recompute
        private void ForceRecomputeAll()
        {
            this.FlagHandler?.Recompute();
            this.StatModifierHandler?.Recompute();
            this.StatPeriodicHandler?.Recompute();
        }

        //  3. SE Flag Immunity Rules
        private bool EnforceImmunityRulesAndPurge()
        {
            bool ignoreAll      = this.HasActiveFlag(StatusEffectFlagTarget.IgnoreAllStatusEffects);
            bool ignoreDebuff   = this.HasActiveFlag(StatusEffectFlagTarget.IgnoreDebuffStatusEffects);
            bool ignoreBuff     = this.HasActiveFlag(StatusEffectFlagTarget.IgnoreBuffStatusEffects);

            if (!ignoreAll && !ignoreDebuff && !ignoreBuff) return false;

            bool removedAny = false;
            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; i--)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];
                StatusEffectProfile profile = runtimeStatusEffect?.Profile;
                if (profile == null)
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        removedAny = true;
                    }
                    continue;
                }

                // Never purge the immunity providers themselves.
                bool isImmunityProvider =
                    this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreAllStatusEffects)     ||
                    this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreDebuffStatusEffects)  ||
                    this.ProfileHasFlag(profile, StatusEffectFlagTarget.IgnoreBuffStatusEffects);

                // Never purge the immunity providers themselves
                if (isImmunityProvider) continue;

                if (ignoreAll)
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        removedAny = true;
                    }
                    continue;
                }

                // Mixed is treated as both => purged by either side immunity.
                if (ignoreDebuff && (profile.Affinity == StatusEffectAffinityType.Debuff || profile.Affinity == StatusEffectAffinityType.Mixed))
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        removedAny = true;
                    }
                    continue;
                }

                if (ignoreBuff && (profile.Affinity == StatusEffectAffinityType.Buff || profile.Affinity == StatusEffectAffinityType.Mixed))
                {
                    if (this.RemoveRuntimeStatusEffectAt(i))
                    {
                        removedAny = true;
                    }
                    continue;
                }
            }

            return removedAny;
        }

        private bool HasActiveFlag(StatusEffectFlagTarget flagType)
        {
            if (flagType == StatusEffectFlagTarget.None) return false;

            for (int i = 0; i < this.RuntimeStatusEffects.Count; i++)
            {
                RuntimeStatusEffect runtimeStatusEffect = this.RuntimeStatusEffects[i];

                if (runtimeStatusEffect == null) continue;
                if (!runtimeStatusEffect.IsActive) continue;

                if (this.ProfileHasFlag(runtimeStatusEffect.Profile, flagType)) return true;
            }

            return false;
        }

        private bool ProfileHasFlag(StatusEffectProfile profile, StatusEffectFlagTarget flagType)
        {
            if (profile == null) return false;

            if (flagType == StatusEffectFlagTarget.None) return false;

            var flags = profile.Flags;
            if (flags == null) return false;

            for (int i = 0; i < flags.Count; i++)
            {
                StatusEffectFlagContributionEntry flag = flags[i];

                if (flag == null) continue;
                if (!flag.IsEnabled) continue;
                if (flag.Flag == flagType) return true;
            }

            return false;
        }

        //  4. Refresh
        private void RefreshExistingStatusEffect(RuntimeStatusEffect runtimeStatusEffect, float potency)
        {
            if (runtimeStatusEffect == null || runtimeStatusEffect.Profile == null) return;

            StatusEffectProfile profile = runtimeStatusEffect.Profile;

            potency = Mathf.Max(0f, potency);

            switch (profile.DurationRefreshType)
            {
                case StatusEffectDurationRefreshType.Extend:
                    {
                        runtimeStatusEffect.CurrentStacks = Mathf.Clamp(runtimeStatusEffect.CurrentStacks + 1, 1, profile.MaxStacks);

                        if (runtimeStatusEffect.IsTimed)
                        {
                            float maxDuration = profile.Duration * profile.MaxStacks;

                            runtimeStatusEffect.RemainingDuration = Mathf.Clamp(runtimeStatusEffect.RemainingDuration + profile.Duration, 0f, maxDuration);
                        }

                        break;
                    }

                case StatusEffectDurationRefreshType.Refresh:
                    {
                        runtimeStatusEffect.ResetDuration();

                        break;
                    }

                case StatusEffectDurationRefreshType.Remain:
                    {
                        if (potency > runtimeStatusEffect.Potency)
                        {
                            runtimeStatusEffect.Potency = potency;

                            runtimeStatusEffect.ResetDuration();
                        }

                        break;
                    }
            }
        }

        //  5. Runtime Validation
        private bool ContainsRuntimeStatusEffect(uint runtimeID, RuntimeStatusEffect expectedInstance)
        {
            return _runtimeStatusEffects.Exists
            (
                se =>
                    se != null &&
                    se.IsActive &&
                    se.RuntimeID == runtimeID &&
                    UnityEngine.Object.ReferenceEquals(se, expectedInstance)
             );
        }

        //  6. Initial Status Effect
        private void ApplyInitialStatusEffects()
        {
            if (this.IsDeathDisabled) return;

            if (this.CharacterRootController == null) return;

            CharacterProfile profile = this.CharacterRootController.Profile;
            if (profile == null) return;

            var initialStatusEffects = profile.InitialStatusEffects;
            if (initialStatusEffects == null) return;

            GameObject source = this.CharacterRootController.CharacterRoot;

            foreach (var entry in initialStatusEffects)
            {
                if (this.IsDeathDisabled) return;

                if (entry == null) continue;
                if (!entry.IsValid) continue;
                if (entry.Chance < 1f && UnityEngine.Random.value >= entry.Chance) continue;

                // Avoid applying the same initial effect twice from the same Character source.
                bool alreadyApplied = _runtimeStatusEffects.Exists
                (
                    se =>
                        se != null &&
                        se.IsActive &&
                        se.Profile.Id == entry.StatusEffect.Id &&
                        se.Source == source
                );

                if (alreadyApplied) continue;

                this.ApplyStatusEffect(entry.StatusEffect, source, entry.Potency);
            }
        }

        //  7. SE VFX
        private void EnsureStatusEffectVFX(RuntimeStatusEffect runtimeStatusEffect)
        {
            if (runtimeStatusEffect == null || runtimeStatusEffect.Profile == null) return;
            if (this.StatusEffectVFXHolder == null || this.StatusEffectVFXInstancePrefab == null) return;

            if (this.RuntimeVFXMap.TryGetValue(runtimeStatusEffect.RuntimeID, out StatusEffectVFXHandler existingHandler))
            {
                if (existingHandler != null) return;
                _runtimeVFXMap.Remove(runtimeStatusEffect.RuntimeID);
            }

            GameObject instance = UnityEngine.Object.Instantiate(this.StatusEffectVFXInstancePrefab, this.StatusEffectVFXHolder);
            instance.name = $"StatusEffectVFX_{runtimeStatusEffect.Profile.name}_{runtimeStatusEffect.RuntimeID}";

            StatusEffectVFXHandler handler = instance.GetComponent<StatusEffectVFXHandler>();
            if (handler == null)
            {
                UnityEngine.Object.Destroy(instance);
                return;
            }

            handler.Initialize
            (
                runtimeStatusEffect.RuntimeID,
                runtimeStatusEffect.Profile,
                this.gameObject,
                this.CharacterRootController.VisualController.SpriteRenderer.sortingOrder
            );

            _runtimeVFXMap[runtimeStatusEffect.RuntimeID] = handler;
        }
        private void EnsureStatusEffectVFXForAllRuntimeStatusEffects()
        {
            for (int i = 0; i < this.RuntimeStatusEffects.Count; i++)
            {
                this.EnsureStatusEffectVFX(this.RuntimeStatusEffects[i]);
            }
        }

        private void RemoveStatusEffectVFX(uint runtimeID)
        {
            if (!this.RuntimeVFXMap.TryGetValue(runtimeID, out StatusEffectVFXHandler handler)) return;

            if (handler != null)
            {
                UnityEngine.Object.Destroy(handler.gameObject);
            }

            _runtimeVFXMap.Remove(runtimeID);
        }

        private void RemoveAllStatusEffectVFXInstances()
        {
            foreach (var kvp in this.RuntimeVFXMap)
            {
                StatusEffectVFXHandler handler = kvp.Value;

                if (handler != null)
                {
                    UnityEngine.Object.Destroy(handler.gameObject);
                }
            }

            _runtimeVFXMap.Clear();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.StatusEffectVFXHolder == null) Debug.LogError($"[{this.CharacterName}.{nameof(StatusEffectController)}] StatusEffectVFXHolder reference is missing. Status effect VFX will not be displayed.", this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.FlagHandler?.Bind(this);
            this.StatModifierHandler?.Bind(this);
            this.StatPeriodicHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.SyncNextRuntimeID();

            // In case the runtime list was pre-seeded in editor/debug
            bool listChanged = this.EnforceImmunityRulesAndPurge();

            this.ForceRecomputeAll();

            if (listChanged)
            {
                this.OnRuntimeListChanged?.Invoke();
            }
        }
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (this.StatusEffectVFXInstancePrefab == null) _statusEffectVFXInstancePrefab = UnityEngine.Resources.Load<GameObject>("Prefabs/StatusEffectVFXInstance");
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.StatusEffectVFXInstancePrefab == null) Debug.LogError($"[{this.CharacterName}.{nameof(StatusEffectController)}] {nameof(this.StatusEffectVFXInstancePrefab)} reference is missing. Status effect VFX will not be displayed.", this);
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.ApplyInitialStatusEffects();

            this.EnsureStatusEffectVFXForAllRuntimeStatusEffects();
        }
    }
}
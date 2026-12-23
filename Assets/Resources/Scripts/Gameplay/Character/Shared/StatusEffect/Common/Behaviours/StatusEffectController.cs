using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(StatusEffectApplicationHandler), typeof(StatusEffectLifetimeHandler), typeof(StatusEffectImmunityHandler))]
    [RequireComponent(typeof(StatusEffectFlagHandler), typeof(StatusEffectStatModifierHandler), typeof(StatusEffectStatPeriodicHandler))]
    [RequireComponent(typeof(StatusEffectVFXController))]
    public class StatusEffectController : CharacterConfiguredBehaviourBase<CharacterStatusEffectConfig>,
          ICharacterRefreshable,
          ICharacterDeathDisableable
    {
        // --- Data / Configs ---
        public CharacterStatusEffectGuardConfig GuardConfig => this.Config?.GuardConfig;

        // --- References ---
        [Header("References - Sub-Behaviours")]
        [SerializeField] private StatusEffectApplicationHandler _applicationHandler;
        [SerializeField] private StatusEffectLifetimeHandler    _lifetimeHandler;
        [SerializeField] private StatusEffectImmunityHandler    _immunityHandler;
        internal StatusEffectApplicationHandler ApplicationHandler  => _applicationHandler;
        internal StatusEffectLifetimeHandler LifetimeHandler        => _lifetimeHandler;
        internal StatusEffectImmunityHandler ImmunityHandler        => _immunityHandler;

        [SerializeField] private StatusEffectFlagHandler            _flagHandler;
        [SerializeField] private StatusEffectStatModifierHandler    _statModifierHandler;
        [SerializeField] private StatusEffectStatPeriodicHandler    _statPeriodicHandler;
        public StatusEffectFlagHandler FlagHandler                  => _flagHandler;
        public StatusEffectStatModifierHandler StatModifierHandler  => _statModifierHandler;
        public StatusEffectStatPeriodicHandler StatPeriodicHandler  => _statPeriodicHandler;

        [SerializeField] private StatusEffectVFXController _vfxController;
        internal StatusEffectVFXController VFXController => _vfxController;

        // --- Runtime ---
        //  1. Active Status Effects
        private readonly List<RuntimeStatusEffect> _runtimeStatusEffects = new();
        public IReadOnlyList<RuntimeStatusEffect> RuntimeStatusEffects => _runtimeStatusEffects;

        private uint _nextRuntimeID = 1;

        //  2. Gameplay State
        [Header("Runtime")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled => _isDeathDisabled;

        private bool _isReady;

        //  3. Runtime Mutation State
        [Flags] private enum RuntimeChange
        {
            None = 0,
            List = 1,
            Values = 2,
        }

        private RuntimeChange _pendingChanges;
        private int _mutationDepth;
        private bool _isCommitting;
        private bool _resetContributions;

        //  4. Receiving protection
        public bool IsStatusEffectReceivingProtected => this.CharacterRootController?.HasRebirthReceivingProtection == true;

        // --- Events ---
        public event Action OnRuntimeListChanged;
        public event Action OnRuntimeValuesChanged;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!_isReady) return;

            if (this.IsDeathDisabled) return;

            // Freeze existing status effect durations during the protected phase.
            if (this.IsStatusEffectReceivingProtected) return;

            this.BeginMutation();

            try
            {
                this.LifetimeHandler?.Tick(Time.deltaTime);
            }
            finally
            {
                this.EndMutation();
            }
        }

        // --- Public APIs ---
        //  0. Interface Implementations
        //      0.1. ICharacterRefreshable
        public int RefreshmentConfigurePriority => 20;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.BeginMutation();

            try
            {
                _isDeathDisabled = false;

                this.ClearRuntime();

                if (_isReady)
                {
                    this.ApplicationHandler?.ApplyInitialStatusEffects();
                }
            }
            finally
            {
                this.EndMutation();
            }
        }

        //      0.2. ICharacterDeathDisableable
        public int DeathDisablePriority => 50;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.BeginMutation();

            try
            {
                _isDeathDisabled = true;

                this.ClearRuntime();
            }
            finally
            {
                this.EndMutation();
            }
        }

        //  1. External Status Effect Application
        public uint ApplyStatusEffect(StatusEffectProfile profile, GameObject source, float potency = 1f)
        {
            return this.ApplyStatusEffectInternal(profile, source, potency, isInitialApplication: false);
        }

        public bool CanApply(StatusEffectProfile profile)
        {
            return this.CanApplyInternal(profile, isInitialApplication: false);
        }

        //  2. Status Effect Queries
        public bool HasStatusEffect(int statusEffectID)
        {
            return _runtimeStatusEffects.Exists
            (
                effect => 
                    effect != null && 
                    effect.IsActive && 
                    effect.Profile.Id == statusEffectID
            );
        }

        public bool HasFlag(StatusEffectFlagTarget flag)
        {
            return this.FlagHandler != null && this.FlagHandler.HasFlag(flag);
        }

        //  3. Status Effect Removal
        public bool RemoveStatusEffect(uint runtimeID)
        {
            if (runtimeID == 0) return false;

            return this.RemoveMatching
            (
                effect => 
                    effect != null && 
                    effect.RuntimeID == runtimeID
            );
        }
        public bool RemoveStatusEffectsByProfileID(int statusEffectID)
        {
            return this.RemoveMatching
            (
                effect => 
                    effect != null && 
                    effect.Profile != null && 
                    effect.Profile.Id == statusEffectID
            );
        }
        public bool RemoveStatusEffectsFromSource(GameObject source)
        {
            if (source == null) return false;

            return this.RemoveMatching
            (
                effect =>
                    effect != null &&
                    effect.Source == source
            );
        }

        //  4. Consumer Discovery
        public MonoBehaviour[] GetStatusEffectConsumerBehaviours()
        {
            Transform root = this.CharacterRootController != null
                ? this.CharacterRootController.transform
                : this.transform.root;

            return root.GetComponentsInChildren<MonoBehaviour>(true);
        }

        // --- Internal APIs ---
        //  1. Runtime Effect Search
        internal RuntimeStatusEffect FindActive(int profileID, GameObject source)
        {
            return _runtimeStatusEffects.Find
            (
                effect =>
                    effect != null &&
                    effect.IsActive &&
                    effect.Profile.Id == profileID &&
                    effect.Source == source
            );
        }

        //  2. Runtime Effect Creation
        internal RuntimeStatusEffect CreateRuntimeEffect(StatusEffectProfile profile, GameObject source, float potency)
        {
            // Runtime ID 0 is reserved. IDs are not reset on refreshment or death.

            while (_nextRuntimeID == 0 || _runtimeStatusEffects.Exists(effect => effect != null && effect.RuntimeID == _nextRuntimeID))
            {
                ++_nextRuntimeID;
            }

            RuntimeStatusEffect effect = new()
            {
                RuntimeID = _nextRuntimeID++,
                Profile = profile,
                Source = source,
                Potency = Mathf.Max(0f, potency),
                CurrentStacks = 1,
            };

            effect.ResetDuration();

            _runtimeStatusEffects.Add(effect);

            _pendingChanges |= RuntimeChange.List;

            return effect;
        }

        //  3. Runtime Effect Removal
        internal void RemoveRuntimeEffectAt(int index)
        {
            if (index < 0 || index >= this.RuntimeStatusEffects.Count) return;

            _runtimeStatusEffects.RemoveAt(index);

            _pendingChanges |= RuntimeChange.List;
        }

        //  4. Runtime Value Changes
        internal void MarkRuntimeValuesChanged()
        {
            _pendingChanges |= RuntimeChange.Values;
        }

        //  5. Initial Status Effect Application
        internal uint ApplyInitialStatusEffect(StatusEffectProfile profile, GameObject source, float potency = 1f)
        {
            return this.ApplyStatusEffectInternal(profile, source, potency, isInitialApplication: true);
        }

        // --- Helpers ---
        //  1. Runtime Effect Removal
        private bool RemoveMatching(Predicate<RuntimeStatusEffect> predicate)
        {
            bool removed = false;

            this.BeginMutation();

            try
            {
                for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; --i)
                {
                    if (!predicate(this.RuntimeStatusEffects[i])) continue;

                    this.RemoveRuntimeEffectAt(i);

                    removed = true;
                }
            }
            finally
            {
                this.EndMutation();
            }

            return removed;
        }

        private void ClearRuntime()
        {
            _runtimeStatusEffects.Clear();

            _resetContributions = true;

            // Reset and publish even if the list was already empty.
            _pendingChanges |= RuntimeChange.List;
        }

        //  2. Runtime Mutation Coordination
        private void BeginMutation()
        {
            ++_mutationDepth;
        }
        private void EndMutation()
        {
            --_mutationDepth;

            if (_mutationDepth == 0)
            {
                this.CommitRuntimeChanges();
            }
        }
        private void CommitRuntimeChanges()
        {
            if (!_isReady) return;
            if (_mutationDepth != 0) return;
            if (_isCommitting) return;

            _isCommitting = true;

            RuntimeChange notifications = RuntimeChange.None;

            try
            {
                while (_pendingChanges != RuntimeChange.None)
                {
                    notifications |= _pendingChanges;

                    _pendingChanges = RuntimeChange.None;

                    // Clear previous contributions during a full reset.
                    if (_resetContributions)
                    {
                        _resetContributions = false;

                        this.FlagHandler?.ClearAndApply();
                        this.StatModifierHandler?.ClearAndApply();
                        this.StatPeriodicHandler?.ClearAndApply();
                        this.VFXController?.Clear();

                        if (_pendingChanges != RuntimeChange.None) continue;
                    }

                    // Process all contributions. Restart if a consumer modifies the runtime state.

                    this.FlagHandler?.Recompute();

                    if (_pendingChanges != RuntimeChange.None) continue;

                    this.StatModifierHandler?.Recompute();

                    if (_pendingChanges != RuntimeChange.None) continue;

                    this.StatPeriodicHandler?.Recompute();

                    if (_pendingChanges != RuntimeChange.None) continue;

                    this.VFXController?.Synchronize();

                    if (_pendingChanges != RuntimeChange.None) continue;

                    // Notify external observers only after synchronization.
                    RuntimeChange completed = notifications;

                    notifications = RuntimeChange.None;

                    if ((completed & RuntimeChange.List) != 0)
                    {
                        this.OnRuntimeListChanged?.Invoke();
                    }

                    if (_pendingChanges != RuntimeChange.None)
                    {
                        notifications |= completed & RuntimeChange.Values;

                        continue;
                    }

                    if ((completed & RuntimeChange.Values) != 0)
                    {
                        this.OnRuntimeValuesChanged?.Invoke();
                    }
                }
            }
            finally
            {
                _isCommitting = false;
            }
        }

        //  3. Internal application
        private bool CanApplyInternal(StatusEffectProfile profile, bool isInitialApplication)
        {
            if (this.IsDeathDisabled) return false;

            if (profile == null) return false;

            // External applications are blocked while Rebirthing. Configured initial effects remain permitted during the internal refresh transaction.
            if (this.IsStatusEffectReceivingProtected && !isInitialApplication) return false;

            if (this.ImmunityHandler == null || !this.ImmunityHandler.IsBound) return false;

            return this.ImmunityHandler.CanApply(profile);
        }

        private uint ApplyStatusEffectInternal(StatusEffectProfile profile, GameObject source, float potency, bool isInitialApplication)
        {
            if (float.IsNaN(potency) || float.IsInfinity(potency)) return 0;

            if (this.ApplicationHandler == null || !this.ApplicationHandler.IsBound) return 0;

            if (!this.CanApplyInternal(profile, isInitialApplication)) return 0;

            RuntimeStatusEffect effect = null;

            this.BeginMutation();

            try
            {
                effect = this.ApplicationHandler.Apply(profile, source, potency);

                this.ImmunityHandler?.PurgeBlockedEffects();
            }
            finally
            {
                this.EndMutation();
            }

            if (effect == null) return 0;

            if (this.IsDeathDisabled) return 0;

            if (!effect.IsActive) return 0;

            if (!this.RuntimeStatusEffects.Contains(effect)) return 0;

            return effect.RuntimeID;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            // Also resolve the Config here to avoid relying exclusively on CharacterRootController's Awake execution order.
            this.CacheConfigIfNull(this.CharacterRootController?.Profile?.StatusEffectConfig);

            if (this.ApplicationHandler == null) _applicationHandler    = this.GetComponent<StatusEffectApplicationHandler>();
            if (this.LifetimeHandler    == null) _lifetimeHandler       = this.GetComponent<StatusEffectLifetimeHandler>();
            if (this.ImmunityHandler    == null) _immunityHandler       = this.GetComponent<StatusEffectImmunityHandler>();

            if (this.FlagHandler            == null) _flagHandler           = this.GetComponent<StatusEffectFlagHandler>();
            if (this.StatModifierHandler    == null) _statModifierHandler   = this.GetComponent<StatusEffectStatModifierHandler>();
            if (this.StatPeriodicHandler    == null) _statPeriodicHandler   = this.GetComponent<StatusEffectStatPeriodicHandler>();

            if (this.VFXController == null) _vfxController = this.GetComponent<StatusEffectVFXController>();
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.Config != null && this.GuardConfig == null)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(StatusEffectController)}] {nameof(CharacterStatusEffectGuardConfig)} is missing; default guards will be used.", this);
            }

            if (this.ApplicationHandler == null || this.LifetimeHandler == null || this.ImmunityHandler == null || this.FlagHandler == null || this.StatModifierHandler == null || this.StatPeriodicHandler == null || this.VFXController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(StatusEffectController)}] One or more Status Effect Sub-Behaviours are missing.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.ApplicationHandler?.Bind(this);
            this.LifetimeHandler?.Bind(this);
            this.ImmunityHandler?.Bind(this);

            this.FlagHandler?.Bind(this);
            this.StatModifierHandler?.Bind(this);
            this.StatPeriodicHandler?.Bind(this);

            this.VFXController?.Bind(this);
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.FlagHandler?.InitializeConsumers();
            this.StatModifierHandler?.InitializeConsumers();
            this.StatPeriodicHandler?.InitializeConsumers();

            this.VFXController?.InitializeVisualReferences();

            _isReady = true;

            this.BeginMutation();

            try
            {
                _pendingChanges |= RuntimeChange.List;

                if (!this.IsDeathDisabled)
                {
                    this.ApplicationHandler?.ApplyInitialStatusEffects();
                }
            }
            finally
            {
                this.EndMutation();
            }
        }
        protected override void CleanupStates()
        {
            _isReady = false;

            this.VFXController?.Clear();

            _runtimeStatusEffects.Clear();

            _pendingChanges = RuntimeChange.None;

            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            this.VFXController?.Unbind(this);

            this.StatPeriodicHandler?.Unbind(this);
            this.StatModifierHandler?.Unbind(this);
            this.FlagHandler?.Unbind(this);

            this.ImmunityHandler?.Unbind(this);
            this.LifetimeHandler?.Unbind(this);
            this.ApplicationHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}
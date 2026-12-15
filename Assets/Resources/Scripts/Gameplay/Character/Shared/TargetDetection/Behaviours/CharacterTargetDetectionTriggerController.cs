using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterTargetDetectionTriggerController : CharacterTargetDetectionSourceSubBehaviourBase
    {
        // --- References ---
        [Header("References - Collider (Runtime)")]
        [SerializeField] private Collider2D _triggerCollider;
        public Collider2D TriggerCollider => _triggerCollider;

        // --- Runtime ---
        //  1. Configuration
        [Header("Runtime - Configuration")]
        [SerializeField] private CharacterTargetDetectionRangeType _rangeType;
        public override CharacterTargetDetectionRangeType RangeType => _rangeType;

        private bool _isRangeInitialized;

        [SerializeField] private bool _isColliderConfigured;
        public bool IsColliderConfigured => _isColliderConfigured;

        public CharacterTargetDetectionTriggerConfig TriggerConfig => this.IsBound && _isRangeInitialized
            ? this.TargetDetectionHandler.GetTriggerConfig(this.RangeType)
            : null;

        //  2. Physical Detection
        private readonly List<Collider2D> _overlappingColliders = new();

        private readonly Dictionary<Collider2D, CharacterRootController> _registeredCharactersByCollider = new();

        public override bool IsDetectionActive => base.IsDetectionActive && _isRangeInitialized && this.IsColliderConfigured && this.TriggerCollider != null && this.TriggerCollider.enabled && this.TriggerCollider.isTrigger;

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            this.ClearDetectedCharacters();

            _registeredCharactersByCollider.Clear();

            this.RequestPhysicalResynchronization();
        }
        private void OnDisable()
        {
            this.ClearDetectedCharacters();

            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!this.IsDetectionActive) return;

            if (!this.TryGetCharacter(other, out CharacterRootController character)) return;

            _registeredCharactersByCollider[other] = character;

            this.RegisterCharacter(character);

            this.LogDebug($"Character entered detection trigger. Character: {this.GetObjectName(character)}, Range Type: {this.RangeType}.");
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!this.IsBound) return;

            if (other == null) return;
            if (!_registeredCharactersByCollider.TryGetValue(other, out CharacterRootController character)) return;

            _registeredCharactersByCollider.Remove(other);

            if (!_registeredCharactersByCollider.ContainsValue(character))
            {
                this.UnregisterCharacter(character);
            }

            this.LogDebug($"Character left detection trigger. Character: {this.GetObjectName(character)}, Range Type: {this.RangeType}.");
        }

        // --- Public APIs ---
        //  1. Character Detection
        public override void CollectDetectedCharacters(HashSet<CharacterRootController> characters)
        {
            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();

            if (characters == null) return;

            if (!this.IsDetectionActive) return;

            ContactFilter2D filter = ContactFilter2D.noFilter;

            filter.useTriggers = true;

            this.TriggerCollider.Overlap(filter, _overlappingColliders);

            foreach (Collider2D other in _overlappingColliders)
            {
                if (!this.TryGetCharacter(other, out CharacterRootController character)) continue;

                characters.Add(character);

                _registeredCharactersByCollider[other] = character;
            }
        }

        //  2. Refreshment
        public override void RefreshDetection()
        {
            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();

            base.RefreshDetection();
        }

        // --- Internal APIs ---
        //  1. Runtime Configuration
        internal void InitializeRangeType(CharacterTargetDetectionRangeType rangeType)
        {
            if (this.IsBound || _isRangeInitialized)
            {
                throw new System.InvalidOperationException("Detection RangeType can only be initialized once before binding.");
            }

            _rangeType = rangeType;

            _isRangeInitialized = true;
        }

        internal bool ConfigureFromBrain()
        {
            _isColliderConfigured = false;

            this.ClearDetectedCharacters();

            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();

            if (!this.IsBound || !_isRangeInitialized) return false;

            // Collider configuration must take place before activation.
            if (this.gameObject.activeSelf)
            {
                Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{this.GetType().Name}] Detection source must be inactive during configuration.", this);
                return false;
            }

            CharacterTargetDetectionTriggerConfig config = this.TriggerConfig;
            if (config == null || config.ColliderConfiguration == null)
            {
                Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{this.GetType().Name}] Missing Trigger Config for Range Type: {this.RangeType}.", this);
                return false;
            }

            _triggerCollider = config.ConfigureCollider(this.gameObject);

            if (this.TriggerCollider == null || this.TriggerCollider.gameObject != this.gameObject || !this.TriggerCollider.enabled || !this.TriggerCollider.isTrigger || !this.MatchesColliderType(config.ColliderConfiguration.ColliderType) || this.GetComponents<Collider2D>().Length != 1)
            {
                this.DisableExistingColliders();

                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Failed to configure Target Detection Collider. Range Type: {this.RangeType}.", this);
                return false;
            }

            _isColliderConfigured = true;

            this.RequestPhysicalResynchronization();

            this.LogDebug($"Detection Collider configured. Collider: {this.TriggerCollider.GetType().Name}, Range Type: {this.RangeType}.");
            return true;
        }

        //  2. Runtime Source Validation
        internal bool CanReuse(CharacterTargetDetectionTriggerConfig config)
        {
            if (!_isRangeInitialized) return false;

            if (!this.IsBound) return false;

            if (!this.IsColliderConfigured) return false;

            if (config == null || config.ColliderConfiguration == null) return false;
            if (config.RangeType != this.RangeType) return false;

            if (this.transform.childCount != 0) return false;
            if (this.transform.localPosition != Vector3.zero || this.transform.localRotation != Quaternion.identity || this.transform.localScale != Vector3.one) return false;

            if (this.gameObject.layer != this.TargetDetectionHandler.gameObject.layer) return false;

            Collider2D[] colliders = this.GetComponents<Collider2D>();
            if (colliders.Length != 1) return false;
            if (this.TriggerCollider == null || colliders[0] != this.TriggerCollider) return false;

            if (!this.MatchesColliderType(config.ColliderConfiguration.ColliderType)) return false;

            // Exactly three components: Transform + Trigger Controller + Collider2D.
            Component[] components = this.GetComponents<Component>();
            if (components.Length != 3) return false;

            foreach (Component component in components)
            {
                if (component == this.transform) continue;
                if (component == this) continue;
                if (component == this.TriggerCollider) continue;

                return false;
            }

            return true;
        }

        // --- Helpers ---
        //  1. Collider Management
        private bool MatchesColliderType(ColliderType colliderType)
        {
            return colliderType switch
            {
                ColliderType.Box        => this.TriggerCollider is BoxCollider2D,
                ColliderType.Circle     => this.TriggerCollider is CircleCollider2D,
                ColliderType.Capsule    => this.TriggerCollider is CapsuleCollider2D,
                ColliderType.Polygon    => this.TriggerCollider is PolygonCollider2D,

                _ => false
            };
        }
        private void DisableExistingColliders()
        {
            Collider2D[] colliders = this.GetComponents<Collider2D>();

            foreach (Collider2D collider in colliders)
            {
                collider.enabled = false;
            }
        }

        //  2. Character Identification
        private bool TryGetCharacter(Collider2D other, out CharacterRootController character)
        {
            character = null;

            if (other == null) return false;

            character = other.GetComponentInParent<CharacterRootController>();
            if (character == null) return false;
            if (character == this.CharacterRootController) return false;

            Collider2D identityCollider = character.DetectionIdentityCollider != null
                ? character.DetectionIdentityCollider
                : character.MainCollider2D;

            return other == identityCollider;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(CharacterTargetDetectionHandler brainBehaviour)
        {
            _isColliderConfigured = false;

            if (this.TriggerCollider != null)
            {
                this.TriggerCollider.enabled = false;
            }

            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();

            base.OnUnbinding(brainBehaviour);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.TriggerCollider == null || this.TriggerCollider.gameObject != this.gameObject) _triggerCollider = this.GetComponent<Collider2D>();
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            // The Composition Handler configures this source before activation.
            if (!_isRangeInitialized || !this.IsBound || !this.IsColliderConfigured)
            {
                _isColliderConfigured = false;

                this.DisableExistingColliders();
            }
        }
        protected override void CleanupStates()
        {
            _registeredCharactersByCollider.Clear();

            _overlappingColliders.Clear();

            base.CleanupStates();
        }
    }
}
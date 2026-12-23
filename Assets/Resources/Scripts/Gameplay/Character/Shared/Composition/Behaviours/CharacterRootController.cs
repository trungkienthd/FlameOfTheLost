using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterRootController : FOTLMonoBehaviour
    {
        // --- Data / Configs ---
        public abstract CharacterProfile Profile { get; }

        public int Id               => this.Profile != null ? this.Profile.Id           : 0;
        public string Key           => this.Profile != null ? this.Profile.Key          : string.Empty;
        public string DisplayName   => this.Profile != null ? this.Profile.DisplayName  : string.Empty;
        public Sprite Icon          => this.Profile != null ? this.Profile.Icon         : null;

        public CharacterType CharacterType          => this.Profile != null ? this.Profile.CharacterType    : CharacterType.Default;
        public virtual CharacterFaction Faction     => this.Profile != null ? this.Profile.Faction          : default;
        public CharacterTraversalType TraversalType => this.Profile != null ? this.Profile.TraversalType    : default;

        // --- References ---
        public GameObject CharacterRoot => this.gameObject;

        [Header("References - Body")]
        [SerializeField] private Rigidbody2D _rigidbody2D;
        [SerializeField] private Collider2D _mainCollider2D;
        public Rigidbody2D Rigidbody2D => _rigidbody2D;
        public Collider2D MainCollider2D => _mainCollider2D;

        [Header("References - Refreshment")]
        [SerializeField] private CharacterRefreshHandler _refreshHandler;
        public CharacterRefreshHandler RefreshHandler => _refreshHandler;

        [Header("References - Input")]
        [SerializeField] private CharacterInputHandler _inputHandler;
        public CharacterInputHandler InputHandler => _inputHandler;

        [Header("References - Movement")]
        [SerializeField] private CharacterMovementHandler _movementHandler;
        public CharacterMovementHandler MovementHandler => _movementHandler;

        [Header("References - Dodge")]
        [SerializeField] private CharacterDodgeController _dodgeController;
        public CharacterDodgeController DodgeController => _dodgeController;

        [Header("References - Terrain Contact")]
        [SerializeField] private CharacterTerrainContactHandler _terrainContactHandler;
        public CharacterTerrainContactHandler TerrainContactHandler => _terrainContactHandler;

        [Header("References - Visual")]
        [SerializeField] private CharacterVisualController _visualController;
        public CharacterVisualController VisualController => _visualController;

        [Header("References - Visual/VFX")]
        [SerializeField] private Transform _statusEffectVFXHolder;
        [SerializeField] private CharacterRewardVFXHandler _rewardVFXHandler;
        public Transform StatusEffectVFXHolder => _statusEffectVFXHolder;
        public CharacterRewardVFXHandler RewardVFXHandler => _rewardVFXHandler;

        [Header("References - Combat")]
        [SerializeField] private CharacterCombatController _combatController;
        public CharacterCombatController CombatController => _combatController;
        public CharacterCombatLoadoutController CombatLoadoutController => this.CombatController.CombatLoadoutController;
        public DamageReceivingHandler DamageReceivingHandler => this.CombatController.DamageReceivingHandler;

        // --- References - Resources ---
        [Header("References - Resources")]
        [SerializeField] private CharacterResourcesController _resourcesController;
        public CharacterResourcesController ResourcesController => _resourcesController;

        // --- References - Death ---
        [Header("References - Death")]
        [SerializeField] private CharacterDeathHandler _deathHandler;
        public CharacterDeathHandler DeathHandler => _deathHandler;

        [Header("References - Status Effects")]
        [SerializeField] private StatusEffectController _statusEffectController;
        public StatusEffectController StatusEffectController => _statusEffectController;
        public StatusEffectFlagHandler          StatusEffectFlagHandler         => this.StatusEffectController?.FlagHandler;
        public StatusEffectStatModifierHandler  StatusEffectStatModifierHandler => this.StatusEffectController?.StatModifierHandler;
        public StatusEffectStatPeriodicHandler  StatusEffectStatPeriodicHandler => this.StatusEffectController?.StatPeriodicHandler;

        [Header("References - Progression")]
        [SerializeField] private CharacterProgressionController _progressionController;
        [SerializeField] private CharacterProgressionUpgradeHandler _progressionUpgradeHandler;
        public CharacterProgressionController ProgressionController => _progressionController;
        public CharacterProgressionUpgradeHandler ProgressionUpgradeHandler => _progressionUpgradeHandler;

        [Header("References - Reward")]
        [SerializeField] private CharacterRewardWalletController _rewardWalletController;
        public CharacterRewardWalletController RewardWalletController => _rewardWalletController;

        [Header("References - Inventory")]
        [SerializeField] private InventoryController _inventoryController;
        public InventoryController InventoryController => _inventoryController;

        [Header("References - Target Detection")]
        [SerializeField] private CharacterTargetDetectionHandler _targetDetectionHandler;
        [SerializeField] private Collider2D _detectionIdentityCollider;
        public CharacterTargetDetectionHandler TargetDetectionHandler => _targetDetectionHandler;
        public Collider2D DetectionIdentityCollider => _detectionIdentityCollider;

        [Header("References - Rebirth")]
        [SerializeField] private CharacterRebirthController _rebirthController;
        public CharacterRebirthController RebirthController => _rebirthController;

        // --- Data / Configs ---
        public virtual CharacterTargetDetectionConfig ResolvedTargetDetectionConfig => this.Profile != null
            ? this.Profile.TargetDetectionConfig
            : null;

        // --- Runtime ---
        //  1. Character Life State
        public bool IsAlive                         => this.ResourcesController != null && this.ResourcesController.IsAlive;
        public bool IsPreRebirthing                 => this.ResourcesController != null && this.ResourcesController.IsPreRebirthing;
        public bool IsRebirthing                    => this.ResourcesController != null && this.ResourcesController.IsRebirthing;
        public bool IsInRebirthProcess              => this.ResourcesController != null && this.ResourcesController.IsInRebirthProcess;
        public bool IsDead                          => this.ResourcesController != null && this.ResourcesController.IsDead;
        public bool IsIncapacitated                 => this.ResourcesController != null && this.ResourcesController.IsIncapacitated;
        public bool HasRebirthReceivingProtection   => this.ResourcesController != null && this.ResourcesController.HasRebirthReceivingProtection;

        // --- Helpers ---
        protected virtual void CacheCharacterConfigs()
        {
            if (this.Profile == null) return;

            this.MovementHandler?.CacheConfigIfNull(this.Profile.MovementConfig);
            this.DodgeController?.CacheConfigIfNull(this.Profile.DodgeConfig);
            this.VisualController?.CacheConfigIfNull(this.Profile.DefaultVisualConfig);
            this.CombatController?.CacheConfigIfNull(this.Profile.CombatConfig);
            this.StatusEffectController?.CacheConfigIfNull(this.Profile.StatusEffectConfig);
            this.ProgressionController?.CacheConfigIfNull(this.Profile.ProgressionConfig);
            this.RebirthController?.CacheConfigIfNull(this.Profile.RebirthConfig);
            this.TargetDetectionHandler?.CacheConfigIfNull(this.ResolvedTargetDetectionConfig);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.Rigidbody2D    == null) _rigidbody2D       = this.GetComponent<Rigidbody2D>();
            if (this.MainCollider2D == null) _mainCollider2D    = this.GetComponent<Collider2D>();

            if (this.RefreshHandler == null) _refreshHandler = this.GetComponentInChildren<CharacterRefreshHandler>(true);

            if (this.InputHandler == null) _inputHandler = this.GetComponent<CharacterInputHandler>();

            if (this.MovementHandler == null) _movementHandler = this.GetComponent<CharacterMovementHandler>();

            if (this.DodgeController == null) _dodgeController = this.GetComponent<CharacterDodgeController>();

            if (this.TerrainContactHandler == null) _terrainContactHandler = this.GetComponent<CharacterTerrainContactHandler>();

            if (this.VisualController == null) _visualController = this.GetComponentInChildren<CharacterVisualController>(true);

            if (this.StatusEffectVFXHolder == null)
            {
                Transform visual = this.VisualController?.transform;
                if (visual != null) _statusEffectVFXHolder = visual.Find("StatusEffectVFXHolder");
            }
            if (this.RewardVFXHandler == null) _rewardVFXHandler = this.GetComponentInChildren<CharacterRewardVFXHandler>(true);

            if (this.CombatController == null) _combatController = this.GetComponentInChildren<CharacterCombatController>(true);

            if (this.ResourcesController == null) _resourcesController = this.GetComponentInChildren<CharacterResourcesController>(true);

            if (this.DeathHandler == null) _deathHandler = this.GetComponentInChildren<CharacterDeathHandler>(true);

            if (this.StatusEffectController == null) _statusEffectController  = this.GetComponentInChildren<StatusEffectController>(true);

            if (this.ProgressionController      == null) _progressionController     = this.GetComponentInChildren<CharacterProgressionController>(true);
            if (this.ProgressionUpgradeHandler  == null) _progressionUpgradeHandler = this.GetComponentInChildren<CharacterProgressionUpgradeHandler>(true);

            if (this.RewardWalletController == null) _rewardWalletController = this.GetComponentInChildren<CharacterRewardWalletController>(true);

            if (this.InventoryController == null) _inventoryController = this.GetComponentInChildren<InventoryController>(true);

            if (this.TargetDetectionHandler == null) _targetDetectionHandler = this.GetComponentInChildren<CharacterTargetDetectionHandler>(true);

            if (this.RebirthController == null) _rebirthController = this.GetComponentInChildren<CharacterRebirthController>(true);

            this.CacheCharacterConfigs();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.Profile == null) Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] No Character Profile assigned.", this);
            
            if (this.ResourcesController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Missing {nameof(CharacterResourcesController)}.", this);
            }

            if (this.TargetDetectionHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Missing {nameof(CharacterTargetDetectionHandler)}.", this);
            }
            else if (this.Profile != null && this.ResolvedTargetDetectionConfig == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No Target Detection Config could be resolved.", this);
            }

            if (this.RebirthController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Missing {nameof(CharacterRebirthController)}.", this);
            }
            else if (this.Profile != null && this.Profile.RebirthConfig == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No Rebirth Config assigned.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            // a. Refreshment
            this.RefreshHandler?.Bind(this);

            // b. Input
            this.InputHandler?.Bind(this);

            // c. Movement
            this.MovementHandler?.Bind(this);

            // d. Dodge
            this.DodgeController?.Bind(this);

            // e. Terrain Contact
            this.TerrainContactHandler?.Bind(this);

            // f. Visual
            this.VisualController?.Bind(this);
            this.RewardVFXHandler?.Bind(this);

            // g. Combat
            this.CombatController?.Bind(this);

            // h. Resources
            this.ResourcesController?.Bind(this);

            // i. Death
            this.DeathHandler?.Bind(this);

            // j. Status Effects
            this.StatusEffectController?.Bind(this);

            // k. Progression
            this.ProgressionController?.Bind(this);
            this.ProgressionUpgradeHandler?.Bind(this);

            // l. Reward
            this.RewardWalletController?.Bind(this);

            // m. Target Detection
            this.TargetDetectionHandler?.Bind(this);

            // n. Rebirth
            this.RebirthController?.Bind(this);
        }

        protected override void UnbindInternalReferences()
        {
            this.RebirthController?.Unbind(this);

            this.TargetDetectionHandler?.Unbind(this);

            this.RewardWalletController?.Unbind(this);

            this.ProgressionUpgradeHandler?.Unbind(this);
            this.ProgressionController?.Unbind(this);

            this.StatusEffectController?.Unbind(this);

            this.DeathHandler?.Unbind(this);

            this.ResourcesController?.Unbind(this);

            this.CombatController?.Unbind(this);

            this.RewardVFXHandler?.Unbind(this);
            this.VisualController?.Unbind(this);

            this.TerrainContactHandler?.Unbind(this);

            this.DodgeController?.Unbind(this);

            this.MovementHandler?.Unbind(this);

            this.InputHandler?.Unbind(this);

            this.RefreshHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}

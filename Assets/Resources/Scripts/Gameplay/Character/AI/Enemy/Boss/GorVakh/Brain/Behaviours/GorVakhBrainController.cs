using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(GorVakhCombatHandler))]
    [RequireComponent(typeof(GorVakhDodgeHandler))]
    public sealed class GorVakhBrainController : BossBrainController
    {
        // --- Data / Configs ---
        [Header("Brain Config")]
        [SerializeField] private GorVakhBrainConfig _config;
        public GorVakhBrainConfig Config => _config;

        // --- References ---
        //  1. Sub-Behaviours
        [Header("References (GorVakhBrainController) - Brain Sub-Behaviours")]
        [SerializeField] private GorVakhCombatHandler _combatHandler;
        [SerializeField] private GorVakhDodgeHandler _dodgeHandler;
        internal GorVakhCombatHandler CombatHandler => _combatHandler;
        internal GorVakhDodgeHandler DodgeHandler => _dodgeHandler;

        //  2. Character's system
        private CharacterCombatController CombatController => this.BossRootController?.CombatController;
        private CharacterDodgeController DodgeController => this.BossRootController?.DodgeController;
        private CharacterMovementHandler MovementHandler => this.BossRootController?.MovementHandler;

        // --- Runtime ---
        [Header("Runtime")]
        [SerializeField] private GorVakhAIState _currentAIState;
        public GorVakhAIState CurrentAIState
        {
            get => _currentAIState;
            private set => _currentAIState = value;
        }

        [SerializeField] private CharacterRootController _engagedTarget;
        public CharacterRootController EngagedTarget
        {
            get => _engagedTarget;
            private set => _engagedTarget = value;
        }

        [SerializeField] private float _nextDecisionTime;
        [SerializeField] private float _recoveryEndTime;

        private bool _isGameplayReady;

        public Vector2 CurrentPosition => this.BossRootController != null
            ? (Vector2)this.BossRootController.transform.position
            : (Vector2)this.transform.position;

        // --- Public / Internal APIs ---
        internal void SetAIState(GorVakhAIState state)
        {
            this.CurrentAIState = state;
        }

        public bool HasValidEngagedTarget()
        {
            return this.EngagedTarget != null && this.EngagedTarget.IsAlive && this.TargetDetectionHandler != null && this.TargetDetectionHandler.IsTargetDetected(this.EngagedTarget);
        }

        internal float GetTargetDistance()
        {
            if (!this.HasValidEngagedTarget())
            {
                return float.PositiveInfinity;
            }

            return Vector2.Distance(this.CurrentPosition, this.EngagedTarget.transform.position);
        }

        internal void StopMovement()
        {
            this.EnemyInputHandler?.ClearMoveInput();

            this.MovementHandler?.SetAIMovementSpeedMultiplier(1f);
        }

        internal void FaceEngagedTarget()
        {
            if (!this.HasValidEngagedTarget()) return;

            if (this.CombatController != null && this.CombatController.IsInAttackWindow) return;

            Vector2 direction = (Vector2)this.EngagedTarget.transform.position - this.CurrentPosition;

            if (direction.sqrMagnitude <= 0.0001f) return;

            this.VisualController?.ForceFacing(direction);
        }

        internal void BeginRecovery()
        {
            this.StopMovement();

            float duration = this.Config != null
                ? Random.Range(this.Config.MinimumRecoveryDuration, this.Config.MaximumRecoveryDuration)
                : 1.5f;

            _recoveryEndTime = Time.time + duration;

            this.CurrentAIState = GorVakhAIState.Recovering;
        }

        // --- Helpers ---
        //  1. Brain Tick
        protected override void TickBrain()
        {
            if (!_isGameplayReady) return;
            if (this.Config == null) return;

            if (this.EnemyInputHandler == null || this.CombatController == null || this.CombatHandler == null || this.DodgeHandler == null) return;

            // a. A committed combo owns offensive execution.
            if (this.CombatHandler.IsComboActive)
            {
                this.StopMovement();
                this.CombatHandler.TickActiveCombo();
                return;
            }

            // b. Do not issue new commands during a dodge.
            if (this.DodgeController != null && this.DodgeController.DodgeState != CharacterDodgeState.None)
            {
                this.StopMovement();
                this.CurrentAIState = GorVakhAIState.Dodging;
                return;
            }

            // c. Mandatory vulnerability following a combo.
            if (Time.time < _recoveryEndTime)
            {
                this.StopMovement();
                this.CurrentAIState = GorVakhAIState.Recovering;
                return;
            }

            // d. Hit-sequence restrictions.
            if (this.EnemyInputHandler.IsHitSequenceInputBlocked)
            {
                this.StopMovement();
                return;
            }

            // e. Prevent competing attacks.
            if (this.CombatController.IsInAttackWindow)
            {
                this.StopMovement();
                return;
            }

            // f. Resolve the current opponent.
            this.ResolveEngagedTarget();

            if (!this.HasValidEngagedTarget())
            {
                this.StopMovement();
                this.CurrentAIState = GorVakhAIState.Idle;
                return;
            }

            // g. Defensive decisions run every frame.
            if (this.DodgeHandler.TryReactToObservedAttacks()) return;

            // h. Prepare the weapon through existing Loadout APIs.
            if (!this.CombatHandler.EnsureWeaponEquipped())
            {
                this.StopMovement();
                this.CurrentAIState = GorVakhAIState.Alert;
                return;
            }

            // i. Rate-limit ordinary offensive decisions.
            if (Time.time >= _nextDecisionTime)
            {
                _nextDecisionTime = Time.time + this.Config.DecisionInterval;

                if (this.CombatHandler.TryBeginCombo()) return;
            }

            // j. Approach or maintain combat position.
            this.TickPositioning();
        }

        //  2. Target Selection
        private void ResolveEngagedTarget()
        {
            CharacterRootController candidate = this.TargetDetectionHandler?.FindNearestTarget(target => target != null && target.IsAlive);

            if (!this.HasValidEngagedTarget())
            {
                this.EngagedTarget = candidate;
                return;
            }

            if (candidate == null || candidate == this.EngagedTarget) return;

            float currentDistance = this.GetTargetDistance();

            float candidateDistance = Vector2.Distance(this.CurrentPosition, candidate.transform.position);

            // Prevent constantly switching between two opponents.
            if (candidateDistance + this.Config.TargetSwitchAdvantage < currentDistance)
            {
                this.EngagedTarget = candidate;
            }
        }

        //  3. Movement 
        private void TickPositioning()
        {
            if (!this.HasValidEngagedTarget()) return;

            this.FaceEngagedTarget();

            Vector2 direction = (Vector2)this.EngagedTarget.transform.position - this.CurrentPosition;

            if (direction.magnitude <= this.Config.PreferredCombatDistance)
            {
                this.StopMovement();

                this.CurrentAIState = GorVakhAIState.Positioning;

                return;
            }

            this.MovementHandler?.SetAIMovementSpeedMultiplier(this.Config.ChaseSpeedMultiplier);

            this.EnemyInputHandler?.SetMoveInput(direction.normalized);

            this.CurrentAIState = GorVakhAIState.Chasing;
        }

        //  4. Runtime Reset
        private void ResetBrainRuntime()
        {
            this.StopMovement();

            this.EngagedTarget = null;

            _nextDecisionTime = 0f;
            _recoveryEndTime = 0f;

            this.CombatHandler?.ResetCombatRuntime();
            this.DodgeHandler?.ResetDodgeRuntime();

            this.CurrentAIState = GorVakhAIState.Idle;
        }

        //  5. Character Lifecycle Hooks
        protected override void OnBrainRefreshed(CharacterRefreshContext context)
        {
            base.OnBrainRefreshed(context);

            this.ResetBrainRuntime();
        }
        protected override void OnBrainDeathDisabled(CharacterDeathContext context)
        {
            base.OnBrainDeathDisabled(context);

            this.ResetBrainRuntime();

            this.CurrentAIState = GorVakhAIState.Dead;
        }
        protected override void OnBrainIncapacitated(CharacterIncapacitationContext context)
        {
            base.OnBrainIncapacitated(context);

            this.StopMovement();

            this.CombatHandler?.CancelCombo();
            this.DodgeHandler?.CancelPendingPredictions();

            this.CurrentAIState = GorVakhAIState.Incapacitated;
        }

        protected override void OnBrainRecoveredFromIncapacitation(CharacterIncapacitationContext context)
        {
            base.OnBrainRecoveredFromIncapacitation(context);

            this.BeginRecovery();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.CombatHandler  == null) _combatHandler = this.GetComponent<GorVakhCombatHandler>();
            if (this.DodgeHandler   == null) _dodgeHandler  = this.GetComponent<GorVakhDodgeHandler>();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.Config == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing {nameof(GorVakhBrainConfig)}.", this);
            }

            if (this.CombatHandler == null || this.DodgeHandler == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing Brain sub-behaviours.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.CombatHandler?.Bind(this);
            this.DodgeHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetBrainRuntime();
        }
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            _isGameplayReady = true;
        }
        protected override void CleanupStates()
        {
            _isGameplayReady = false;

            this.ResetBrainRuntime();

            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            this.CombatHandler?.Unbind(this);
            this.DodgeHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}
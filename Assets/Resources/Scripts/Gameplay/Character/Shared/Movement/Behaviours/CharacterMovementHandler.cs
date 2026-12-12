using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CharacterMovementHandler : CharacterConfiguredBehaviourBase<CharacterMovementConfig>, 
        IStatusEffectFlagConsumer, 
        IStatusEffectStatModifierMultiplierConsumer,
        ICharacterRefreshable,
        ICharacterDeathDisableable,
        ICharacterIncapacitationHandler
    {
        // --- References ---
        public Rigidbody2D Rigidbody2D => this.CharacterRootController.Rigidbody2D;
        public CharacterVisualController VisualController => this.CharacterRootController != null
            ? this.CharacterRootController.VisualController
            : null; 
        private CharacterDodgeController DodgeController => this.CharacterRootController != null
            ? this.CharacterRootController.DodgeController
            : null;

        // --- Data / Config ---
        public CharacterMovementConfig MovementConfig => this.Config;
        private float MovementSpeed => this.MovementConfig.MovementSpeed;
        private float Accel => this.MovementConfig.Accel;
        private float Decel => this.MovementConfig.Decel;

        // --- Runtime ---
        //  0. Death Disable State (Runtime)
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        //  1. Life State Restriction
        public bool IsMovementIncapacitated => this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated;

        //  2. Status Effects states
        //      2.1. Status Effects Flags
        [Header("Runtime - Status Effects Flags")]
        [SerializeField] private bool _cannotMove = false;
        [SerializeField] private bool _ignoreMovementLock = false;
        private bool CannotMove
        {
            get => _cannotMove;
            set => _cannotMove = value;
        }
        private bool IgnoreMovementLock
        {
            get => _ignoreMovementLock;
            set => _ignoreMovementLock = value;
        }
        public bool MovementBlocked => this.IsDeathDisabled || this.IsMovementIncapacitated || (this.CannotMove && !this.IgnoreMovementLock);

        //      2.2. Status Effects Stat Modifiers
        [Header("Runtime - Status Effects Stat Modifier")]
        [SerializeField] private float _movementSpeedScale = 1f; // 1 = no change
        public float MovementSpeedScale
        {
            get => _movementSpeedScale;
            private set => _movementSpeedScale = Mathf.Max(0f, value);
        }

        //  3. Internal Movement State
        private Vector2 _raw;
        private Vector2 _desired;
        private Vector2 _vel;
        public Vector2 RawMovementInput
        {
            get => _raw;
            set => _raw = value;
        }
        private Vector2 DesiredMovement
        {
            get => _desired;
            set => _desired = value;
        }
        private Vector2 Velocity
        {
            get => _vel;
            set => _vel = value;
        }

        //  4. Optional AI Movement Speed Scale
        [Header("Runtime - AI Movement")]
        [SerializeField, Min(0f)] private float _aiMovementSpeedMultiplier = 1f;
        public float AIMovementSpeedMultiplier => _aiMovementSpeedMultiplier;

        // --- Unity Callbacks --- 
        private void FixedUpdate()
        {
            // a. Permanent Death.
            // Preserve the existing death physics behaviour.
            if (this.IsDeathDisabled)
            {
                this.VisualController?.FeedMovement(Vector2.zero);
                return;
            }

            // b. Temporary incapacitation.
            // Unlike ordinary movement restrictions, this requires an immediate and continuous physical stop.
            if (this.IsMovementIncapacitated)
            {
                this.ClearMovementRuntime(resetAIMovementMultiplier: false, stopRigidbody: true);

                this.VisualController?.FeedMovement(Vector2.zero);

                return;
            }

            // c. Movement–Dodge interaction safe-guard. Active Dodge temporarily owns physical movement.
            if (this.DodgeController != null && this.DodgeController.IsDodging)
            {
                this.VisualController?.FeedMovement(Vector2.zero);

                return;
            }

            // d. Required references.
            if (this.Rigidbody2D == null) return;
            if (this.MovementConfig == null) return;

            // e. Calculate movement speed.
            float finalMovementSpeed = this.MovementBlocked
                ? 0f
                : this.MovementSpeed * this.MovementSpeedScale * this.AIMovementSpeedMultiplier;

            this.DesiredMovement = Vector2.ClampMagnitude(this.RawMovementInput, 1f) * finalMovementSpeed;

            // f. Read current physical velocity.
            this.Velocity = this.Rigidbody2D.linearVelocity;

            Vector2 vel = this.Velocity;

            // g. Acceleration / Deceleration.
            if (this.MovementBlocked)
            {
                vel.x = Mathf.MoveTowards(vel.x, 0f, this.Decel * Time.fixedDeltaTime);
                vel.y = Mathf.MoveTowards(vel.y, 0f, this.Decel * Time.fixedDeltaTime);
            }
            else
            {
                float xRate = Mathf.Abs(this.DesiredMovement.x) > 0.01f
                    ? this.Accel
                    : this.Decel;

                float yRate = Mathf.Abs(this.DesiredMovement.y) > 0.01f
                    ? this.Accel
                    : this.Decel;

                vel.x = Mathf.MoveTowards(this.Velocity.x, this.DesiredMovement.x, xRate * Time.fixedDeltaTime);
                vel.y = Mathf.MoveTowards(this.Velocity.y, this.DesiredMovement.y, yRate * Time.fixedDeltaTime);
            }

            // h. Apply movement.
            this.Velocity = vel;

            this.Rigidbody2D.linearVelocity = this.Velocity;

            // i. Feed visual movement.
            this.VisualController?.FeedMovement(this.RawMovementInput);
        }

        // --- Public APIs ---
        //  0. Interface Implementation
        //      0.1. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 30;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.RawMovementInput = Vector2.zero;
            this.DesiredMovement = Vector2.zero;
            this.Velocity = Vector2.zero;

            this.SetAIMovementSpeedMultiplier(1f);

            if (this.Rigidbody2D != null)
            {
                this.Rigidbody2D.linearVelocity = Vector2.zero;
                this.Rigidbody2D.angularVelocity = 0f;
            }

            this.VisualController?.FeedMovement(Vector2.zero);
        }

        //      0.2. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 20;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.RawMovementInput = Vector2.zero;
            this.DesiredMovement = Vector2.zero;
            // this.Velocity = Vector2.zero;

            this.SetAIMovementSpeedMultiplier(1f);

            if (this.Rigidbody2D != null)
            {
                // this.Rigidbody2D.linearVelocity = Vector2.zero;
                // this.Rigidbody2D.angularVelocity = 0f;
            }

            this.VisualController?.FeedMovement(Vector2.zero);
        }

        //      0.3. ICharacterIncapacitationHandler implementation
        public int IncapacitationPriority => 60;
        public void SuspendForIncapacitation(CharacterIncapacitationContext context)
        {
            if (context.Character != this.CharacterRootController) return;

            if (this.IsDeathDisabled) return;
            if (!this.IsMovementIncapacitated) return;

            this.ClearMovementRuntime(resetAIMovementMultiplier: true, stopRigidbody: true);

            this.VisualController?.FeedMovement(Vector2.zero);
        }
        public void ResumeAfterIncapacitation(CharacterIncapacitationContext context)
        {
            if (context.Character != this.CharacterRootController) return;

            if (this.IsDeathDisabled || this.IsMovementIncapacitated) return;

            // Never resume an obsolete movement request.
            this.ClearMovementRuntime(resetAIMovementMultiplier: true, stopRigidbody: true);

            this.VisualController?.FeedMovement(Vector2.zero);
        }

        //      0.4. Status Effect-related interface implementation
        //          0.4.1. Status Effect Flag consumption
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            switch (flagType)
            {
                case StatusEffectFlagTarget.CannotMove:
                    this.CannotMove = value;
                    return;
                case StatusEffectFlagTarget.IgnoreMovementLock:
                    this.IgnoreMovementLock = value;
                    return;
                default:
                    // Do nothing for other flags
                    return;
            }
        }

        //          0.4.2. Status Effect Stat Modifier consumption
        public void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            if (target != StatusEffectStatModifierTarget.MovementSpeedScale) return;

            // Do NOT clamp to config here; ModifierHandler should do global clamps.
            this.MovementSpeedScale = multiplier;
        }

        //  1. AI Movement Speed Scale Setter
        public void SetAIMovementSpeedMultiplier(float multiplier)
        {
            _aiMovementSpeedMultiplier = Mathf.Max(0f, multiplier);
        }

        // --- Helpers ---
        // 1. Clear transient movement runtime
        private void ClearMovementRuntime(bool resetAIMovementMultiplier, bool stopRigidbody)
        {
            this.RawMovementInput = Vector2.zero;
            this.DesiredMovement = Vector2.zero;
            this.Velocity = Vector2.zero;

            if (resetAIMovementMultiplier)
            {
                _aiMovementSpeedMultiplier = 1f;
            }

            if (stopRigidbody && this.Rigidbody2D != null)
            {
                this.Rigidbody2D.linearVelocity = Vector2.zero;
                this.Rigidbody2D.angularVelocity = 0f;
            }
        }
    }
}

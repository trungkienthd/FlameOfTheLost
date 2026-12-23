using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterVisualRebirthAnimationHandler : CharacterVisualSubBehaviourBase
    {
        // --- Data / Configs ---
        [Header("Placeholder Animation Data")]
        [SerializeField] private CharacterRebirthAnimationProfile _placeholderProfile;
        private CharacterRebirthAnimationProfile PlaceholderProfile => _placeholderProfile;
        private CharacterRebirthAnimationProfile ActiveProfile => this.VisualConfig?.RebirthAnimationProfile;

        // --- References ---
        private Animator Animator => this.VisualController?.Animator;
        private CharacterRebirthController RebirthController => this.CharacterRootController?.RebirthController;

        // --- Runtime ---
        [Header("Runtime - Rebirth Presentation")]
        [SerializeField] private CharacterRebirthPhase _presentationPhase;
        public CharacterRebirthPhase PresentationPhase
        {
            get => _presentationPhase;
            private set => _presentationPhase = value;
        }

        public bool IsRebirthPresentationActive => this.PresentationPhase != CharacterRebirthPhase.None;

        private bool _hasWarnedInvalidProfile;
        private bool _hasWarnedMissingParameters;

        // --- Statics ---
        private static readonly CharacterFacingStatus[] Facings =
        {
            CharacterFacingStatus.Down,
            CharacterFacingStatus.Side,
            CharacterFacingStatus.Up
        };

        private static readonly CharacterRebirthPhase[] Phases =
        {
            CharacterRebirthPhase.PreRebirth,
            CharacterRebirthPhase.Rebirth
        };

        // --- Public APIs ---
        //  1. Animation Overrides
        public void ApplyOverridesTo(AnimatorOverrideController overrideController)
        {
            if (!this.EnsureBound()) return;

            if (overrideController == null) return;

            if (this.PlaceholderProfile == null) return;

            List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new(overrideController.overridesCount);

            overrideController.GetOverrides(overrides);

            bool changed = false;

            foreach (CharacterRebirthPhase phase in Phases)
            {
                foreach (CharacterFacingStatus facing in Facings)
                {
                    AnimationClip placeholderClip = this.PlaceholderProfile.GetClip(phase, facing);

                    if (placeholderClip == null) continue;

                    AnimationClip targetClip = this.ActiveProfile != null
                        ? this.ActiveProfile.GetClip(phase, facing)
                        : null;

                    // Missing character-specific clips restore the corresponding generic placeholder.
                    AnimationClip resolvedClip = targetClip != null
                        ? targetClip
                        : placeholderClip;

                    for (int i = 0; i < overrides.Count; i++)
                    {
                        if (overrides[i].Key != placeholderClip) continue;

                        if (overrides[i].Value != resolvedClip)
                        {
                            overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(placeholderClip, resolvedClip);

                            changed = true;
                        }

                        break;
                    }
                }
            }

            if (changed)
            {
                overrideController.ApplyOverrides(overrides);
            }
        }

        //  2. Begin Presentation
        public bool BeginRebirthPresentation()
        {
            if (!this.EnsureBound()) return false;

            if (!this.IsInRebirthProcess) return false;

            if (this.RebirthController == null) return false;

            return this.SynchronizePresentation();
        }

        //  3. Update Presentation
        public void UpdateRebirthPresentation()
        {
            if (!this.IsBound) return;

            if (!this.IsInRebirthProcess || this.RebirthController == null)
            {
                if (this.IsRebirthPresentationActive)
                {
                    this.EndRebirthPresentation();
                }

                return;
            }

            this.SynchronizePresentation();
        }

        //  4. End Presentation
        public void EndRebirthPresentation()
        {
            this.PresentationPhase = CharacterRebirthPhase.None;

            Animator animator = this.Animator;
            if (animator == null) return;

            if (this.HasAnimatorParameter(CharacterVisualController.RebirthEnterID, AnimatorControllerParameterType.Trigger))
            {
                animator.ResetTrigger(CharacterVisualController.RebirthEnterID);
            }

            if (this.HasAnimatorParameter(CharacterVisualController.RebirthPhaseID, AnimatorControllerParameterType.Int))
            {
                animator.SetInteger(CharacterVisualController.RebirthPhaseID, (int)CharacterRebirthPhase.None);
            }

            if (this.HasAnimatorParameter(CharacterVisualController.RebirthProgressID, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(CharacterVisualController.RebirthProgressID, 0f);
            }
        }

        // 5. Character Refresh
        public void ResetPresentationState()
        {
            this.EndRebirthPresentation();
        }

        // --- Helpers ---
        // 1. Synchronize Gameplay and Presentation
        private bool SynchronizePresentation()
        {
            Animator animator = this.Animator;

            if (animator == null || !animator.isActiveAndEnabled || this.RebirthController == null)
            {
                this.PresentationPhase = CharacterRebirthPhase.None;

                return false;
            }

            CharacterRebirthPhase actualPhase = this.RebirthController.RebirthPhase;
            if (actualPhase == CharacterRebirthPhase.None)
            {
                this.EndRebirthPresentation();
                return false;
            }

            if (!this.HasRequiredAnimatorParameters())
            {
                if (!_hasWarnedMissingParameters)
                {
                    _hasWarnedMissingParameters = true;

                    Debug.LogWarning($"[{this.name}.{this.GetType().Name}] Required Rebirth Animator parameters are missing.", this);
                }

                this.EndRebirthPresentation();

                return false;
            }

            _hasWarnedMissingParameters = false;

            this.ValidateActiveAnimationProfile();

            bool enteringRebirthProcess = this.PresentationPhase == CharacterRebirthPhase.None;

            float progress = Mathf.Clamp01(this.RebirthController.PhaseProgress);

            // Update the selected phase and its motion time.
            animator.SetFloat(CharacterVisualController.RebirthProgressID, progress);

            animator.SetInteger(CharacterVisualController.RebirthPhaseID, (int)actualPhase);

            this.PresentationPhase = actualPhase;

            // Trigger entry only once. Subsequent phase changes are handled entirely within the Rebirth SSM.
            if (enteringRebirthProcess)
            {
                animator.ResetTrigger(CharacterVisualController.RebirthEnterID);
                animator.SetTrigger(CharacterVisualController.RebirthEnterID);
            }

            return true;
        }

        // 2. Profile Validation
        private void ValidateActiveAnimationProfile()
        {
            if (this.ActiveProfile != null && this.ActiveProfile.IsValid)
            {
                _hasWarnedInvalidProfile = false;
                return;
            }

            if (_hasWarnedInvalidProfile) return;

            _hasWarnedInvalidProfile = true;

            Debug.LogWarning($"[{this.name}.{this.GetType().Name}] Rebirth Animation Profile is incomplete. Generic placeholders will be used where available.", this);
        }

        // 3. Animator Parameter Validation
        private bool HasRequiredAnimatorParameters()
        {
            return this.HasAnimatorParameter(CharacterVisualController.RebirthEnterID, AnimatorControllerParameterType.Trigger) &&
                   this.HasAnimatorParameter(CharacterVisualController.RebirthPhaseID, AnimatorControllerParameterType.Int) &&
                   this.HasAnimatorParameter(CharacterVisualController.RebirthProgressID, AnimatorControllerParameterType.Float);
        }

        private bool HasAnimatorParameter(int parameterHash, AnimatorControllerParameterType parameterType)
        {
            if (this.Animator == null) return false;

            foreach (AnimatorControllerParameter parameter in this.Animator.parameters)
            {
                if (parameter.nameHash == parameterHash && parameter.type == parameterType) return true;
            }

            return false;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(CharacterVisualController visualController)
        {
            this.ResetPresentationState();

            _hasWarnedInvalidProfile = false;
            _hasWarnedMissingParameters = false;

            base.OnUnbinding(visualController);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.PlaceholderProfile == null)
            {
                _placeholderProfile = UnityEngine.Resources.Load<CharacterRebirthAnimationProfile>("Data/Character/Shared/Animation/Rebirth/Generic/AniRbt_Generic");
            }
        }
    }
}
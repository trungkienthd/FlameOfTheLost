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

        private CharacterRebirthAnimationProfile ActiveProfile => this.VisualConfig != null
            ? this.VisualConfig.RebirthAnimationProfile
            : null;

        // --- References ---
        private Animator Animator => this.VisualController != null
            ? this.VisualController.Animator
            : null;

        private CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        private CharacterAIRebirthController RebirthController => this.CharacterAIRootController != null
            ? this.CharacterAIRootController.RebirthController
            : null;

        // --- Runtime ---
        [Header("Runtime - Rebirth Presentation")]
        [SerializeField] private bool _isRebirthPresentationActive;
        public bool IsRebirthPresentationActive
        {
            get => _isRebirthPresentationActive;
            private set => _isRebirthPresentationActive = value;
        }

        // --- Public APIs ---
        // 1. Animation override
        public void ApplyOverridesTo(AnimatorOverrideController overrideController)
        {
            if (!this.EnsureBound()) return;
            if (overrideController == null) return;
            if (this.PlaceholderProfile == null) return;
            if (!this.PlaceholderProfile.IsValid) return;

            CharacterFacingAnimationClipSetEntry placeholderSet = this.PlaceholderProfile.RebirthAnimationClipSet;

            CharacterFacingStatus[] facings =
            {
                CharacterFacingStatus.Down,
                CharacterFacingStatus.Side,
                CharacterFacingStatus.Up
            };

            foreach (CharacterFacingStatus facing in facings)
            {
                AnimationClip placeholderClip = placeholderSet.GetClip(facing);

                if (placeholderClip == null) continue;

                // The placeholder must belong to the base Animator Controller.
                if (!ContainsOriginalClip(overrideController, placeholderClip)) continue;

                AnimationClip targetClip = this.ActiveProfile != null
                    ? this.ActiveProfile.GetRebirthClip(facing)
                    : null;

                // Clear previously applied overrides when the new Visual Config has no valid clip.
                overrideController[placeholderClip] = targetClip != null
                    ? targetClip
                    : placeholderClip;
            }
        }

        // 2. Begin presentation
        public bool BeginRebirthPresentation()
        {
            if (!this.EnsureBound()) return false;

            if (!this.IsRebirthing) return false;

            if (this.RebirthController == null) return false;

            if (this.Animator == null) return false;

            if (this.ActiveProfile == null || !this.ActiveProfile.IsValid)
            {
                Debug.LogWarning($"[{this.VisualController.CharacterName}.{this.GetType().Name}] No valid Rebirth Animation Profile assigned.", this);
                return false;
            }

            if (!this.HasRequiredAnimatorParameters())
            {
                Debug.LogWarning($"[{this.name}.{this.GetType().Name}] Required Rebirth Animator parameters are missing.", this);
                return false;
            }

            this.IsRebirthPresentationActive = true;

            this.Animator.SetFloat(CharacterVisualController.RebirthProgressID, Mathf.Clamp01(this.RebirthController.RebirthProgress));

            this.Animator.SetBool(CharacterVisualController.RebirthingID, true);

            return true;
        }

        // 3. Update presentation
        public void UpdateRebirthPresentation()
        {
            if (!this.IsRebirthing || this.RebirthController == null)
            {
                if (this.IsRebirthPresentationActive)
                {
                    this.EndRebirthPresentation();
                }

                return;
            }

            if (!this.IsRebirthPresentationActive)
            {
                this.BeginRebirthPresentation();
                return;
            }

            if (this.Animator == null) return;

            if (!this.HasRequiredAnimatorParameters())
            {
                this.IsRebirthPresentationActive = false;
                return;
            }

            float progress = Mathf.Clamp01(this.RebirthController.RebirthProgress);

            this.Animator.SetFloat(CharacterVisualController.RebirthProgressID, progress);
        }

        // 4. End presentation
        public void EndRebirthPresentation()
        {
            this.IsRebirthPresentationActive = false;

            if (this.Animator == null) return;

            if (this.HasAnimatorParameter(CharacterVisualController.RebirthingID, AnimatorControllerParameterType.Bool))
            {
                this.Animator.SetBool(CharacterVisualController.RebirthingID, false);
            }

            if (this.HasAnimatorParameter(CharacterVisualController.RebirthProgressID, AnimatorControllerParameterType.Float))
            {
                this.Animator.SetFloat(CharacterVisualController.RebirthProgressID, 0f);
            }
        }

        // 5. Character Refresh
        public void ResetPresentationState()
        {
            this.EndRebirthPresentation();
        }

        // --- Helpers ---
        private bool HasRequiredAnimatorParameters()
        {
            return this.HasAnimatorParameter(CharacterVisualController.RebirthingID,        AnimatorControllerParameterType.Bool) &&
                   this.HasAnimatorParameter(CharacterVisualController.RebirthProgressID,   AnimatorControllerParameterType.Float);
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

        private static bool ContainsOriginalClip(AnimatorOverrideController overrideController, AnimationClip originalClip)
        {
            if (overrideController == null || originalClip == null) return false;

            var overrides = new System.Collections.Generic.List<KeyValuePair<AnimationClip, AnimationClip>> (overrideController.overridesCount);

            overrideController.GetOverrides(overrides);

            foreach (var entry in overrides)
            {
                if (entry.Key == originalClip) return true;
            }

            return false;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(CharacterVisualController visualController)
        {
            this.ResetPresentationState();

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
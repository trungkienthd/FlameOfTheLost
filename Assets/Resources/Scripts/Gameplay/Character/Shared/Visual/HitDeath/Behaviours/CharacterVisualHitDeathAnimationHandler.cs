using System;
using System.Collections;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterVisualHitDeathAnimationHandler : CharacterVisualSubBehaviourBase
    {
        // --- References ---
        private CharacterInputHandler InputHandler => this.VisualController != null
            ? this.VisualController.GetCharacter().InputHandler
            : null;

        // --- Data / Configs ---
        [Header("Placeholder Animation Data")] [SerializeField] private CharacterHitDeathAnimationProfile _placeholderProfile;
        private CharacterHitDeathAnimationProfile PlaceholderProfile => _placeholderProfile;

        private CharacterHitDeathAnimationProfile ActiveProfile => this.VisualConfig != null
            ? this.VisualConfig.HitDeathAnimationProfile
            : null;

        private float HitCompletionFallbackDelay => this.VisualConfig != null
            ? this.VisualConfig.HitCompletionFallbackDelay
            : 0.3f;

        private float HitCompletionPadding => this.VisualConfig != null
            ? this.VisualConfig.HitCompletionPadding
            : 0.03f;

        private float HitToDeathAnimationDelay => this.VisualConfig != null
            ? this.VisualConfig.HitToDeathAnimationDelay
            : 0.15f;

        private float DeathCompletionFallbackDelay => this.VisualConfig != null
            ? this.VisualConfig.DeathCompletionFallbackDelay
            : 1.0f;

        private float DeathCompletionPadding => this.VisualConfig != null
            ? this.VisualConfig.DeathCompletionPadding
            : 0.03f;

        // --- Runtime ---
        //  1. Coroutine
        private Coroutine _hitDeathSequenceCoroutine;

        // 1.1. Sequence runtime
        private int _sequenceVersion;

        private bool _isDeathSequenceActive;
        public bool IsDeathSequenceActive => _isDeathSequenceActive;

        //  2. Input Block state
        private bool _isBlockingInputForCurrentSequence;
        private bool IsBlockingInputForCurrentSequence
        {
            get => _isBlockingInputForCurrentSequence;
            set => _isBlockingInputForCurrentSequence = value;
        }

        //  3. Event-related state
        private bool _hasNotifiedDeathAnimationFinished = false;
        private bool HasNotifiedDeathAnimationFinished
        {
            get => _hasNotifiedDeathAnimationFinished;
            set => _hasNotifiedDeathAnimationFinished = value;
        }

        // --- Events ---
        public event Action OnDeathAnimationFinished;

        // --- Public APIs ---
        public void ApplyOverridesTo(AnimatorOverrideController overrideController)
        {
            if (!this.EnsureBound()) return;
            if (overrideController == null) return;
            if (this.PlaceholderProfile == null) return;
            if (this.ActiveProfile == null) return;

            CharacterAnimationOverrideUtility.ApplyFacingClipSetOverride
            (
                overrideController: overrideController,
                placeholderSet: this.PlaceholderProfile.HitAnimationClipSet,
                targetSet: this.ActiveProfile.HitAnimationClipSet
            );

            CharacterAnimationOverrideUtility.ApplyFacingClipSetOverride
            (
                overrideController: overrideController,
                placeholderSet: this.PlaceholderProfile.DeathAnimationClipSet,
                targetSet: this.ActiveProfile.DeathAnimationClipSet
            );
        }

        public void PlayHitSequence(bool shouldPlayDeathAfterHit)
        {
            if (!this.EnsureBound()) return;

            if (!this.CanPlaySequence(shouldPlayDeathAfterHit)) return;

            // Do not restart an already active permanent Death sequence.
            if (this.IsDeathSequenceActive) return;

            if (shouldPlayDeathAfterHit && this.HasNotifiedDeathAnimationFinished) return;

            if (shouldPlayDeathAfterHit)
            {
                this.VisualController.PreparePermanentDeathPresentation();
            }

            this.RestartSequence(shouldPlayDeathAfterHit);
        }

        public void PlaySelfCostSequence(bool shouldPlayDeathAfterSelfCost)
        {
            // Self-cost currently reuses Hit presentation.
            this.PlayHitSequence(shouldPlayDeathAfterSelfCost);
        }

        public void TriggerHit()
        {
            this.TryTriggerHit(allowPermanentDeath: false);
        }

        public void TriggerDeath()
        {
            if (!this.EnsureBound()) return;

            if (!this.IsPermanentlyDead) return;

            if (this.HasNotifiedDeathAnimationFinished) return;

            if (this.VisualController.Animator == null) return;

            this.VisualController.PreparePermanentDeathPresentation();

            Animator animator = this.VisualController.Animator;

            animator.ResetTrigger(CharacterVisualController.AttackID);
            animator.ResetTrigger(CharacterVisualController.HitID);
            animator.ResetTrigger(CharacterVisualController.DodgeID);

            animator.ResetTrigger(CharacterVisualController.DieID);

            animator.SetFloat(CharacterVisualController.SpeedID, 0f);
            animator.SetBool(CharacterVisualController.DeadID, true);
            animator.SetTrigger(CharacterVisualController.DieID);
        }

        public void NotifyDeathAnimationFinished()
        {
            if (!this.EnsureBound()) return;

            // A Rebirth animation must never complete the permanent Death pipeline.
            if (!this.IsPermanentlyDead) return;

            if (this.HasNotifiedDeathAnimationFinished) return;

            this.HasNotifiedDeathAnimationFinished = true;

            this.OnDeathAnimationFinished?.Invoke();
        }

        public void ResetSequenceState()
        {
            this.StopSequence();

            this.ResetDeathAnimationFinishedNotification();
        }

        // --- Helpers ---
        private bool CanPlaySequence(bool shouldPlayDeathAfterHit)
        {
            if (this.VisualController == null) return false;
            if (this.VisualController.Animator == null) return false;

            if (shouldPlayDeathAfterHit) return this.IsPermanentlyDead;

            return !this.IsOrdinaryAnimationBlocked;
        }

        private void RestartSequence(bool shouldPlayDeathAfterHit)
        {
            if (!this.CanPlaySequence(shouldPlayDeathAfterHit)) return;

            this.StopSequence();

            int sequenceVersion = _sequenceVersion;

            _isDeathSequenceActive = shouldPlayDeathAfterHit;

            Coroutine startedCoroutine = this.StartCoroutine(this.PlayHitSequenceCoroutine(shouldPlayDeathAfterHit, sequenceVersion));

            // StartCoroutine executes synchronously until its first yield. The sequence could already have been invalidated by a callback.
            if (_sequenceVersion != sequenceVersion)
            {
                if (startedCoroutine != null)
                {
                    this.StopCoroutine(startedCoroutine);
                }

                return;
            }

            _hitDeathSequenceCoroutine = startedCoroutine;
        }
        private bool IsSequenceValid(bool shouldPlayDeathAfterHit, int sequenceVersion)
        {
            if (sequenceVersion != _sequenceVersion) return false;

            return this.CanPlaySequence(shouldPlayDeathAfterHit);
        }
        private void FinishSequence(int sequenceVersion)
        {
            if (sequenceVersion != _sequenceVersion) return;

            _hitDeathSequenceCoroutine = null;

            _isDeathSequenceActive = false;

            this.EndHitSequenceInputBlock();

            unchecked
            {
                _sequenceVersion++;
            }
        }
        private void StopSequence()
        {
            unchecked
            {
                _sequenceVersion++;
            }

            Coroutine previousCoroutine = _hitDeathSequenceCoroutine;

            _hitDeathSequenceCoroutine = null;

            _isDeathSequenceActive = false;

            if (previousCoroutine != null)
            {
                this.StopCoroutine(previousCoroutine);
            }

            this.EndHitSequenceInputBlock();
        }

        private bool TryTriggerHit(bool allowPermanentDeath)
        {
            if (!this.EnsureBound()) return false;

            if (this.VisualController.Animator == null) return false;

            if (this.IsInRebirthProcess) return false;

            if (this.IsPermanentlyDead && !allowPermanentDeath) return false;

            this.VisualController.Animator.SetTrigger(CharacterVisualController.HitID);

            return true;
        }
        private IEnumerator PlayHitSequenceCoroutine(bool shouldPlayDeathAfterHit, int sequenceVersion)
        {
            if (!this.IsSequenceValid(shouldPlayDeathAfterHit, sequenceVersion))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // a. Block input for the current sequence.
            this.BeginHitSequenceInputBlock();

            if (!this.IsSequenceValid(shouldPlayDeathAfterHit, sequenceVersion))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // b. Trigger Hit presentation.
            if (!this.TryTriggerHit(allowPermanentDeath: shouldPlayDeathAfterHit))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // c. Ordinary non-lethal Hit.
            if (!shouldPlayDeathAfterHit)
            {
                float hitCompletionDelay = this.GetHitCompletionDelay();

                yield return new WaitForSeconds(hitCompletionDelay);

                this.FinishSequence(sequenceVersion);

                yield break;
            }

            // d. Permanent Death sequence.
            yield return new WaitForSeconds(Mathf.Max(0f, this.HitToDeathAnimationDelay));

            if (!this.IsSequenceValid(true, sequenceVersion))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // e. Trigger Death presentation.
            this.TriggerDeath();

            if (!this.IsSequenceValid(true, sequenceVersion))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // f. Wait for Death animation completion.
            float deathCompletionDelay = this.GetDeathCompletionDelay();

            yield return new WaitForSeconds(deathCompletionDelay);

            if (!this.IsSequenceValid(true, sequenceVersion))
            {
                this.FinishSequence(sequenceVersion);
                yield break;
            }

            // g. Complete sequence runtime before notifying external subscribers, which may destroy or refresh the character.
            this.FinishSequence(sequenceVersion);

            // h. Publish permanent Death completion.
            this.NotifyDeathAnimationFinished();
        }

        private void BeginHitSequenceInputBlock()
        {
            if (this.InputHandler == null) return;

            if (this.IsBlockingInputForCurrentSequence) return;

            // Establish ownership before invoking another Character system.
            this.IsBlockingInputForCurrentSequence = true;

            this.InputHandler.BlockInputForHitSequence();
        }
        private void EndHitSequenceInputBlock()
        {
            if (!this.IsBlockingInputForCurrentSequence) return;

            // Release ownership before invoking callbacks.
            this.IsBlockingInputForCurrentSequence = false;

            this.InputHandler?.ClearHitSequenceInputBlock();
        }

        private void ResetDeathAnimationFinishedNotification()
        {
            this.HasNotifiedDeathAnimationFinished = false;
        }

        private float GetHitCompletionDelay()
        {
            if (this.ActiveProfile == null) return this.HitCompletionFallbackDelay;

            return this.GetAnimationCompletionDelay
            (
                clipSet: this.ActiveProfile.HitAnimationClipSet,
                fallbackDelay: this.HitCompletionFallbackDelay,
                padding: this.HitCompletionPadding
            );
        }
        private float GetDeathCompletionDelay()
        {
            if (this.ActiveProfile == null) return this.DeathCompletionFallbackDelay;

            return this.GetAnimationCompletionDelay
            (
                clipSet: this.ActiveProfile.DeathAnimationClipSet,
                fallbackDelay: this.DeathCompletionFallbackDelay,
                padding: this.DeathCompletionPadding
            );
        }
        private float GetAnimationCompletionDelay(CharacterFacingAnimationClipSetEntry clipSet, float fallbackDelay, float padding)
        {
            AnimationClip animationClip = this.GetCurrentFacingAnimationClip(clipSet);

            float clipLength = animationClip != null
                ? animationClip.length
                : fallbackDelay;

            float animatorSpeed = this.GetSafeAnimatorSpeed();

            return Mathf.Max(0.01f, clipLength / animatorSpeed + padding);
        }
        private AnimationClip GetCurrentFacingAnimationClip(CharacterFacingAnimationClipSetEntry clipSet)
        {
            if (!clipSet.IsValid) return null;
            if (this.VisualController == null) return null;

            CharacterFacingStatus facingStatus = this.VisualController.FacingStatus;

            return clipSet.GetClip(facingStatus);
        }
        private float GetSafeAnimatorSpeed()
        {
            if (this.VisualController == null) return 1f;
            if (this.VisualController.Animator == null) return 1f;

            float animatorSpeed = Mathf.Abs(this.VisualController.Animator.speed);

            return animatorSpeed > 0f
                ? animatorSpeed
                : 1f;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(CharacterVisualController visualController)
        {
            this.ResetSequenceState();

            base.OnUnbinding(visualController);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.PlaceholderProfile == null) _placeholderProfile = Resources.Load<CharacterHitDeathAnimationProfile>("Data/Animations/Characters/HitDeath/Generic/AniHD_Generic");
        }
    }
}

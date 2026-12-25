using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "AniRbt_New", menuName = "Data/FlameOfTheLost/Character/Shared/Visual/Animation/Rebirth/CharacterRebirthAnimationProfile")]
    public class CharacterRebirthAnimationProfile : CharacterData
    {
        // --- Data ---
        [Header("Pre-Rebirth Animation")]
        [SerializeField] private CharacterFacingAnimationClipSetEntry _preRebirthAnimationClipSet;
        public CharacterFacingAnimationClipSetEntry PreRebirthAnimationClipSet => _preRebirthAnimationClipSet;

        [Header("Rebirth Animation")]
        [SerializeField] private CharacterFacingAnimationClipSetEntry _rebirthAnimationClipSet;
        public CharacterFacingAnimationClipSetEntry RebirthAnimationClipSet => _rebirthAnimationClipSet;

        // --- Validation ---
        public bool HasPreRebirthAnimation => this.PreRebirthAnimationClipSet.IsValid;
        public bool HasRebirthAnimation => this.RebirthAnimationClipSet.IsValid;
        public bool IsValid => this.HasPreRebirthAnimation && this.HasRebirthAnimation;

        // --- Public APIs ---
        public CharacterFacingAnimationClipSetEntry GetClipSet(CharacterRebirthPhase phase)
        {
            return phase switch
            {
                CharacterRebirthPhase.PreRebirth => this.PreRebirthAnimationClipSet,
                CharacterRebirthPhase.Rebirth => this.RebirthAnimationClipSet,

                _ => default
            };
        }

        public AnimationClip GetClip(CharacterRebirthPhase phase, CharacterFacingStatus facing)
        {
            if (phase == CharacterRebirthPhase.None) return null;

            return this.GetClipSet(phase).GetClip(facing);
        }

        public AnimationClip GetPreRebirthClip(CharacterFacingStatus facing)
        {
            return this.GetClip(CharacterRebirthPhase.PreRebirth, facing);
        }

        public AnimationClip GetRebirthClip(CharacterFacingStatus facing)
        {
            return this.GetClip(CharacterRebirthPhase.Rebirth, facing);
        }
    }
}
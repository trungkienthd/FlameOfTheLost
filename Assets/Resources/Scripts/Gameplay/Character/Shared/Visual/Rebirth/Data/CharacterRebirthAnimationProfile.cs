using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "AniRbt_New", menuName = "Data/FlameOfTheLost/Character/Shared/Animation/RebirthAnimationProfile")]
    public class CharacterRebirthAnimationProfile : CharacterData
    {
        // --- Data ---
        [Header("Rebirth Animation")]
        [SerializeField] private CharacterFacingAnimationClipSetEntry _rebirthAnimationClipSet;
        public CharacterFacingAnimationClipSetEntry RebirthAnimationClipSet => _rebirthAnimationClipSet;

        // --- Validation ---
        public bool IsValid => this.RebirthAnimationClipSet.IsValid;

        // --- Public APIs ---
        public AnimationClip GetRebirthClip(CharacterFacingStatus facingStatus)
        {
            if (!this.IsValid) return null;

            return this.RebirthAnimationClipSet.GetClip(facingStatus);
        }
    }
}
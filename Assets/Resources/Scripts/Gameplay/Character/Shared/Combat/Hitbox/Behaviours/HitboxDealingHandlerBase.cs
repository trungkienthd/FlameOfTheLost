using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class HitboxDealingHandlerBase : HitboxSubBehaviourBase
    {
        protected CharacterRootController SourceCharacter => this.HitboxController?.SourceCharacter;
        protected Transform OriginTransform => this.HitboxController?.OriginTransform;
    }
}

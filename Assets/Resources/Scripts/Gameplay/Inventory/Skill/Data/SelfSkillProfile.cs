using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "SKF_SelfSkill", menuName = "Data/FlameOfTheLost/Inventory/Skill/SelfSkill")]
    public class SelfSkillProfile : SkillProfile
    {
        public override SkillStyle Style => SkillStyle.Self;
    }
}
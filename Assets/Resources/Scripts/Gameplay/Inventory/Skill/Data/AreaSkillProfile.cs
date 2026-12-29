using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "SKA_AreaSkill", menuName = "Data/FlameOfTheLost/Inventory/Skill/AreaSkill")]
    public class AreaSkillProfile : SkillProfile
    {
        public override SkillStyle Style => SkillStyle.Area;

        // --- Configs ---
        [Header("Area Hitbox")]
        [SerializeField] private AreaHitboxController _areaHitboxPrefab;
        [SerializeField] private ColliderConfigurationEntry _colliderConfiguration = new();
        [SerializeField, Min(0.01f)] private float _hitboxLifetime = 0.2f;
        public AreaHitboxController AreaHitboxPrefab => _areaHitboxPrefab;
        public ColliderConfigurationEntry ColliderConfiguration => _colliderConfiguration;
        public float HitboxLifetime => Mathf.Max(0.01f, _hitboxLifetime);
    }
}
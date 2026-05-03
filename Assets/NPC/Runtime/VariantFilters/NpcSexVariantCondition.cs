using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Variant Conditions/Sex", fileName = "NpcSexVariantCondition")]
    public sealed class NpcSexVariantCondition : NpcVariantCondition
    {
        [SerializeField] private NpcSex sex = NpcSex.Any;

        public override bool IsMatch(NpcVariantDefinition variant)
        {
            return sex == NpcSex.Any || variant.Sex == sex;
        }

#if UNITY_EDITOR
        public void SetForTests(NpcSex sex)
        {
            this.sex = sex;
        }
#endif
    }
}

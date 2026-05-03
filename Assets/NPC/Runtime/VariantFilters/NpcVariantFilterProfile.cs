using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Variant Filter", fileName = "NpcVariantFilterProfile")]
    public sealed class NpcVariantFilterProfile : ScriptableObject
    {
        [SerializeField] private NpcVariantCondition[] conditions;

        public bool IsMatch(NpcVariantDefinition variant)
        {
            if (conditions == null)
            {
                return true;
            }

            for (var i = 0; i < conditions.Length; i++)
            {
                if (conditions[i] != null && !conditions[i].IsMatch(variant))
                {
                    return false;
                }
            }

            return true;
        }

#if UNITY_EDITOR
        public void SetConditionsForTests(params NpcVariantCondition[] conditions)
        {
            this.conditions = conditions;
        }
#endif
    }
}

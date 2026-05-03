using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Variant Conditions/Body Part", fileName = "NpcBodyPartVariantCondition")]
    public sealed class NpcBodyPartVariantCondition : NpcVariantCondition
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int index = -1;

        public override bool IsMatch(NpcVariantDefinition variant)
        {
            bool prefabMatches = prefab == null || variant.BodyPrefab == prefab;
            bool indexMatches = index < 0 || variant.BodyIndex == index;
            return prefabMatches && indexMatches;
        }

#if UNITY_EDITOR
        public void SetPrefabForTests(GameObject prefab)
        {
            this.prefab = prefab;
            index = -1;
        }

        public void SetIndexForTests(int index)
        {
            prefab = null;
            this.index = index;
        }
#endif
    }
}

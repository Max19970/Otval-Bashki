using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Variant Conditions/Head Part", fileName = "NpcHeadPartVariantCondition")]
    public sealed class NpcHeadPartVariantCondition : NpcVariantCondition
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int index = -1;

        public override bool IsMatch(NpcVariantDefinition variant)
        {
            bool prefabMatches = prefab == null || variant.HeadPrefab == prefab;
            bool indexMatches = index < 0 || variant.HeadIndex == index;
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

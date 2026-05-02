using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Part Catalog", fileName = "NpcPartCatalog")]
    public sealed class NpcPartCatalog : ScriptableObject
    {
        [SerializeField] private NpcPartDefinition[] maleBodies = System.Array.Empty<NpcPartDefinition>();
        [SerializeField] private NpcPartDefinition[] maleHeads = System.Array.Empty<NpcPartDefinition>();
        [SerializeField] private NpcPartDefinition[] femaleBodies = System.Array.Empty<NpcPartDefinition>();
        [SerializeField] private NpcPartDefinition[] femaleHeads = System.Array.Empty<NpcPartDefinition>();

        public NpcPartDefinition[] MaleBodies => maleBodies;
        public NpcPartDefinition[] MaleHeads => maleHeads;
        public NpcPartDefinition[] FemaleBodies => femaleBodies;
        public NpcPartDefinition[] FemaleHeads => femaleHeads;

        public void SetForTests(GameObject[] maleBodyPrefabs, GameObject[] maleHeadPrefabs, GameObject[] femaleBodyPrefabs, GameObject[] femaleHeadPrefabs)
        {
            maleBodies = WrapPrefabs(maleBodyPrefabs);
            maleHeads = WrapPrefabs(maleHeadPrefabs);
            femaleBodies = WrapPrefabs(femaleBodyPrefabs);
            femaleHeads = WrapPrefabs(femaleHeadPrefabs);
        }

        public void SetPartDefinitionsForTests(
            NpcPartDefinition[] maleBodies,
            NpcPartDefinition[] maleHeads,
            NpcPartDefinition[] femaleBodies,
            NpcPartDefinition[] femaleHeads)
        {
            this.maleBodies = maleBodies ?? System.Array.Empty<NpcPartDefinition>();
            this.maleHeads = maleHeads ?? System.Array.Empty<NpcPartDefinition>();
            this.femaleBodies = femaleBodies ?? System.Array.Empty<NpcPartDefinition>();
            this.femaleHeads = femaleHeads ?? System.Array.Empty<NpcPartDefinition>();
        }

        private void OnValidate()
        {
            NormalizeScales(maleBodies);
            NormalizeScales(maleHeads);
            NormalizeScales(femaleBodies);
            NormalizeScales(femaleHeads);
        }

        private static NpcPartDefinition[] WrapPrefabs(GameObject[] prefabs)
        {
            if (prefabs == null || prefabs.Length == 0)
            {
                return System.Array.Empty<NpcPartDefinition>();
            }

            var parts = new NpcPartDefinition[prefabs.Length];
            for (var i = 0; i < prefabs.Length; i++)
            {
                parts[i] = NpcPartDefinition.FromPrefab(prefabs[i]);
            }

            return parts;
        }

        private static void NormalizeScales(NpcPartDefinition[] parts)
        {
            if (parts == null)
            {
                return;
            }

            for (var i = 0; i < parts.Length; i++)
            {
                if (parts[i].LocalScale == Vector3.zero)
                {
                    parts[i] = new NpcPartDefinition(parts[i].Prefab, parts[i].LocalPosition, parts[i].LocalEulerAngles, Vector3.one);
                }
            }
        }
    }
}

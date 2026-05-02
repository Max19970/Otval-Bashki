using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Part Catalog", fileName = "NpcPartCatalog")]
    public sealed class NpcPartCatalog : ScriptableObject
    {
        [SerializeField] private GameObject[] maleBodies = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] maleHeads = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] femaleBodies = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] femaleHeads = System.Array.Empty<GameObject>();

        public GameObject[] MaleBodies => maleBodies;
        public GameObject[] MaleHeads => maleHeads;
        public GameObject[] FemaleBodies => femaleBodies;
        public GameObject[] FemaleHeads => femaleHeads;

        public void SetForTests(GameObject[] maleBodyPrefabs, GameObject[] maleHeadPrefabs, GameObject[] femaleBodyPrefabs, GameObject[] femaleHeadPrefabs)
        {
            maleBodies = maleBodyPrefabs ?? System.Array.Empty<GameObject>();
            maleHeads = maleHeadPrefabs ?? System.Array.Empty<GameObject>();
            femaleBodies = femaleBodyPrefabs ?? System.Array.Empty<GameObject>();
            femaleHeads = femaleHeadPrefabs ?? System.Array.Empty<GameObject>();
        }
    }
}

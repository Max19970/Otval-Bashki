using System.Collections.Generic;
using UnityEngine;

namespace Clients
{
    [CreateAssetMenu(fileName = "NewClientData", menuName = "Clients", order = 0)]
    public class ClientData : ScriptableObject
    {
        public float speed;

        [Header("Male")]
        public List<GameObject> maleBodies;
        public List<GameObject> maleHeads;

        [Header("Female")]
        public List<GameObject> femaleBodies;
        public List<GameObject> femaleHeads;
    }
}
using System;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public readonly struct NpcVariantDefinition
    {
        public NpcVariantDefinition(NpcSex sex, GameObject bodyPrefab, GameObject headPrefab, int bodyIndex, int headIndex)
        {
            Sex = sex;
            BodyPrefab = bodyPrefab;
            HeadPrefab = headPrefab;
            BodyIndex = bodyIndex;
            HeadIndex = headIndex;
        }

        public NpcSex Sex { get; }
        public GameObject BodyPrefab { get; }
        public GameObject HeadPrefab { get; }
        public int BodyIndex { get; }
        public int HeadIndex { get; }
    }
}

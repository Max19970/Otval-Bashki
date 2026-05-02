using System;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public readonly struct NpcVariantDefinition
    {
        public NpcVariantDefinition(NpcSex sex, GameObject bodyPrefab, GameObject headPrefab, int bodyIndex, int headIndex)
            : this(sex, NpcPartDefinition.FromPrefab(bodyPrefab), NpcPartDefinition.FromPrefab(headPrefab), bodyIndex, headIndex)
        {
        }

        public NpcVariantDefinition(NpcSex sex, NpcPartDefinition bodyPart, NpcPartDefinition headPart, int bodyIndex, int headIndex)
        {
            Sex = sex;
            BodyPart = bodyPart;
            HeadPart = headPart;
            BodyIndex = bodyIndex;
            HeadIndex = headIndex;
        }

        public NpcSex Sex { get; }
        public NpcPartDefinition BodyPart { get; }
        public NpcPartDefinition HeadPart { get; }
        public GameObject BodyPrefab => BodyPart.Prefab;
        public GameObject HeadPrefab => HeadPart.Prefab;
        public int BodyIndex { get; }
        public int HeadIndex { get; }
    }
}

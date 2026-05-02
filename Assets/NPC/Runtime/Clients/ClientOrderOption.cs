using System;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public struct ClientOrderOption
    {
        [SerializeField] private PickupItemDefinition item;
        [SerializeField] private Sprite icon;

        public PickupItemDefinition Item => item;
        public Sprite Icon => icon;
    }
}

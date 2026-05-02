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

        public ClientOrderOption(PickupItemDefinition item, Sprite icon)
        {
            this.item = item;
            this.icon = icon;
        }

        public PickupItemDefinition Item => item;
        public Sprite Icon => icon;
        public bool IsValid => item != null;
    }
}

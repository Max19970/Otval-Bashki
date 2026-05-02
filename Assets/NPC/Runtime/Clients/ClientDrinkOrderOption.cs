using System;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public struct ClientDrinkOrderOption
    {
        [SerializeField] private ClientOrderKind kind;
        [SerializeField] private PickupItemDefinition requestVisual;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f)] private float probabilityWeight;
        [SerializeField, Min(0)] private int minimumCount;

        public ClientDrinkOrderOption(
            ClientOrderKind kind,
            PickupItemDefinition requestVisual,
            Sprite icon,
            float probabilityWeight,
            int minimumCount)
        {
            this.kind = kind;
            this.requestVisual = requestVisual;
            this.icon = icon;
            this.probabilityWeight = probabilityWeight;
            this.minimumCount = minimumCount;
        }

        public ClientOrderKind Kind => kind;
        public PickupItemDefinition RequestVisual => requestVisual;
        public Sprite Icon => icon;
        public float ProbabilityWeight => Mathf.Max(0f, probabilityWeight);
        public int MinimumCount => Mathf.Max(0, minimumCount);
        public bool IsSelectable => ClientOrderRecipe.IsDefined(kind) && (ProbabilityWeight > 0f || MinimumCount > 0);

        public ClientOrderRequest CreateRequest()
        {
            return ClientOrderRequest.CreateDrink(kind, requestVisual, icon);
        }
    }
}

using UnityEngine;

namespace Otval.Interaction
{
    [DisallowMultipleComponent]
    public sealed class HeldItem : MonoBehaviour
    {
        [SerializeField] private PickupItemDefinition definition;

        public PickupItemDefinition Definition => definition;
        public string ItemId => definition != null ? definition.ItemId : string.Empty;

        public void Initialize(PickupItemDefinition definition)
        {
            this.definition = definition;
        }

#if UNITY_EDITOR
        public void SetDefinitionForTests(PickupItemDefinition definition)
        {
            this.definition = definition;
        }
#endif
    }
}

using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Behaviour Override", fileName = "ClientBehaviourOverrideProfile")]
    public sealed class ClientBehaviourOverrideProfile : ScriptableObject
    {
        [SerializeField] private ClientQueueSelectionStrategy selectionStrategy;
        [SerializeField] private ClientBrainProfile brainProfile;

        public ClientQueueSelectionStrategy SelectionStrategy => selectionStrategy;
        public ClientBrainProfile BrainProfile => brainProfile;

        public bool TryApply(ClientQueueController queue)
        {
            if (selectionStrategy == null || brainProfile == null)
            {
                return false;
            }

            ClientNpc client = selectionStrategy.SelectClient(queue);
            if (client == null)
            {
                return false;
            }

            client.SetBrain(brainProfile);
            return true;
        }

#if UNITY_EDITOR
        public void SetForTests(ClientQueueSelectionStrategy selectionStrategy, ClientBrainProfile brainProfile)
        {
            this.selectionStrategy = selectionStrategy;
            this.brainProfile = brainProfile;
        }
#endif
    }
}

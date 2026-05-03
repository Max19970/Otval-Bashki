using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Spawn Modifiers/Brain", fileName = "ClientBrainSpawnModifier")]
    public sealed class ClientBrainSpawnModifier : ClientSpawnModifier
    {
        [SerializeField] private ClientBrainProfile brainProfile;

        public override void Apply(ClientNpc client)
        {
            if (client != null && brainProfile != null)
            {
                client.SetBrain(brainProfile);
            }
        }

#if UNITY_EDITOR
        public void SetForTests(ClientBrainProfile brainProfile)
        {
            this.brainProfile = brainProfile;
        }
#endif
    }
}

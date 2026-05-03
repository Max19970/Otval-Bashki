using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Spawn Modifiers/Animator", fileName = "ClientAnimatorSpawnModifier")]
    public sealed class ClientAnimatorSpawnModifier : ClientSpawnModifier
    {
        [SerializeField] private RuntimeAnimatorController animatorController;
        [SerializeField] private Avatar avatar;
        [SerializeField] private bool applyRootMotion;

        public override void Apply(ClientNpc client)
        {
            if (client == null)
            {
                return;
            }

            Animator animator = client.GetComponent<Animator>();
            if (animator == null)
            {
                animator = client.gameObject.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = animatorController;
            animator.avatar = avatar;
            animator.applyRootMotion = applyRootMotion;
        }

#if UNITY_EDITOR
        public void SetForTests(RuntimeAnimatorController animatorController)
        {
            this.animatorController = animatorController;
            avatar = null;
            applyRootMotion = false;
        }
#endif
    }
}

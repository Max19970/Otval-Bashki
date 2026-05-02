using UnityEngine;

namespace Otval.Interaction
{
    public sealed class ToggleGameObjectAction : InteractionAction
    {
        [SerializeField] private GameObject[] targets;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && targets != null && targets.Length > 0;
        }

        public override void Execute(in InteractionRequest request)
        {
            for (var i = 0; i < targets.Length; i++)
            {
                GameObject target = targets[i];

                if (target != null)
                {
                    target.SetActive(!target.activeSelf);
                }
            }
        }

#if UNITY_EDITOR
        public void SetTargetsForTests(params GameObject[] targets)
        {
            this.targets = targets;
        }
#endif
    }
}

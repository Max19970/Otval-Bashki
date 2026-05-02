using UnityEngine;

namespace Otval.Interaction
{
    public abstract class InteractionAction : MonoBehaviour
    {
        public virtual bool CanExecute(in InteractionRequest request)
        {
            return isActiveAndEnabled;
        }

        public abstract void Execute(in InteractionRequest request);
    }
}

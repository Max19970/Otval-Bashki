using UnityEngine;

namespace Otval.Interaction
{
    public sealed class DebugLogInteractionAction : InteractionAction
    {
        [SerializeField] private string message = "Interaction debug message";

        public override void Execute(in InteractionRequest request)
        {
            Debug.Log(message);
        }

#if UNITY_EDITOR
        public void SetMessageForTests(string message)
        {
            this.message = message;
        }
#endif
    }
}

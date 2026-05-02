using UnityEngine;

namespace Otval.Interaction
{
    [CreateAssetMenu(menuName = "Otval/Interaction/Interactable Definition", fileName = "InteractableDefinition")]
    public sealed class InteractableDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string prompt = "Interact";
        [SerializeField] private InteractionMode mode = InteractionMode.Press;
        [SerializeField, Min(0f)] private float holdDuration = 0.75f;
        [SerializeField, Min(0f)] private float maxDistance = 2.5f;
        [SerializeField] private int priority;
        [SerializeField] private bool canRepeat = true;

        public string Id => id;
        public string DisplayName => displayName;
        public string Prompt => prompt;
        public InteractionMode Mode => mode;
        public float HoldDuration => mode == InteractionMode.Hold ? Mathf.Max(0.01f, holdDuration) : 0f;
        public float MaxDistance => Mathf.Max(0f, maxDistance);
        public int Priority => priority;
        public bool CanRepeat => canRepeat;

        public InteractionPrompt CreatePrompt()
        {
            return new InteractionPrompt(displayName, prompt, mode, HoldDuration);
        }

#if UNITY_EDITOR
        public void SetForTests(string id, string displayName, string prompt, InteractionMode mode, float holdDuration, float maxDistance, int priority, bool canRepeat)
        {
            this.id = id;
            this.displayName = displayName;
            this.prompt = prompt;
            this.mode = mode;
            this.holdDuration = holdDuration;
            this.maxDistance = maxDistance;
            this.priority = priority;
            this.canRepeat = canRepeat;
        }
#endif

        private void OnValidate()
        {
            holdDuration = Mathf.Max(0f, holdDuration);
            maxDistance = Mathf.Max(0f, maxDistance);
        }
    }
}

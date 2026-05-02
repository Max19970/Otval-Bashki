using UnityEngine;

namespace Otval.Interaction
{
    public sealed class PlayAudioInteractionAction : InteractionAction
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volumeScale = 1f;

        public override bool CanExecute(in InteractionRequest request)
        {
            return base.CanExecute(request) && audioSource != null;
        }

        public override void Execute(in InteractionRequest request)
        {
            if (clip != null)
            {
                audioSource.PlayOneShot(clip, volumeScale);
                return;
            }

            audioSource.Play();
        }
    }
}

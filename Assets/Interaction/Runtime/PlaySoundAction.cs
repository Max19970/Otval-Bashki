using UnityEngine;

namespace Otval.Interaction
{
    public sealed class PlaySoundAction : InteractionAction
    {
        private enum ClipSelectionMode
        {
            First,
            Sequential,
            Random
        }

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField] private bool playOneShot = true;
        [SerializeField] private bool loop;
        [SerializeField] private bool restartSource = true;
        [SerializeField, Range(0f, 1f)] private float volumeScale = 1f;
        [SerializeField, Min(0.01f)] private float pitch = 1f;
        [SerializeField] private ClipSelectionMode clipSelectionMode = ClipSelectionMode.First;

        private int nextClipIndex;

        public override bool CanExecute(in InteractionRequest request)
        {
            AudioSource source = ResolveAudioSource();
            return base.CanExecute(request) && source != null && (HasConfiguredClip() || source.clip != null);
        }

        public override void Execute(in InteractionRequest request)
        {
            AudioSource source = ResolveAudioSource();

            if (source == null)
            {
                return;
            }

            AudioClip selectedClip = SelectClip(source);
            source.pitch = pitch;

            if (selectedClip == null)
            {
                source.loop = loop;
                source.volume = volumeScale;
                PlaySource(source);
                return;
            }

            if (playOneShot && !loop)
            {
                source.PlayOneShot(selectedClip, volumeScale);
                return;
            }

            source.clip = selectedClip;
            source.loop = loop;
            source.volume = volumeScale;
            PlaySource(source);
        }

        private AudioSource ResolveAudioSource()
        {
            return audioSource != null ? audioSource : GetComponent<AudioSource>();
        }

        private bool HasConfiguredClip()
        {
            return clips != null && clips.Length > 0;
        }

        private AudioClip SelectClip(AudioSource source)
        {
            if (!HasConfiguredClip())
            {
                return source != null ? source.clip : null;
            }

            switch (clipSelectionMode)
            {
                case ClipSelectionMode.Random:
                    return clips[Random.Range(0, clips.Length)];
                case ClipSelectionMode.Sequential:
                    AudioClip sequentialClip = clips[nextClipIndex % clips.Length];
                    nextClipIndex = (nextClipIndex + 1) % clips.Length;
                    return sequentialClip;
                default:
                    return clips[0];
            }
        }

        private void PlaySource(AudioSource source)
        {
            if (restartSource)
            {
                source.Stop();
                source.Play();
                return;
            }

            if (!source.isPlaying)
            {
                source.Play();
            }
        }

#if UNITY_EDITOR
        public void SetForTests(AudioSource audioSource, bool playOneShot, params AudioClip[] clips)
        {
            this.audioSource = audioSource;
            this.playOneShot = playOneShot;
            this.clips = clips;
            clipSelectionMode = ClipSelectionMode.Sequential;
        }
#endif
    }
}

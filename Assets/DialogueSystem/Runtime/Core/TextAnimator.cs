using TMPro;
using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Procedural text animation applied to TMP text mesh vertices.
    /// Attach this to the same GameObject as the TextMeshProUGUI used for dialogue text.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class TextAnimator : MonoBehaviour
    {
        [Header("Effect Settings")]
        [SerializeField] private float wobbleSpeed = 3f;
        [SerializeField] private float wobbleAmplitude = 3f;
        [SerializeField] private float shakeIntensity = 1.5f;
        [SerializeField] private float waveSpeed = 2f;
        [SerializeField] private float waveAmplitude = 5f;
        [SerializeField] private float bounceSpeed = 4f;
        [SerializeField] private float bounceHeight = 5f;

        private TextMeshProUGUI textMesh;
        private TextEffect currentEffect = TextEffect.None;

        public void SetEffect(TextEffect effect)
        {
            currentEffect = effect;
        }

        private void Awake()
        {
            textMesh = GetComponent<TextMeshProUGUI>();
        }

        private void LateUpdate()
        {
            if (currentEffect == TextEffect.None) return;

            textMesh.ForceMeshUpdate();
            TMP_TextInfo textInfo = textMesh.textInfo;

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[i];

                if (!charInfo.isVisible) continue;

                int materialIndex = charInfo.materialReferenceIndex;
                int vertexIndex = charInfo.vertexIndex;
                Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;

                Vector3 offset = CalculateOffset(i, vertexIndex);

                vertices[vertexIndex + 0] += offset;
                vertices[vertexIndex + 1] += offset;
                vertices[vertexIndex + 2] += offset;
                vertices[vertexIndex + 3] += offset;
            }

            for (int i = 0; i < textInfo.meshInfo.Length; i++)
            {
                textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
                textMesh.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
            }
        }

        private Vector3 CalculateOffset(int charIndex, int vertexIndex)
        {
            float time = Time.time;

            switch (currentEffect)
            {
                case TextEffect.Wobble:
                    return new Vector3(0f, Mathf.Sin(time * wobbleSpeed + charIndex * 0.5f) * wobbleAmplitude, 0f);

                case TextEffect.Shake:
                    float noiseX = (Mathf.PerlinNoise(time * 10f + charIndex, 0f) - 0.5f) * shakeIntensity;
                    float noiseY = (Mathf.PerlinNoise(0f, time * 10f + charIndex) - 0.5f) * shakeIntensity;
                    return new Vector3(noiseX, noiseY, 0f);

                case TextEffect.PerLetterShake:
                    return new Vector3(
                        Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f),
                        Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f),
                        0f);

                case TextEffect.WaveX:
                    return new Vector3(Mathf.Sin(time * waveSpeed + charIndex * 0.3f) * waveAmplitude, 0f, 0f);

                case TextEffect.Bounce:
                    float bounce = Mathf.Abs(Mathf.Sin(time * bounceSpeed + charIndex * 0.4f)) * bounceHeight;
                    return new Vector3(0f, bounce, 0f);

                default:
                    return Vector3.zero;
            }
        }
    }
}

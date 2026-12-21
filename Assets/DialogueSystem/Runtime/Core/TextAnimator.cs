using TMPro;
using UnityEngine;

namespace Otval.Dialogue
{
    /// <summary>
    /// Procedural text animation applied to TMP text mesh vertices.
    /// Attach this to the same GameObject as the TextMeshProUGUI used for dialogue text.
    ///
    /// Optimization notes (coursework):
    ///  - the unmodified vertex positions are cached once per text change, so ForceMeshUpdate()
    ///    is not called every frame;
    ///  - only vertex positions are pushed with UpdateVertexData(Vertices) instead of rebuilding
    ///    the whole mesh via UpdateGeometry() for every material;
    ///  - the animation is refreshed at a fixed rate (updateRate, 30 Hz by default) instead of
    ///    every rendered frame — the wobble looks the same at 400+ fps but costs much less.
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

        [Header("Performance")]
        [Tooltip("Animation refresh rate in frames per second. 0 or less = every frame.")]
        [SerializeField] private float updateRate = 30f;

        private TextMeshProUGUI textMesh;
        private TextEffect currentEffect = TextEffect.None;

        private Vector3[][] baseVertices;
        private string cachedText;
        private int cachedCharacterCount = -1;
        private int cachedMeshCount = -1;
        private float nextUpdateTime;

        public void SetEffect(TextEffect effect)
        {
            if (currentEffect == effect) return;

            currentEffect = effect;

            if (currentEffect == TextEffect.None)
            {
                // Put the text back to its original vertices once.
                if (textMesh != null) textMesh.ForceMeshUpdate();
                cachedText = null;
                cachedCharacterCount = -1;
                return;
            }

            cachedText = null;
            nextUpdateTime = 0f;
        }

        private void Awake()
        {
            textMesh = GetComponent<TextMeshProUGUI>();
        }

        private void LateUpdate()
        {
            if (currentEffect == TextEffect.None || textMesh == null) return;

            float now = Time.time;
            if (updateRate > 0f && now < nextUpdateTime) return;
            nextUpdateTime = updateRate > 0f ? now + 1f / updateRate : 0f;

            TMP_TextInfo textInfo = textMesh.textInfo;
            if (textInfo == null) return;

            // The dialogue system re-types the line character by character, so the text changes
            // at the start of every line. Re-cache only when it actually changed.
            if (cachedText != textMesh.text
                || cachedCharacterCount != textInfo.characterCount
                || cachedMeshCount != textInfo.meshInfo.Length)
            {
                RebuildBaseVertices(textInfo);
            }

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[i];

                if (!charInfo.isVisible) continue;

                int materialIndex = charInfo.materialReferenceIndex;
                int vertexIndex = charInfo.vertexIndex;
                Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;
                Vector3[] baseVerts = baseVertices[materialIndex];

                Vector3 offset = CalculateOffset(i);

                vertices[vertexIndex + 0] = baseVerts[vertexIndex + 0] + offset;
                vertices[vertexIndex + 1] = baseVerts[vertexIndex + 1] + offset;
                vertices[vertexIndex + 2] = baseVerts[vertexIndex + 2] + offset;
                vertices[vertexIndex + 3] = baseVerts[vertexIndex + 3] + offset;
            }

            textMesh.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        /// <summary>
        /// One ForceMeshUpdate per text change: remember where every vertex sits without the effect.
        /// </summary>
        private void RebuildBaseVertices(TMP_TextInfo textInfo)
        {
            textMesh.ForceMeshUpdate();

            cachedText = textMesh.text;
            cachedCharacterCount = textInfo.characterCount;
            cachedMeshCount = textInfo.meshInfo.Length;

            if (baseVertices == null || baseVertices.Length != textInfo.meshInfo.Length)
            {
                baseVertices = new Vector3[textInfo.meshInfo.Length][];
            }

            for (int m = 0; m < textInfo.meshInfo.Length; m++)
            {
                Vector3[] source = textInfo.meshInfo[m].vertices;

                if (baseVertices[m] == null || baseVertices[m].Length != source.Length)
                {
                    baseVertices[m] = new Vector3[source.Length];
                }

                System.Array.Copy(source, baseVertices[m], source.Length);
            }
        }

        private Vector3 CalculateOffset(int charIndex)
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

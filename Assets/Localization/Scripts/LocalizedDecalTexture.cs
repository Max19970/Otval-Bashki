using Otval.Events;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Switches a URP DecalProjector texture between Russian and English variants on a runtime material instance,
/// keeping the source material asset clean and reacting live to language changes.
/// </summary>
[RequireComponent(typeof(DecalProjector))]
public class LocalizedDecalTexture : MonoBehaviour
{
    private static readonly int BaseMapProp = Shader.PropertyToID("Base_Map");
    private static readonly int UnderscoreBaseMapProp = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");

    public Texture2D russianTexture;
    public Texture2D englishTexture;

    private DecalProjector decalProjector;
    private Material runtimeMaterial;

    private void Awake()
    {
        decalProjector = GetComponent<DecalProjector>();
    }

    private void OnEnable()
    {
        LanguageManager.LanguageChanged += Apply;
        GameLanguage.Changed += Apply;
        Apply(GameLanguage.Current);
    }

    private void OnDisable()
    {
        LanguageManager.LanguageChanged -= Apply;
        GameLanguage.Changed -= Apply;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeMaterial);
            else
                DestroyImmediate(runtimeMaterial);
            runtimeMaterial = null;
        }
    }

    public void Apply(int language)
    {
        if (decalProjector == null)
            decalProjector = GetComponent<DecalProjector>();
        if (decalProjector == null || decalProjector.material == null)
            return;

        Texture2D target = language == GameLanguage.English && englishTexture != null
            ? englishTexture
            : russianTexture;

        if (target == null)
            return;

        if (runtimeMaterial == null)
        {
            runtimeMaterial = new Material(decalProjector.material);
            decalProjector.material = runtimeMaterial;
        }

        if (runtimeMaterial.HasProperty(BaseMapProp))
            runtimeMaterial.SetTexture(BaseMapProp, target);
        if (runtimeMaterial.HasProperty(UnderscoreBaseMapProp))
            runtimeMaterial.SetTexture(UnderscoreBaseMapProp, target);
        if (runtimeMaterial.HasProperty(MainTexProp))
            runtimeMaterial.SetTexture(MainTexProp, target);
    }
}

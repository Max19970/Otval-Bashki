using Otval.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Switches a UI Image sprite between Russian and English variants and reacts live to language changes.
/// </summary>
[RequireComponent(typeof(Image))]
public class LocalizedImage : MonoBehaviour
{
    public Sprite russianSprite;
    public Sprite englishSprite;

    private Image imageComponent;

    private void Awake()
    {
        imageComponent = GetComponent<Image>();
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

    public void Apply(int language)
    {
        if (imageComponent == null)
            imageComponent = GetComponent<Image>();
        if (imageComponent == null)
            return;

        Sprite target = language == GameLanguage.English && englishSprite != null
            ? englishSprite
            : russianSprite;

        if (target != null)
        {
            imageComponent.sprite = target;
        }
    }
}

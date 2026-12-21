using TMPro;
using UnityEngine;

/// <summary>
/// Текст, который сам подставляет перевод по ключу и обновляется при смене языка.
/// </summary>
public class LocalizedText : MonoBehaviour
{
    public string translationKey;
    private TextMeshProUGUI textComponent;

    private void Start()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
        LanguageManager.LanguageChanged += UpdateText;
        UpdateText(PlayerPrefs.GetInt("Language", 0));
    }

    private void OnDestroy()
    {
        LanguageManager.LanguageChanged -= UpdateText;
    }

    public void UpdateText(int language)
    {
        if (textComponent == null)
            textComponent = GetComponent<TextMeshProUGUI>();
        if (textComponent == null)
            return;
        textComponent.text = SimpleLocalization.Get(translationKey, language);
    }
}

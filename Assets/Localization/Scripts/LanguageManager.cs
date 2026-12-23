using System;
using Otval.Events;
using UnityEngine;
using TMPro;

/// <summary>
/// Переключение языка игры: сохраняет выбор в PlayerPrefs и сообщает подписчикам.
/// 0 — русский, 1 — English.
/// </summary>
public class LanguageManager : MonoBehaviour
{
    public TMP_Dropdown languageDropdown;

    public static event Action<int> LanguageChanged;

    private void Start()
    {
        int saved = PlayerPrefs.GetInt("Language", 0);

        if (languageDropdown != null)
        {
            languageDropdown.SetValueWithoutNotify(saved);
            languageDropdown.onValueChanged.AddListener(SetLanguage);
        }

        ApplyLanguage(saved);
    }

    private void OnDestroy()
    {
        if (languageDropdown != null)
        {
            languageDropdown.onValueChanged.RemoveListener(SetLanguage);
        }
    }

    public void SetLanguage(int languageIndex)
    {
        PlayerPrefs.SetInt("Language", languageIndex);
        PlayerPrefs.Save();
        ApplyLanguage(languageIndex);
    }

    private void ApplyLanguage(int index)
    {
        LanguageChanged?.Invoke(index);
        GameLanguage.NotifyChanged(index);
    }
}

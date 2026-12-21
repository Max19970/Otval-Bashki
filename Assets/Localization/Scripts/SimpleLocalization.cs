using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Простая таблица переводов «ключ — русский — английский».
/// Вешается на объект в сцене (или создаётся автоматически).
/// </summary>
public class SimpleLocalization : MonoBehaviour
{
    [Serializable]
    public class Translation
    {
        public string key;
        public string russian;
        public string english;
    }

    public static SimpleLocalization Instance { get; private set; }

    public List<Translation> translations = new List<Translation>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static string Get(string key, int language)
    {
        if (Instance == null) return key;
        foreach (var t in Instance.translations)
        {
            if (t.key == key)
                return language == 0 ? t.russian : t.english;
        }
        return key;
    }

    public void UpdateTexts()
    {
        int language = PlayerPrefs.GetInt("Language", 0);
        foreach (var localized in FindObjectsByType<LocalizedText>(FindObjectsSortMode.None))
            localized.UpdateText(language);
    }
}

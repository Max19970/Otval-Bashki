using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Применяет громкость музыки и эффектов ко всем AudioSource в сцене.
/// Музыка определяется по имени клипа (Theme / Music), остальное — эффекты.
/// </summary>
public class AudioVolumeService : MonoBehaviour
{
    public static AudioVolumeService Instance { get; private set; }

    private readonly Dictionary<AudioSource, float> _base = new Dictionary<AudioSource, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply();
    }

    public static void ApplyNow()
    {
        if (Instance != null) Instance.Apply();
    }

    private void Update()
    {
        if (Time.frameCount % 60 == 0) Apply();
    }

    public void Apply()
    {
        float music = GameSettings.Music;
        float sfx = GameSettings.Sfx;
        foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (s == null) continue;
            if (!_base.ContainsKey(s)) _base[s] = s.volume;
            bool isMusic = s.clip != null &&
                (s.clip.name.IndexOf("Theme", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 s.clip.name.IndexOf("Music", System.StringComparison.OrdinalIgnoreCase) >= 0);
            s.volume = _base[s] * (isMusic ? music : sfx);
        }
    }
}

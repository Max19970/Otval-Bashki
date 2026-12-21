using UnityEngine;

/// <summary>
/// Пользовательские настройки игры (громкость, разрешение, режим окна).
/// Хранятся в PlayerPrefs и применяются к AudioListener и Screen.
/// </summary>
public static class GameSettings
{
    public const string KeyMaster = "set_vol_master";
    public const string KeyMusic = "set_vol_music";
    public const string KeySfx = "set_vol_sfx";
    public const string KeyResW = "set_res_w";
    public const string KeyResH = "set_res_h";
    public const string KeyWindowMode = "set_window_mode"; // 0 = полный экран, 1 = оконный
    public const string KeyDisplaySaved = "set_display_saved";

    public static float Master
    {
        get => PlayerPrefs.GetFloat(KeyMaster, 1f);
        set { PlayerPrefs.SetFloat(KeyMaster, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat(KeyMusic, 1f);
        set { PlayerPrefs.SetFloat(KeyMusic, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float Sfx
    {
        get => PlayerPrefs.GetFloat(KeySfx, 1f);
        set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static void ApplyAudio()
    {
        AudioListener.volume = Mathf.Clamp01(Master);
        AudioVolumeService.ApplyNow();
    }

    public static void ApplyDisplay()
    {
        if (PlayerPrefs.GetInt(KeyDisplaySaved, 0) == 0) return;
        int w = PlayerPrefs.GetInt(KeyResW, Screen.width);
        int h = PlayerPrefs.GetInt(KeyResH, Screen.height);
        var mode = PlayerPrefs.GetInt(KeyWindowMode, 0) == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(w, h, mode);
    }

    public static void SaveDisplay(int w, int h, int windowMode)
    {
        PlayerPrefs.SetInt(KeyResW, w);
        PlayerPrefs.SetInt(KeyResH, h);
        PlayerPrefs.SetInt(KeyWindowMode, windowMode);
        PlayerPrefs.SetInt(KeyDisplaySaved, 1);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("GameSettings");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<AudioVolumeService>();
        AudioListener.volume = Mathf.Clamp01(Master);
    }
}

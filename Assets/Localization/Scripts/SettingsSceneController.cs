using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Логика сцены настроек: язык, громкость, разрешение и режим окна.
/// </summary>
public class SettingsSceneController : MonoBehaviour
{
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown windowModeDropdown;
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Button continueButton;

    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

    private void Start()
    {
        masterSlider.SetValueWithoutNotify(GameSettings.Master);
        musicSlider.SetValueWithoutNotify(GameSettings.Music);
        sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);

        masterSlider.onValueChanged.AddListener(v => { GameSettings.Master = v; GameSettings.ApplyAudio(); });
        musicSlider.onValueChanged.AddListener(v => { GameSettings.Music = v; GameSettings.ApplyAudio(); });
        sfxSlider.onValueChanged.AddListener(v => { GameSettings.Sfx = v; GameSettings.ApplyAudio(); });

        _resolutions.Clear();
        foreach (var r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (!_resolutions.Contains(v)) _resolutions.Add(v);
        }
        if (_resolutions.Count == 0) _resolutions.Add(new Vector2Int(Screen.width, Screen.height));

        resolutionDropdown.ClearOptions();
        var opts = new List<string>();
        foreach (var r in _resolutions) opts.Add(r.x + " × " + r.y);
        resolutionDropdown.AddOptions(opts);

        int curW = PlayerPrefs.GetInt(GameSettings.KeyResW, Screen.width);
        int curH = PlayerPrefs.GetInt(GameSettings.KeyResH, Screen.height);
        int idx = _resolutions.FindIndex(r => r.x == curW && r.y == curH);
        resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, idx));
        resolutionDropdown.onValueChanged.AddListener(i =>
        {
            GameSettings.SaveDisplay(_resolutions[i].x, _resolutions[i].y, PlayerPrefs.GetInt(GameSettings.KeyWindowMode, 0));
        });

        RefreshWindowOptions();
        LanguageManager.LanguageChanged += OnLanguageChanged;
        windowModeDropdown.onValueChanged.AddListener(i =>
        {
            GameSettings.SaveDisplay(
                PlayerPrefs.GetInt(GameSettings.KeyResW, Screen.width),
                PlayerPrefs.GetInt(GameSettings.KeyResH, Screen.height),
                i);
        });

        continueButton.onClick.AddListener(() => SceneManager.LoadScene("Menu"));
    }

    private void OnLanguageChanged(int lang)
    {
        RefreshWindowOptions();
    }

    private void RefreshWindowOptions()
    {
        int lang = PlayerPrefs.GetInt("Language", 0);
        windowModeDropdown.ClearOptions();
        windowModeDropdown.AddOptions(new List<string>
        {
            SimpleLocalization.Get("set.win_full", lang),
            SimpleLocalization.Get("set.win_windowed", lang)
        });
        windowModeDropdown.SetValueWithoutNotify(PlayerPrefs.GetInt(GameSettings.KeyWindowMode, 0));
        windowModeDropdown.RefreshShownValue();
    }
}

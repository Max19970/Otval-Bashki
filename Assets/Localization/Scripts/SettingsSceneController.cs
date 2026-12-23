using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Логика сцены настроек: язык, громкость, разрешение и режим окна.
/// Поддерживает запуск и как самостоятельную сцену (из главного меню),
/// и как аддитивный оверлей поверх Main (из меню паузы, без потери сессии).
/// </summary>
public class SettingsSceneController : MonoBehaviour
{
    private const string SettingsSceneName = "Settings";
    private const string DefaultReturnScene = "Menu";

    private static string _pendingStandaloneReturnScene = DefaultReturnScene;
    private static Action<bool> _pendingOverlayClosed;
    private static bool _overlayLoadInProgress;

    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown windowModeDropdown;
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Button continueButton;

    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
    private TMP_Dropdown _languageDropdown;
    private bool _isOverlay;
    private string _standaloneReturnScene = DefaultReturnScene;
    private Action<bool> _overlayClosedCallback;
    private Camera _overlayCamera;
    private Camera _baseCamera;
    private int _savedBaseCullingMask;
    private bool _baseMaskModified;
    private bool _closing;

    public static bool IsOverlayLoading => _overlayLoadInProgress;

    public static void PrepareStandaloneReturn(string returnSceneName)
    {
        _pendingOverlayClosed = null;
        _pendingStandaloneReturnScene = string.IsNullOrWhiteSpace(returnSceneName)
            ? DefaultReturnScene
            : returnSceneName;
    }

    public static AsyncOperation OpenAsOverlay(Action<bool> onClosed)
    {
        if (_overlayLoadInProgress) return null;
        _overlayLoadInProgress = true;
        _pendingOverlayClosed = onClosed;
        return SceneManager.LoadSceneAsync(SettingsSceneName, LoadSceneMode.Additive);
    }

    private void Awake()
    {
        _overlayLoadInProgress = false;
        _isOverlay = _pendingOverlayClosed != null || SceneManager.sceneCount > 1;
        _overlayClosedCallback = _pendingOverlayClosed;
        _pendingOverlayClosed = null;

        _standaloneReturnScene = string.IsNullOrWhiteSpace(_pendingStandaloneReturnScene)
            ? DefaultReturnScene
            : _pendingStandaloneReturnScene;
        _pendingStandaloneReturnScene = DefaultReturnScene;

        if (_isOverlay)
        {
            ConfigureOverlayScene();
        }
    }

    private void Start()
    {
        if (!_isOverlay)
        {
            Time.timeScale = 1f;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var lm = FindAnyObjectByType<LanguageManager>();
        if (lm != null) _languageDropdown = lm.languageDropdown;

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

        int curW = Screen.width;
        int curH = Screen.height;
        var current = new Vector2Int(curW, curH);
        if (!_resolutions.Contains(current)) _resolutions.Add(current);
        _resolutions.Sort((a, b) =>
        {
            int area = (a.x * a.y).CompareTo(b.x * b.y);
            return area != 0 ? area : a.x.CompareTo(b.x);
        });

        resolutionDropdown.ClearOptions();
        var opts = new List<string>();
        foreach (var r in _resolutions) opts.Add(r.x + " × " + r.y);
        resolutionDropdown.AddOptions(opts);

        int idx = _resolutions.FindIndex(r => r.x == curW && r.y == curH);
        resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, idx));

        RefreshWindowOptions();
        LanguageManager.LanguageChanged += OnLanguageChanged;

        resolutionDropdown.onValueChanged.AddListener(i =>
        {
            if (i < 0 || i >= _resolutions.Count) return;
            int modeIdx = windowModeDropdown != null ? windowModeDropdown.value : GetCurrentWindowModeIndex();
            GameSettings.SaveDisplay(_resolutions[i].x, _resolutions[i].y, modeIdx);
        });

        windowModeDropdown.onValueChanged.AddListener(i =>
        {
            Vector2Int res = GetSelectedResolution();
            GameSettings.SaveDisplay(res.x, res.y, i);
        });

        continueButton.onClick.AddListener(() => CloseSettings(resumeGame: true));
    }

    private void Update()
    {
        if (_closing) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsAnyDropdownExpanded()) return;
            CloseSettings(resumeGame: false);
        }
    }

    private void OnDestroy()
    {
        LanguageManager.LanguageChanged -= OnLanguageChanged;
        CleanupOverlayCamera();
    }

    private void CloseSettings(bool resumeGame)
    {
        if (_closing) return;
        _closing = true;

        if (_isOverlay)
        {
            CleanupOverlayCamera();
            var cb = _overlayClosedCallback;
            _overlayClosedCallback = null;
            SceneManager.UnloadSceneAsync(gameObject.scene);
            cb?.Invoke(resumeGame);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(_standaloneReturnScene);
    }

    private bool IsAnyDropdownExpanded()
    {
        return (_languageDropdown != null && _languageDropdown.IsExpanded)
            || (resolutionDropdown != null && resolutionDropdown.IsExpanded)
            || (windowModeDropdown != null && windowModeDropdown.IsExpanded);
    }

    private Vector2Int GetSelectedResolution()
    {
        if (resolutionDropdown != null && resolutionDropdown.value >= 0 && resolutionDropdown.value < _resolutions.Count)
        {
            return _resolutions[resolutionDropdown.value];
        }
        return new Vector2Int(Screen.width, Screen.height);
    }

    private static int GetCurrentWindowModeIndex()
    {
        return (!Screen.fullScreen
            || Screen.fullScreenMode == FullScreenMode.Windowed
            || Screen.fullScreenMode == FullScreenMode.MaximizedWindow) ? 1 : 0;
    }

    private void ConfigureOverlayScene()
    {
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer < 0) uiLayer = 5;

        Scene myScene = gameObject.scene;
        Canvas settingsCanvas = null;

        foreach (var root in myScene.GetRootGameObjects())
        {
            if (root == gameObject) continue;

            if (root.name == "SettingsCanvas")
            {
                settingsCanvas = root.GetComponent<Canvas>();
                SetLayerRecursively(root, uiLayer);
                continue;
            }

            if (root.name == "LanguageManager" || root.name == "Localization")
            {
                continue;
            }

            var cam = root.GetComponent<Camera>();
            if (cam != null)
            {
                _overlayCamera = cam;
                continue;
            }

            // Hide Settings scene's standalone 3D menu props, lights, volume, and duplicate EventSystem.
            root.SetActive(false);
        }

        if (_overlayCamera != null)
        {
            var listener = _overlayCamera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = false;

            _overlayCamera.tag = "Untagged";
            _overlayCamera.transform.position = new Vector3(0f, -500f, 0f);
            _overlayCamera.transform.rotation = Quaternion.identity;
            _overlayCamera.cullingMask = 1 << uiLayer;
            _overlayCamera.nearClipPlane = 0.01f;

            var overlayData = _overlayCamera.GetUniversalAdditionalCameraData();
            if (overlayData != null)
            {
                overlayData.renderType = CameraRenderType.Overlay;
                overlayData.renderPostProcessing = false;
            }

            _baseCamera = FindHostBaseCamera(myScene);
            if (_baseCamera != null)
            {
                _savedBaseCullingMask = _baseCamera.cullingMask;
                _baseCamera.cullingMask &= ~(1 << uiLayer);
                _baseMaskModified = true;

                var baseData = _baseCamera.GetUniversalAdditionalCameraData();
                if (baseData != null && baseData.cameraStack != null && !baseData.cameraStack.Contains(_overlayCamera))
                {
                    baseData.cameraStack.Add(_overlayCamera);
                }
            }
        }

        if (settingsCanvas != null && _overlayCamera != null)
        {
            settingsCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            settingsCanvas.worldCamera = _overlayCamera;
            settingsCanvas.planeDistance = 1f;
            settingsCanvas.sortingOrder = 120;
        }
    }

    private void CleanupOverlayCamera()
    {
        if (_baseCamera != null)
        {
            if (_baseMaskModified)
            {
                _baseCamera.cullingMask = _savedBaseCullingMask;
                _baseMaskModified = false;
            }

            if (_overlayCamera != null)
            {
                var baseData = _baseCamera.GetUniversalAdditionalCameraData();
                baseData?.cameraStack?.Remove(_overlayCamera);
            }

            _baseCamera = null;
        }
    }

    private static Camera FindHostBaseCamera(Scene excludedScene)
    {
        Camera fallback = null;
        foreach (var cam in Camera.allCameras)
        {
            if (cam == null || !cam.isActiveAndEnabled || cam.gameObject.scene == excludedScene) continue;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null && data.renderType != CameraRenderType.Base) continue;
            if (cam.CompareTag("MainCamera")) return cam;
            if (fallback == null) fallback = cam;
        }
        return fallback;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }
    }

    private void OnLanguageChanged(int lang)
    {
        RefreshWindowOptions();
    }

    private void RefreshWindowOptions()
    {
        if (windowModeDropdown == null) return;
        int lang = PlayerPrefs.GetInt("Language", 0);
        windowModeDropdown.ClearOptions();
        windowModeDropdown.AddOptions(new List<string>
        {
            SimpleLocalization.Get("set.win_full", lang),
            SimpleLocalization.Get("set.win_windowed", lang)
        });
        windowModeDropdown.SetValueWithoutNotify(GetCurrentWindowModeIndex());
        windowModeDropdown.RefreshShownValue();
    }
}

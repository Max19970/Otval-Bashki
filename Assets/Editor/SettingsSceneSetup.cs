using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Создаёт сцену настроек на базе сцены меню (сохраняет 3D-фон, камеру и пост-эффекты),
/// добавляя поверх UI: язык, громкость, разрешение, режим окна.
/// Запуск: Unity -batchmode -executeMethod SettingsSceneSetup.Run
/// </summary>
public static class SettingsSceneSetup
{
    private const string MenuScenePath = "Assets/Scenes/Menu.unity";
    private const string SettingsScenePath = "Assets/Localization/Scenes/Settings.unity";
    private const string ShotPath = "C:/Users/maxsh/tmp_amy_ego/settings_scene.png";

    private static readonly Color BgColor = new Color(0.055f, 0.045f, 0.04f, 1f);
    private static readonly Color Cream = new Color(0.93f, 0.9f, 0.82f, 1f);
    private static readonly Color Dim = new Color(0.62f, 0.57f, 0.48f, 1f);
    private static readonly Color ControlBg = new Color(0.16f, 0.13f, 0.11f, 1f);

    public static void Run()
    {
        // 1. Копируем сцену меню — сохраняем 3D-фон, камеру и Global Volume (пост-эффекты)
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SettingsScenePath) != null)
            AssetDatabase.DeleteAsset(SettingsScenePath);
        AssetDatabase.CopyAsset(MenuScenePath, SettingsScenePath);
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.OpenScene(SettingsScenePath, OpenSceneMode.Single);

        // 2. Прячем старое меню (его Canvas)
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.gameObject.name == "Canvas") c.gameObject.SetActive(false);

        // 3. Расширяем существующую таблицу переводов
        var sl = Object.FindFirstObjectByType<SimpleLocalization>();
        if (sl == null) sl = new GameObject("Localization").AddComponent<SimpleLocalization>();
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.title", russian = "НАСТРОЙКИ", english = "SETTINGS" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.lang", russian = "Язык", english = "Language" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.volume", russian = "Общая громкость", english = "Master volume" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.music", russian = "Музыка", english = "Music" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.sfx", russian = "Эффекты", english = "Effects" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.res", russian = "Разрешение", english = "Resolution" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.window", russian = "Режим окна", english = "Window mode" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.continue", russian = "Продолжить", english = "Continue" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.hint", russian = "Настройки сохраняются автоматически", english = "Settings are saved automatically" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.win_full", russian = "Полный экран", english = "Fullscreen" });
        sl.translations.Add(new SimpleLocalization.Translation { key = "set.win_windowed", russian = "Оконный", english = "Windowed" });

        // 4. Новый Canvas для настроек
        var canvasGo = new GameObject("SettingsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Полупрозрачное затемнение поверх 3D-фона
        var bg = new GameObject("Dim", typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.025f, 0.86f);

        var title = MakeText(canvasGo.transform, "Title", "НАСТРОЙКИ", 96, new Vector2(0, 400), new Vector2(1200, 90), TextAlignmentOptions.Center, Cream);
        var titleLt = title.gameObject.AddComponent<LocalizedText>();
        titleLt.translationKey = "set.title";

        var res = DefaultResources();

        MakeLabel(canvasGo.transform, "LangLabel", "set.lang", "Язык", new Vector2(-420, 250));
        var langDdGo = TMP_DefaultControls.CreateDropdown(res);
        langDdGo.transform.SetParent(canvasGo.transform, false);
        langDdGo.name = "LanguageDropdown";
        SetRect(langDdGo, new Vector2(300, 250), new Vector2(420, 60));
        var langDd = langDdGo.GetComponent<TMP_Dropdown>();
        langDd.ClearOptions();
        langDd.AddOptions(new List<string> { "Русский", "English" });
        StyleDropdown(langDdGo);

        var lmGo = new GameObject("LanguageManager");
        var lm = lmGo.AddComponent<LanguageManager>();
        lm.languageDropdown = langDd;

        MakeLabel(canvasGo.transform, "VolLabel", "set.volume", "Общая громкость", new Vector2(-420, 150));
        var master = MakeSlider(canvasGo.transform, "MasterSlider", new Vector2(300, 150));
        MakeLabel(canvasGo.transform, "MusicLabel", "set.music", "Музыка", new Vector2(-420, 50));
        var music = MakeSlider(canvasGo.transform, "MusicSlider", new Vector2(300, 50));
        MakeLabel(canvasGo.transform, "SfxLabel", "set.sfx", "Эффекты", new Vector2(-420, -50));
        var sfx = MakeSlider(canvasGo.transform, "SfxSlider", new Vector2(300, -50));

        MakeLabel(canvasGo.transform, "ResLabel", "set.res", "Разрешение", new Vector2(-420, -170));
        var resDdGo = TMP_DefaultControls.CreateDropdown(res);
        resDdGo.transform.SetParent(canvasGo.transform, false);
        resDdGo.name = "ResolutionDropdown";
        SetRect(resDdGo, new Vector2(300, -170), new Vector2(420, 60));
        var resDdInit = resDdGo.GetComponent<TMP_Dropdown>();
        resDdInit.ClearOptions();
        resDdInit.AddOptions(new List<string> { "1920 × 1080" });
        StyleDropdown(resDdGo);

        MakeLabel(canvasGo.transform, "WinLabel", "set.window", "Режим окна", new Vector2(-420, -270));
        var winDdGo = TMP_DefaultControls.CreateDropdown(res);
        winDdGo.transform.SetParent(canvasGo.transform, false);
        winDdGo.name = "WindowModeDropdown";
        SetRect(winDdGo, new Vector2(300, -270), new Vector2(420, 60));
        var winDdInit = winDdGo.GetComponent<TMP_Dropdown>();
        winDdInit.ClearOptions();
        winDdInit.AddOptions(new List<string> { "Полный экран", "Оконный" });
        StyleDropdown(winDdGo);

        var btnGo = TMP_DefaultControls.CreateButton(res);
        btnGo.transform.SetParent(canvasGo.transform, false);
        btnGo.name = "ContinueButton";
        SetRect(btnGo, new Vector2(0, -420), new Vector2(420, 70));
        StyleButton(btnGo);
        var btn = btnGo.GetComponent<Button>();
        var btnLabel = btnGo.GetComponentInChildren<TextMeshProUGUI>();
        if (btnLabel != null)
        {
            btnLabel.text = "Продолжить";
            var btnLt = btnLabel.gameObject.AddComponent<LocalizedText>();
            btnLt.translationKey = "set.continue";
        }

        var hintT = MakeText(canvasGo.transform, "Hint", "Настройки сохраняются автоматически", 24, new Vector2(0, -500), new Vector2(1200, 30), TextAlignmentOptions.Center, Dim);
        var hintLt = hintT.gameObject.AddComponent<LocalizedText>();
        hintLt.translationKey = "set.hint";

        var ctrlGo = new GameObject("SettingsController");
        var ctrl = ctrlGo.AddComponent<SettingsSceneController>();
        ctrl.resolutionDropdown = resDdGo.GetComponent<TMP_Dropdown>();
        ctrl.windowModeDropdown = winDdGo.GetComponent<TMP_Dropdown>();
        ctrl.masterSlider = master;
        ctrl.musicSlider = music;
        ctrl.sfxSlider = sfx;
        ctrl.continueButton = btn;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();

        // 5. Порядок сцен: Settings первой
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == SettingsScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(SettingsScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        // 6. «Фикс» шрифтов: сохраняем сцену ещё раз с открытой сценой меню (иначе TMP-текст в capture битый)
        EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);
        EditorSceneManager.SaveScene(scene);

        CaptureScreenshot(SettingsScenePath, ShotPath);
        Debug.Log("SETTINGS_SCENE_DONE");
    }

    public static void CaptureOnly()
    {
        CaptureScreenshot(SettingsScenePath, "C:/Users/maxsh/tmp_amy_ego/settings_3d.png");
        Debug.Log("SETTINGS_CAPTURE_ONLY_DONE");
    }

    private static TMP_DefaultControls.Resources DefaultResources()
    {
        var r = new TMP_DefaultControls.Resources();
        r.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        r.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        r.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        r.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        r.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        r.dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        r.mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
        return r;
    }

    private static DefaultControls.Resources UIDefaultResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
    }

    private static void SetRect(GameObject go, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size,
        Vector2 pos, Vector2 sizeDelta, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = 0;
        t.fontSizeMax = size;
        t.alignment = align;
        t.color = color;
        t.text = text;
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        return t;
    }

    private static void MakeLabel(Transform parent, string name, string key, string ruText, Vector2 pos)
    {
        var t = MakeText(parent, name, ruText, 32, pos, new Vector2(540, 44), TextAlignmentOptions.Left, Cream);
        var lt = t.gameObject.AddComponent<LocalizedText>();
        lt.translationKey = key;
    }

    private static Slider MakeSlider(Transform parent, string name, Vector2 pos)
    {
        var go = DefaultControls.CreateSlider(UIDefaultResources());
        go.transform.SetParent(parent, false);
        go.name = name;
        SetRect(go, pos, new Vector2(420, 30));
        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        foreach (var img in go.GetComponentsInChildren<Image>(true))
        {
            var n = img.gameObject.name.ToLowerInvariant();
            if (n.Contains("background")) img.color = ControlBg;
            else if (n.Contains("fill")) img.color = Cream;
            else if (n.Contains("handle")) img.color = Cream;
        }
        return slider;
    }

    private static void StyleDropdown(GameObject ddGo)
    {
        var rootImg = ddGo.GetComponent<Image>();
        if (rootImg != null) rootImg.color = ControlBg;

        foreach (var t in ddGo.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            t.fontSize = 32;
            t.color = Cream;
        }
        foreach (var img in ddGo.GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject == ddGo) continue;
            if (img.name.Contains("Background") || img.name.Contains("Arrow")) img.color = Cream;
        }
    }

    private static void StyleButton(GameObject btnGo)
    {
        var img = btnGo.GetComponent<Image>();
        if (img != null) img.color = ControlBg;
        foreach (var t in btnGo.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            t.fontSize = 36;
            t.color = Cream;
        }
    }

    private static void CaptureScreenshot(string scenePath, string pngPath)
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.Log("SETTINGS_SCREENSHOT_NO_CAMERA"); return; }

            Canvas canvas = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.gameObject.name == "SettingsCanvas") canvas = c;
            if (canvas == null) { Debug.Log("SETTINGS_SCREENSHOT_NO_CANVAS"); return; }

            var oldMode = canvas.renderMode;
            var oldCam = canvas.worldCamera;
            var oldNear = cam.nearClipPlane;
            cam.nearClipPlane = 0.01f;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 0.05f;

            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            cam.nearClipPlane = oldNear;
            canvas.renderMode = oldMode;
            canvas.worldCamera = oldCam;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("SETTINGS_SCREENSHOT_SAVED " + pngPath);
        }
        catch (System.Exception e)
        {
            Debug.Log("SETTINGS_SCREENSHOT_FAILED " + e);
        }
    }
}

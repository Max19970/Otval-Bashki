using System;
using System.Collections.Generic;
using System.Linq;
using Otval.Dialogue;
using Otval.NPC;
using Otval.SceneLoading;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Full UI & localization setup pass:
///  - Imports localized EN logo/board/credits textures with crisp settings;
///  - Rebuilds PressStart2P-Regular SDF atlas to cover ASCII + Cyrillic + punctuation;
///  - Populates English translations on all 20 DialogueData assets;
///  - Wires LocalizedImage on Menu Icon and Credits.prefab;
///  - Wires LocalizedDecalTexture on Main 3D Board and EN client order templates;
///  - Localizes Loading.unity + replaces legacy StandaloneInputModule;
///  - Configures Settings.unity (pixel font, ScreenSpaceCamera planeDistance 1.0, dark dropdown popups)
///    and Main.unity PauseCanvas (localized, balanced layout avoiding screen center).
/// Run: Unity -batchmode -quit -executeMethod GameUiSetup.RunAll
/// </summary>
public static class GameUiSetup
{
    private const string MenuScene = "Assets/Scenes/Menu.unity";
    private const string SettingsScene = "Assets/Localization/Scenes/Settings.unity";
    private const string LoadingScene = "Assets/Scenes/Loading.unity";
    private const string MainScene = "Assets/Scenes/Main.unity";
    private const string CreditsPrefabPath = "Assets/UI/Credits.prefab";

    private const string FontAssetPath = "Assets/Fonts/Press_Start_2P/PressStart2P-Regular SDF.asset";
    private const string SourceTtfPath = "Assets/Fonts/Press_Start_2P/PressStart2P-Regular.ttf";

    private const string BoardRuTexPath = "Assets/Textures/Board_Signature.png";
    private const string BoardEnTexPath = "Assets/Textures/Board_Signature_EN.png";
    private const string MenuLogoRuPath = "Assets/Textures/Board_Signature 1.png";
    private const string MenuLogoEnPath = "Assets/Textures/Board_Signature_EN_UI.png";
    private const string CreditsRuPath = "Assets/Textures/Sprites/UI/Монтажная область 1.png";
    private const string CreditsEnPath = "Assets/Textures/Sprites/UI/Credits_EN.png";

    private static readonly Color Cream = new Color(0.93f, 0.90f, 0.82f, 1f);
    private static readonly Color ButtonBg = new Color(0.16f, 0.13f, 0.11f, 0.95f);
    private static readonly Color ButtonHover = new Color(0.29f, 0.23f, 0.19f, 0.98f);
    private static readonly Color ButtonPressed = new Color(0.10f, 0.08f, 0.07f, 1f);
    private static readonly Color DropdownPanelBg = new Color(0.11f, 0.09f, 0.08f, 0.98f);
    private static readonly Color ScrollbarBg = new Color(0.08f, 0.07f, 0.06f, 1f);
    private static readonly Color ScrollbarHandle = new Color(0.62f, 0.57f, 0.48f, 1f);

    public static void RunAll()
    {
        AssetDatabase.Refresh();
        ConfigureLocalizedTextures();
        RebuildPixelFontAtlas();
        LocalizeAllDialogues();
        SetupCreditsPrefab();
        SetupMenu();
        SetupSettings();
        SetupLoading();
        SetupMain();
        ApplyBuildOrder();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("GAME_UI_SETUP_DONE");
    }

    // ------------------------------------------------------------------ TEXTURE IMPORTS
    private static void ConfigureLocalizedTextures()
    {
        ConfigureSpriteImporter(BoardEnTexPath, FilterMode.Point, 2048, TextureImporterCompression.Uncompressed);
        ConfigureSpriteImporter(MenuLogoEnPath, FilterMode.Point, 2048, TextureImporterCompression.Uncompressed);
        ConfigureSpriteImporter(CreditsEnPath, FilterMode.Bilinear, 8192, TextureImporterCompression.CompressedHQ);
        Debug.Log("GameUiSetup: localized textures imported");
    }

    private static void ConfigureSpriteImporter(string path, FilterMode filterMode, int maxSize, TextureImporterCompression compression)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("GameUiSetup: texture not found at " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = filterMode;
        importer.maxTextureSize = maxSize;
        importer.textureCompression = compression;
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------ PIXEL FONT (LATIN + CYRILLIC + DIGITS)
    private static void RebuildPixelFontAtlas()
    {
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceTtfPath);
        if (fontAsset == null || sourceFont == null)
        {
            Debug.LogError("GameUiSetup: font asset or TTF missing!");
            return;
        }

        var so = new SerializedObject(fontAsset);
        so.FindProperty("m_SourceFontFile").objectReferenceValue = sourceFont;
        so.FindProperty("m_AtlasWidth").intValue = 1024;
        so.FindProperty("m_AtlasHeight").intValue = 1024;
        so.FindProperty("m_AtlasPadding").intValue = 5;
        so.FindProperty("m_AtlasRenderMode").intValue = (int)GlyphRenderMode.SDFAA;
        var faceInfoProp = so.FindProperty("m_FaceInfo");
        if (faceInfoProp != null)
        {
            var ptProp = faceInfoProp.FindPropertyRelative("m_PointSize");
            if (ptProp != null && ptProp.propertyType == SerializedPropertyType.Float && ptProp.floatValue > 48f)
                ptProp.floatValue = 48f;
            else if (ptProp != null && ptProp.propertyType == SerializedPropertyType.Integer && ptProp.intValue > 48)
                ptProp.intValue = 48;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = false;
        fontAsset.ClearFontAssetData(true);

        var chars = new List<char>();
        // Printable ASCII (space, digits, punctuation, A-Z, a-z)
        for (int c = 32; c <= 126; c++) chars.Add((char)c);
        // Cyrillic basic alphabet + Ё/ё
        chars.Add('\u0401'); // Ё
        chars.Add('\u0451'); // ё
        for (int c = 0x0410; c <= 0x044F; c++) chars.Add((char)c);
        // Common symbols used in UI and dialogues
        foreach (char extra in "…×—–«»№•“”‘’") chars.Add(extra);

        string charSet = new string(chars.Distinct().ToArray());
        bool addedAll = fontAsset.TryAddCharacters(charSet, out string missing);

        // Lock back to Static so Unity never strips/clears the baked atlas in player builds.
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        fontAsset.ReadFontAssetDefinition();

        if (fontAsset.atlasTexture != null)
        {
            EditorUtility.SetDirty(fontAsset.atlasTexture);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        Debug.Log($"GameUiSetup: font rebuilt addedAll={addedAll} missing='{missing}' " +
            $"hasA={fontAsset.HasCharacter('A')} has0={fontAsset.HasCharacter('0')} hasYa={fontAsset.HasCharacter('Я')} hasPct={fontAsset.HasCharacter('%')}");
    }

    // ------------------------------------------------------------------ ALL 20 DIALOGUES
    private static void LocalizeAllDialogues()
    {
        var map = new Dictionary<string, (string sp, string tx)[]>
        {
            ["Assets/DialogueSystem/Data/Day 1/IntroDialogue.asset"] = new[]
            {
                ("You", "My dream finally came true! I managed to open my very own coffee shop!"),
                ("You", "Now I can craft my own signature drinks that'll blow people's minds!"),
                ("You", "I'm gonna become the most famous barista in this whole neighborhood."),
                ("You", "Well then, time to get to work!"),
            },
            ["Assets/DialogueSystem/Data/Day 1/D2.asset"] = new[]
            {
                ("You", "Making regular coffee over and over is way too boring.\nI need to come up with something new!"),
                ("You", "Good thing I've got syrups right here for that!"),
            },
            ["Assets/DialogueSystem/Data/Day 1/D3.asset"] = new[]
            {
                ("You", "Hmmmm, lavender coffee actually turned out pretty tasty"),
                ("You", "…."),
                ("You", "……."),
                ("You", "Maybe I should try adding milk to it?"),
            },
            ["Assets/DialogueSystem/Data/Day 1/D4.asset"] = new[]
            {
                ("You", "WHOA!"),
                ("You", "SO GOOD"),
                ("You", "…."),
                ("You", "THIS IS DEFINITELY GONNA BE A HIT!!!"),
            },
            ["Assets/DialogueSystem/Data/ClientLavandaReaction.asset"] = new[]
            {
                ("You", "WHOA!"),
                ("You", "SO GOOD"),
                ("You", "…."),
                ("You", "I'M DEFINITELY COMING BACK HERE!"),
            },
            ["Assets/DialogueSystem/Data/Day 2/D5.asset"] = new[]
            {
                ("You", "(Oh, at least someone finally gets how good a lavender raf can be)"),
            },
            ["Assets/DialogueSystem/Data/Day 2/FirstLavenderRafServed.asset"] = new[]
            {
                ("CLIENT", "WHOA!"),
                ("CLIENT", "SO GOOD"),
                ("CLIENT", "…."),
                ("CLIENT", "I'M DEFINITELY COMING BACK HERE!"),
                ("YOU", "(Oh, at least someone finally gets how good a lavender raf can be)"),
            },
            ["Assets/DialogueSystem/Data/Final/D6.asset"] = new[]
            {
                ("You", "(Another one? Did they really like my drink THAT much?)"),
            },
            ["Assets/DialogueSystem/Data/Final/D7.asset"] = new[]
            {
                ("You", "(How many more… Do they not know any other drinks?)"),
            },
            ["Assets/DialogueSystem/Data/Final/D8.asset"] = new[]
            {
                ("You", "(Again? Why? Stop ordering it already!)"),
            },
            ["Assets/DialogueSystem/Data/Final/D9.asset"] = new[]
            {
                ("You", "(I'm so sick of this! I've got tons of other recipes, why do they ONLY order this one?!)"),
            },
            ["Assets/DialogueSystem/Data/Final/D10.asset"] = new[]
            {
                ("You", "(AAAAA, Stop it! You're driving me crazy! CRAZY!)"),
            },
            ["Assets/DialogueSystem/Data/Final/D11.asset"] = new[]
            {
                ("You", "(STOP IT! I CAN'T TAKE THIS ANYMORE)"),
            },
            ["Assets/DialogueSystem/Data/Final/D12.asset"] = new[]
            {
                ("You", "(%\"#?!%#\";!\"*!%:#\"(?!(*)"),
            },
            ["Assets/DialogueSystem/Data/Final/D13.asset"] = new[]
            {
                ("You", "just."),
                ("You", "Stop it."),
                ("You", "i…"),
                ("You", "i…"),
                ("You", "H a t e  y o u…."),
            },
            ["Assets/DialogueSystem/Data/Final/D14.asset"] = new[]
            {
                ("You", "...."),
            },
            ["Assets/DialogueSystem/Data/Final/RafBreakdownFinalThought.asset"] = new[]
            {
                ("YOU", "(STOP IT! I CAN'T TAKE THIS ANYMORE)"),
                ("YOU", "(%\"#?!%#\";!\"*!%:#\"(?!(*)"),
                ("YOU", "just."),
                ("YOU", "Stop it."),
                ("YOU", "i…"),
                ("YOU", "i…"),
                ("YOU", "H a t e  y o u…."),
                ("YOU", "...."),
            },
            ["Assets/DialogueSystem/Data/Final/FinalDialogue1.asset"] = new[]
            {
                ("CLIENT", "Hi! U-uh… Could I get a… Lavender raf?"),
                ("YOU", "W.. We.. Welcome! Wouldn't you maybe like to try a different drink? We have such a huge selection!"),
                ("CLIENT", "Huh?? I told you lavender raf, hurry up and make it! I don't want your other stupid drinks"),
                ("YOU", "Y… Yes… Sorry, coming right up))"),
            },
            ["Assets/DialogueSystem/Data/Final/FinalDialogue2.asset"] = new[]
            {
                ("YOU", "...."),
                ("CLIENT", "Well?? Hand it over!"),
                ("YOU", ".........."),
            },
            ["Assets/DialogueSystem/Data/Final/FinalDialogue3.asset"] = new[]
            {
                ("CLIENT", "Hi! U-uh… Could I get a… Lavender raf?"),
                ("YOU", "W.. We.. Welcome! Wouldn't you maybe like to try a different drink? We have such a huge selection!"),
                ("CLIENT", "Huh?? I told you lavender raf, hurry up and make it! I don't want your other stupid drinks"),
                ("YOU", "Y… Yes… Sorry, coming right up))"),
                ("YOU", "(....)"),
                ("YOU", "(..........)"),
                ("YOU", "(welp)"),
            },
            ["Assets/DialogueSystem/Data/Final/FinalCutsceneDialogue.asset"] = new[]
            {
                ("YOU", "Don't wanna leave a tip??\nAHAHAHAH\nDO YA???\nAHAHAHAHAHAHAHAHAHA\nCOME AGAIN TO COFFEE SHOP MIND BLOWN"),
                ("YOU", "....."),
                ("YOU", "Huh..?"),
                ("YOU", "....Wait…"),
                ("YOU", "Did I kill him?"),
                ("YOU", "Ha…. Haa….."),
                ("YOU", "I'm dreaming…."),
                ("YOU", "....."),
                ("YOU", "I'm just tired"),
                ("YOU", "Mom, I'm sorry… I didn't… I didn't mean to become like this…"),
            },
        };

        int updated = 0;
        foreach (var kv in map)
        {
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>(kv.Key);
            if (data == null)
            {
                Debug.LogWarning("GameUiSetup: missing DialogueData " + kv.Key);
                continue;
            }

            var so = new SerializedObject(data);
            var linesProp = so.FindProperty("lines");
            if (linesProp == null || linesProp.arraySize != kv.Value.Length)
            {
                Debug.LogWarning($"GameUiSetup: line count mismatch on {kv.Key} (asset={linesProp?.arraySize}, expected={kv.Value.Length})");
                continue;
            }

            for (int i = 0; i < kv.Value.Length; i++)
            {
                var elem = linesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("englishSpeakerName").stringValue = kv.Value[i].sp;
                elem.FindPropertyRelative("englishText").stringValue = kv.Value[i].tx;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            updated++;
        }

        Debug.Log($"GameUiSetup: localized {updated}/{map.Count} DialogueData assets");
    }

    // ------------------------------------------------------------------ CREDITS PREFAB
    private static void SetupCreditsPrefab()
    {
        var ruSprite = LoadSprite(CreditsRuPath);
        var enSprite = LoadSprite(CreditsEnPath);
        if (ruSprite == null || enSprite == null)
        {
            Debug.LogWarning($"GameUiSetup: Credits sprites missing (ru={ruSprite != null}, en={enSprite != null})");
            return;
        }

        using (var scope = new PrefabUtility.EditPrefabContentsScope(CreditsPrefabPath))
        {
            var root = scope.prefabContentsRoot;
            var imgTransform = root.transform.Find("CreditsIMG");
            if (imgTransform != null)
            {
                var locImg = imgTransform.GetComponent<LocalizedImage>();
                if (locImg == null) locImg = imgTransform.gameObject.AddComponent<LocalizedImage>();
                locImg.russianSprite = ruSprite;
                locImg.englishSprite = enSprite;
            }
        }
        Debug.Log("GameUiSetup: Credits.prefab localized");
    }

    // ------------------------------------------------------------------ MENU
    private static void SetupMenu()
    {
        var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        var sl = UnityEngine.Object.FindAnyObjectByType<SimpleLocalization>();
        if (sl != null) AddTranslation(sl, "menu.settings", "Настройки", "Settings");

        var canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");

        // Localize menu title logo Icon
        var icon = canvas.transform.Find("MainMenuUI/Menu/Icon");
        if (icon != null)
        {
            var locImg = icon.GetComponent<LocalizedImage>();
            if (locImg == null) locImg = icon.gameObject.AddComponent<LocalizedImage>();
            locImg.russianSprite = LoadSprite(MenuLogoRuPath);
            locImg.englishSprite = LoadSprite(MenuLogoEnPath);
        }

        var buttons = canvas.transform.Find("MainMenuUI/Menu/Buttons");
        if (buttons == null) { Debug.LogError("GameUiSetup: Buttons not found"); return; }

        var existingSettings = buttons.Find("SettingsButton");
        if (existingSettings == null)
        {
            var exit = buttons.Find("ExitButton");
            var dup = UnityEngine.Object.Instantiate(exit.gameObject, exit.parent);
            dup.name = "SettingsButton";
            existingSettings = dup.transform;
        }

        existingSettings.SetSiblingIndex(1); // Играть, Настройки, Авторы, Выход

        var tmp = existingSettings.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            if (font != null) tmp.font = font;
            tmp.text = "Настройки";
            var lt = tmp.GetComponent<LocalizedText>();
            if (lt == null) lt = tmp.gameObject.AddComponent<LocalizedText>();
            lt.translationKey = "menu.settings";
        }

        var btn = existingSettings.GetComponent<Button>();
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        var mainMenu = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
        UnityEventTools.AddPersistentListener(btn.onClick, mainMenu.OpenSettings);

        // Wire existing Credits prefab instance in Menu.unity to MainMenu.creditsScreenObject
        var creditsScreen = UnityEngine.Object.FindAnyObjectByType<CreditsScreen>(FindObjectsInactive.Include);
        if (mainMenu != null && creditsScreen != null)
        {
            var menuSo = new SerializedObject(mainMenu);
            menuSo.FindProperty("creditsScreenObject").objectReferenceValue = creditsScreen.gameObject;
            menuSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GameUiSetup: menu done");
    }

    // ------------------------------------------------------------------ SETTINGS
    private static void SetupSettings()
    {
        var scene = EditorSceneManager.OpenScene(SettingsScene, OpenSceneMode.Single);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        int uiLayer = ResolveUiLayer();

        var sl = UnityEngine.Object.FindAnyObjectByType<SimpleLocalization>();
        if (sl != null) AddTranslation(sl, "menu.settings", "Настройки", "Settings");

        var canvasGo = GameObject.Find("SettingsCanvas");
        SetLayerRecursively(canvasGo, uiLayer);

        var canvas = canvasGo.GetComponent<Canvas>();
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        var cam = Camera.main;
        if (cam != null)
        {
            cam.nearClipPlane = 0.01f;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 10;
        }

        foreach (var t in canvasGo.GetComponentsInChildren<TMP_Text>(true))
        {
            if (font != null) t.font = font;

            if (!t.enableAutoSizing)
            {
                t.fontSizeMax = t.fontSize;
                t.fontSizeMin = 6f;
                t.enableAutoSizing = true;
            }
        }

        foreach (var dd in canvasGo.GetComponentsInChildren<TMP_Dropdown>(true))
        {
            StyleDropdownPopup(dd, font);
        }

        var continueBtn = canvasGo.transform.Find("ContinueButton")?.GetComponent<Button>();
        if (continueBtn != null)
        {
            StyleButtonColors(continueBtn);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GameUiSetup: settings done");
    }

    // ------------------------------------------------------------------ LOADING
    private static void SetupLoading()
    {
        var scene = EditorSceneManager.OpenScene(LoadingScene, OpenSceneMode.Single);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es != null)
        {
            var legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);

            var uiModule = es.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null) uiModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        var view = UnityEngine.Object.FindAnyObjectByType<LoadingScreenView>();
        if (view != null)
        {
            var so = new SerializedObject(view);
            so.FindProperty("statusFormat").stringValue = "Loading {0}%";
            so.FindProperty("russianStatusFormat").stringValue = "Загрузка {0}%";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var loadingLabel = GameObject.Find("LoadingText")?.GetComponent<TextMeshProUGUI>();
        if (loadingLabel != null)
        {
            if (font != null) loadingLabel.font = font;
            loadingLabel.enableAutoSizing = true;
            loadingLabel.fontSizeMin = 12f;
            loadingLabel.fontSizeMax = 44f;
            loadingLabel.text = "Загрузка 0%";
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GameUiSetup: loading done");
    }

    // ------------------------------------------------------------------ MAIN (PAUSE + 3D BOARD + ORDERS)
    private static void SetupMain()
    {
        var scene = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        int uiLayer = ResolveUiLayer();

        // 1. Localize 3D coffee shop signboard decal
        var board = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Board");
        if (board != null)
        {
            var projector = board.GetComponentInChildren<DecalProjector>(true);
            if (projector != null)
            {
                var locDecal = projector.GetComponent<LocalizedDecalTexture>();
                if (locDecal == null) locDecal = projector.gameObject.AddComponent<LocalizedDecalTexture>();
                locDecal.russianTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(BoardRuTexPath);
                locDecal.englishTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(BoardEnTexPath);
            }
        }

        // 2. Ensure English client order templates & drink names are serialized on ClientStoryDialogueDirector
        var storyDirector = UnityEngine.Object.FindAnyObjectByType<ClientStoryDialogueDirector>();
        if (storyDirector != null)
        {
            var dso = new SerializedObject(storyDirector);
            dso.FindProperty("englishClientSpeakerName").stringValue = "CLIENT";
            SetStringArray(dso.FindProperty("englishOrderLineTemplates"), new[]
            {
                "Hello! Could I please get a {0}?",
                "Good day. One {0}, please.",
                "Heyyy))), hook me up with a {0}",
                "Yo man, pour me a {0}"
            });
            SetStringArray(dso.FindProperty("englishDrinkNames"), new[]
            {
                "Regular coffee",
                "Coffee with milk",
                "Vanilla coffee",
                "Mint coffee",
                "Lavender coffee",
                "Vanilla raf",
                "Mint raf",
                "Lavender raf"
            });
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        // 3. Ensure Main has SimpleLocalization with pause.* keys
        var sl = UnityEngine.Object.FindAnyObjectByType<SimpleLocalization>();
        if (sl == null)
        {
            var locGo = new GameObject("Localization");
            sl = locGo.AddComponent<SimpleLocalization>();
        }
        AddTranslation(sl, "pause.title", "ПАУЗА", "PAUSE");
        AddTranslation(sl, "pause.resume", "Продолжить", "Resume");
        AddTranslation(sl, "pause.settings", "Настройки", "Settings");
        AddTranslation(sl, "pause.menu", "Выйти в меню", "Main Menu");
        AddTranslation(sl, "pause.quit", "Выйти из игры", "Quit Game");

        // 4. Rebuild PauseCanvas
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "PauseCanvas");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var canvasGo = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(CanvasGroup));
        panel.transform.SetParent(canvasGo.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dimGo.transform.SetParent(panel.transform, false);
        var drt = dimGo.GetComponent<RectTransform>();
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
        var dim = dimGo.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.72f);
        dim.raycastTarget = true;

        var title = MakeText(panel.transform, "Title", "ПАУЗА", font, 72f, new Vector2(0f, 270f), new Vector2(1000f, 110f));
        AttachLocalizedText(title.gameObject, "pause.title");

        var resume = MakeButton(panel.transform, "ResumeButton", "Продолжить", "pause.resume", font, new Vector2(0f, 144f));
        var settings = MakeButton(panel.transform, "SettingsButton", "Настройки", "pause.settings", font, new Vector2(0f, 48f));
        var toMenu = MakeButton(panel.transform, "MenuButton", "Выйти в меню", "pause.menu", font, new Vector2(0f, -48f));
        var quit = MakeButton(panel.transform, "QuitButton", "Выйти из игры", "pause.quit", font, new Vector2(0f, -144f));

        SetLayerRecursively(canvasGo, uiLayer);

        var pauseMenu = canvasGo.AddComponent<PauseMenu>();
        var so = new SerializedObject(pauseMenu);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("resumeButton").objectReferenceValue = resume;
        so.FindProperty("settingsButton").objectReferenceValue = settings;
        so.FindProperty("menuButton").objectReferenceValue = toMenu;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        var lockObj = UnityEngine.Object.FindAnyObjectByType<Otval.Cutscenes.PlayerControlLock>();
        if (lockObj != null) so.FindProperty("playerControlLock").objectReferenceValue = lockObj;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("GameUiSetup: main done");
    }

    // ------------------------------------------------------------------ HELPERS
    private static Sprite LoadSprite(string path)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp != null) return sp;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    private static void SetStringArray(SerializedProperty prop, string[] values)
    {
        if (prop == null) return;
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    private static void StyleDropdownPopup(TMP_Dropdown dd, TMP_FontAsset font)
    {
        if (dd == null || dd.template == null) return;

        var templateRt = dd.template;
        templateRt.sizeDelta = new Vector2(templateRt.sizeDelta.x, 220f);
        var templateImg = templateRt.GetComponent<Image>();
        if (templateImg != null) templateImg.color = DropdownPanelBg;

        var content = templateRt.Find("Viewport/Content") as RectTransform;
        if (content != null) content.sizeDelta = new Vector2(content.sizeDelta.x, 48f);

        var item = templateRt.Find("Viewport/Content/Item") as RectTransform;
        if (item != null)
        {
            item.sizeDelta = new Vector2(item.sizeDelta.x, 44f);
            var toggle = item.GetComponent<Toggle>();
            var itemBg = item.Find("Item Background")?.GetComponent<Image>();
            if (itemBg != null)
            {
                itemBg.color = Color.white;
                if (toggle != null)
                {
                    toggle.targetGraphic = itemBg;
                    var cb = toggle.colors;
                    cb.normalColor = ButtonBg;
                    cb.highlightedColor = ButtonHover;
                    cb.pressedColor = ButtonPressed;
                    cb.selectedColor = ButtonHover;
                    cb.colorMultiplier = 1f;
                    toggle.colors = cb;
                }
            }

            var checkmark = item.Find("Item Checkmark")?.GetComponent<Image>();
            if (checkmark != null) checkmark.color = Cream;

            var itemLabel = item.Find("Item Label")?.GetComponent<TextMeshProUGUI>();
            if (itemLabel != null)
            {
                if (font != null) itemLabel.font = font;
                itemLabel.color = Cream;
                itemLabel.enableAutoSizing = true;
                itemLabel.fontSizeMin = 6f;
                itemLabel.fontSizeMax = 26f;
                var lrt = itemLabel.rectTransform;
                lrt.offsetMin = new Vector2(34f, 4f);
                lrt.offsetMax = new Vector2(-12f, -4f);
            }
        }

        var scrollbarImg = templateRt.Find("Scrollbar")?.GetComponent<Image>();
        if (scrollbarImg != null) scrollbarImg.color = ScrollbarBg;

        var handleImg = templateRt.Find("Scrollbar/Sliding Area/Handle")?.GetComponent<Image>();
        if (handleImg != null) handleImg.color = ScrollbarHandle;
    }

    private static void StyleButtonColors(Button btn)
    {
        var img = btn.GetComponent<Image>();
        if (img != null) img.color = Color.white;
        var cb = btn.colors;
        cb.normalColor = ButtonBg;
        cb.highlightedColor = ButtonHover;
        cb.pressedColor = ButtonPressed;
        cb.selectedColor = ButtonHover;
        cb.colorMultiplier = 1f;
        btn.colors = cb;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string text, TMP_FontAsset font,
        float size, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Cream;
        tmp.raycastTarget = false;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 6f;
        tmp.fontSizeMax = size;
        return tmp;
    }

    private static Button MakeButton(Transform parent, string name, string label, string locKey, TMP_FontAsset font, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(560f, 68f);
        rt.anchoredPosition = pos;

        var img = go.GetComponent<Image>();
        img.color = Color.white;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        StyleButtonColors(btn);

        var txt = MakeText(go.transform, "Text (TMP)", label, font, 28f, Vector2.zero, new Vector2(560f, 68f));
        AttachLocalizedText(txt.gameObject, locKey);
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16f, 6f);
        trt.offsetMax = new Vector2(-16f, -6f);

        return btn;
    }

    private static void AttachLocalizedText(GameObject go, string key)
    {
        var lt = go.GetComponent<LocalizedText>();
        if (lt == null) lt = go.AddComponent<LocalizedText>();
        lt.translationKey = key;
    }

    private static void AddTranslation(SimpleLocalization sl, string key, string ru, string en)
    {
        if (sl.translations.Any(t => t.key == key)) return;
        sl.translations.Add(new SimpleLocalization.Translation { key = key, russian = ru, english = en });
    }

    private static int ResolveUiLayer()
    {
        int layer = LayerMask.NameToLayer("UI");
        return layer >= 0 ? layer : 5;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
            SetLayerRecursively(t.GetChild(i).gameObject, layer);
    }

    private static void ApplyBuildOrder()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(SettingsScene, true),
            new EditorBuildSettingsScene(LoadingScene, true),
            new EditorBuildSettingsScene(MainScene, true),
        };
        Debug.Log("GameUiSetup: build order applied");
    }
}

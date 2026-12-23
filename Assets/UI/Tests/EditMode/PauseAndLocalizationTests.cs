using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Otval.Cutscenes;
using Otval.Dialogue;
using Otval.Dialogue.Integration;
using Otval.Events;
using Otval.Interaction;
using Otval.Player;
using Otval.SceneLoading;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Otval.UI.Tests
{
    public sealed class PauseAndLocalizationTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameLanguage.SetForTests(null);
        }

        [Test]
        public void SimpleLocalizationMergesAdditiveTranslationsWithoutDroppingHostKeys()
        {
            Type slType = Type.GetType("SimpleLocalization, Assembly-CSharp");
            Assert.That(slType, Is.Not.Null);
            Type entryType = slType.GetNestedType("Translation");
            Assert.That(entryType, Is.Not.Null);

            var hostGo = new GameObject("HostLoc");
            var overlayGo = new GameObject("OverlayLoc");

            try
            {
                hostGo.SetActive(false);
                overlayGo.SetActive(false);

                Component host = hostGo.AddComponent(slType);
                AddTranslation(host, entryType, "pause.title", "ПАУЗА", "PAUSE");

                Component overlay = overlayGo.AddComponent(slType);
                AddTranslation(overlay, entryType, "set.title", "НАСТРОЙКИ", "SETTINGS");

                hostGo.SetActive(true);
                overlayGo.SetActive(true);

                InvokeNonPublic(host, "Awake");
                InvokeNonPublic(overlay, "Awake");

                MethodInfo getMethod = slType.GetMethod("Get", BindingFlags.Public | BindingFlags.Static);
                Assert.That(getMethod.Invoke(null, new object[] { "pause.title", 0 }), Is.EqualTo("ПАУЗА"));
                Assert.That(getMethod.Invoke(null, new object[] { "pause.title", 1 }), Is.EqualTo("PAUSE"));
                Assert.That(getMethod.Invoke(null, new object[] { "set.title", 0 }), Is.EqualTo("НАСТРОЙКИ"));
                Assert.That(getMethod.Invoke(null, new object[] { "set.title", 1 }), Is.EqualTo("SETTINGS"));
            }
            finally
            {
                if (overlayGo != null) UnityEngine.Object.DestroyImmediate(overlayGo);
                if (hostGo != null) UnityEngine.Object.DestroyImmediate(hostGo);
            }
        }

        [Test]
        public void PauseAndResumeDuringActiveDialogueKeepsPlayerLockedUntilDialogueEnds()
        {
            Type pauseType = Type.GetType("PauseMenu, Assembly-CSharp");
            Assert.That(pauseType, Is.Not.Null);

            var player = new GameObject("Player");
            var cam = new GameObject("Cam");
            var interactorGo = new GameObject("Interactor");
            var pauseRoot = new GameObject("PauseRoot");
            var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(pauseRoot.transform, false);

            try
            {
                var fpc = player.AddComponent<FirstPersonController>();
                var fpcCam = cam.AddComponent<FirstPersonCameraController>();
                var interactor = interactorGo.AddComponent<PlayerInteractor>();
                var controlLock = player.AddComponent<PlayerControlLock>();
                controlLock.SetReferencesForTests(fpc, fpcCam, interactor);

                var dialogueBlocker = player.AddComponent<PlayerDialogueBlocker>();
                SetField(dialogueBlocker, "playerControlLock", controlLock);
                SetField(dialogueBlocker, "playerController", fpc);
                SetField(dialogueBlocker, "cameraController", fpcCam);

                Component pauseMenu = pauseRoot.AddComponent(pauseType);
                SetField(pauseMenu, "panel", panel);
                SetField(pauseMenu, "playerControlLock", controlLock);

                // Start dialogue lock
                InvokeNonPublic(dialogueBlocker, "BlockPlayer");
                Assert.That(controlLock.IsLocked, Is.True);
                Assert.That(fpc.IsInputBlocked, Is.True);

                // Pause during dialogue
                pauseType.GetMethod("Pause").Invoke(pauseMenu, null);
                Assert.That(Time.timeScale, Is.EqualTo(0f));
                Assert.That(panel.activeSelf, Is.True);
                Assert.That(panel.GetComponent<CanvasGroup>().interactable, Is.False,
                    "PausePanel buttons must start non-interactable on the opening frame to prevent accidental center clicks.");

                // Resume while dialogue is still active -> player must remain locked for dialogue
                pauseType.GetMethod("Resume").Invoke(pauseMenu, null);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                Assert.That(panel.activeSelf, Is.False);
                Assert.That(controlLock.IsLocked, Is.True);
                Assert.That(fpc.IsInputBlocked, Is.True);
                Assert.That(fpcCam.IsLookBlocked, Is.True);

                // End dialogue -> player is finally unlocked
                InvokeNonPublic(dialogueBlocker, "UnblockPlayer");
                Assert.That(controlLock.IsLocked, Is.False);
                Assert.That(fpc.IsInputBlocked, Is.False);
                Assert.That(fpcCam.IsLookBlocked, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pauseRoot);
                UnityEngine.Object.DestroyImmediate(interactorGo);
                UnityEngine.Object.DestroyImmediate(cam);
                UnityEngine.Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void LoadingSceneUsesInputSystemUiModuleWithoutLegacyStandaloneModule()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Loading.unity", OpenSceneMode.Single);
            var standalone = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<StandaloneInputModule>(true))
                .ToArray();
            var modern = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<InputSystemUIInputModule>(true))
                .ToArray();

            Assert.That(standalone, Is.Empty, "Loading.unity must not contain legacy StandaloneInputModule.");
            Assert.That(modern.Length, Is.GreaterThanOrEqualTo(1), "Loading.unity should use InputSystemUIInputModule.");
        }

        [Test]
        public void MainPauseMenuHasNoButtonAtExactScreenCenter()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var pauseCanvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "PauseCanvas");
            Assert.That(pauseCanvas, Is.Not.Null, "PauseCanvas missing in Main.unity");

            var buttons = pauseCanvas.GetComponentsInChildren<Button>(true);
            Assert.That(buttons.Length, Is.EqualTo(4), "PauseCanvas should have 4 buttons.");

            foreach (var btn in buttons)
            {
                var rt = btn.GetComponent<RectTransform>();
                float minX = rt.anchoredPosition.x - rt.sizeDelta.x * 0.5f;
                float maxX = rt.anchoredPosition.x + rt.sizeDelta.x * 0.5f;
                float minY = rt.anchoredPosition.y - rt.sizeDelta.y * 0.5f;
                float maxY = rt.anchoredPosition.y + rt.sizeDelta.y * 0.5f;
                bool overlapsCenter = minX <= 0f && maxX >= 0f && minY <= 0f && maxY >= 0f;
                Assert.That(overlapsCenter, Is.False,
                    $"Pause button '{btn.name}' overlaps screen center (0, 0) where the unlocked cursor spawns.");
            }
        }

        [Test]
        public void SettingsCanvasUsesScreenSpaceCameraAtSafePlaneDistanceOnUiLayer()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Localization/Scenes/Settings.unity", OpenSceneMode.Single);
            var canvasGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "SettingsCanvas");
            Assert.That(canvasGo, Is.Not.Null);

            var canvas = canvasGo.GetComponent<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
            Assert.That(canvas.worldCamera, Is.Not.Null);
            Assert.That(canvas.planeDistance, Is.GreaterThanOrEqualTo(0.9f));
            Assert.That(canvasGo.layer, Is.EqualTo(LayerMask.NameToLayer("UI")));
        }

        [Test]
        public void PixelFontAtlasContainsLatinDigitsAndCyrillicGlyphs()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/Press_Start_2P/PressStart2P-Regular SDF.asset");
            Assert.That(font, Is.Not.Null);
            Assert.That(font.HasCharacter('A'), Is.True, "Missing Latin uppercase 'A'");
            Assert.That(font.HasCharacter('z'), Is.True, "Missing Latin lowercase 'z'");
            Assert.That(font.HasCharacter('0'), Is.True, "Missing digit '0'");
            Assert.That(font.HasCharacter('%'), Is.True, "Missing '%' symbol");
            Assert.That(font.HasCharacter('Я'), Is.True, "Missing Cyrillic 'Я'");
            Assert.That(font.HasCharacter('ё'), Is.True, "Missing Cyrillic 'ё'");
        }

        [Test]
        public void AllDialogueAssetsHaveEnglishTranslationsPopulated()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueData", new[] { "Assets/DialogueSystem/Data" });
            Assert.That(guids.Length, Is.GreaterThanOrEqualTo(20));

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
                Assert.That(data, Is.Not.Null, path);
                for (int i = 0; i < data.LineCount; i++)
                {
                    var line = data.GetLine(i);
                    Assert.That(string.IsNullOrWhiteSpace(line.englishSpeakerName), Is.False, $"{path}[{i}] missing englishSpeakerName");
                    Assert.That(string.IsNullOrWhiteSpace(line.englishText), Is.False, $"{path}[{i}] missing englishText");
                }
            }
        }

        [Test]
        public void LoadingScreenViewSwitchesStatusTextBetweenRussianAndEnglish()
        {
            var go = new GameObject("LoadingViewTest");
            var labelGo = new GameObject("Label");
            try
            {
                var label = labelGo.AddComponent<TextMeshProUGUI>();
                var view = go.AddComponent<LoadingScreenView>();
                SetField(view, "statusLabel", label);

                GameLanguage.SetForTests(GameLanguage.Russian);
                view.SetProgress(0.5f);
                Assert.That(label.text, Is.EqualTo("Загрузка 50%"));

                GameLanguage.SetForTests(GameLanguage.English);
                view.SetProgress(0.75f);
                Assert.That(label.text, Is.EqualTo("Loading 75%"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(labelGo);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MenuIconCreditsPrefabAndMainBoardHaveLocalizedTexturesWired()
        {
            var creditsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Credits.prefab");
            Assert.That(creditsPrefab, Is.Not.Null);
            var creditsImg = creditsPrefab.transform.Find("CreditsIMG");
            Assert.That(creditsImg, Is.Not.Null);
            Type locImgType = Type.GetType("LocalizedImage, Assembly-CSharp");
            Assert.That(locImgType, Is.Not.Null);
            var creditsLoc = creditsImg.GetComponent(locImgType);
            Assert.That(creditsLoc, Is.Not.Null, "CreditsIMG should have LocalizedImage.");
            Assert.That(locImgType.GetField("russianSprite").GetValue(creditsLoc), Is.Not.Null);
            Assert.That(locImgType.GetField("englishSprite").GetValue(creditsLoc), Is.Not.Null);

            var menuScene = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity", OpenSceneMode.Single);
            var menuIcon = menuScene.GetRootGameObjects().First(g => g.name == "Canvas").transform.Find("MainMenuUI/Menu/Icon");
            var iconLoc = menuIcon.GetComponent(locImgType);
            Assert.That(iconLoc, Is.Not.Null, "Menu Icon should have LocalizedImage.");
            Assert.That(locImgType.GetField("englishSprite").GetValue(iconLoc), Is.Not.Null);

            var mainScene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Type locDecalType = Type.GetType("LocalizedDecalTexture, Assembly-CSharp");
            Assert.That(locDecalType, Is.Not.Null);
            var board = mainScene.GetRootGameObjects().First(g => g.name == "Board");
            var decalLoc = board.GetComponentInChildren(locDecalType, true);
            Assert.That(decalLoc, Is.Not.Null, "Main Board DecalProjector should have LocalizedDecalTexture.");
            Assert.That(locDecalType.GetField("englishTexture").GetValue(decalLoc), Is.Not.Null);
        }

        private static void AddTranslation(Component sl, Type entryType, string key, string ru, string en)
        {
            var list = (IList)sl.GetType().GetField("translations").GetValue(sl);
            var entry = Activator.CreateInstance(entryType);
            entryType.GetField("key").SetValue(entry, key);
            entryType.GetField("russian").SetValue(entry, ru);
            entryType.GetField("english").SetValue(entry, en);
            list.Add(entry);
        }

        private static void SetField(object target, string name, object value)
        {
            var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(f, Is.Not.Null, $"Field '{name}' not found on {target.GetType().Name}");
            f.SetValue(target, value);
        }

        private static void InvokeNonPublic(object target, string method)
        {
            var m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(m, Is.Not.Null, $"Method '{method}' not found on {target.GetType().Name}");
            m.Invoke(target, null);
        }
    }
}

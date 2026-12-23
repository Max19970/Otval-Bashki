using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Otval.SceneLoading.Editor
{
    public static class SceneLoadingSetupUtility
    {
        private const string LoadingScenePath = "Assets/Scenes/Loading.unity";
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";
        private const string MainScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Otval/Scene Loading/Setup Scenes")]
        public static void SetupScenesFromMenu()
        {
            Debug.Log(SetupScenes());
        }

        public static string SetupScenes()
        {
            CreateLoadingScene();
            UpdateBuildSettings();
            WireMenuPlayButton();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Scene loading setup complete.";
        }

        private static void CreateLoadingScene()
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Loading";

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.025f, 0.02f, 1f);

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObject = new GameObject("LoadingCanvas", typeof(RectTransform));
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObject.AddComponent<GraphicRaycaster>();

            AddBackground(canvasObject.transform);
            TextMeshProUGUI label = AddLoadingLabel(canvasObject.transform);
            Slider slider = AddProgressSlider(canvasObject.transform);

            LoadingScreenView view = CreateLoadingView(canvasObject.transform, slider, label);
            CreateLoadingController(view);

            EditorSceneManager.SaveScene(scene, LoadingScenePath);
        }

        private static void AddBackground(Transform parent)
        {
            GameObject background = new GameObject("Background", typeof(RectTransform));
            background.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)background.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = background.AddComponent<Image>();
            image.color = new Color(0.03f, 0.025f, 0.02f, 1f);
        }

        private static TextMeshProUGUI AddLoadingLabel(Transform parent)
        {
            GameObject labelObject = new GameObject("LoadingText", typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)labelObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 70f);
            rect.sizeDelta = new Vector2(900f, 120f);

            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = "Loading 0%";
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 44f;
            label.color = new Color(0.96f, 0.88f, 0.68f, 1f);
            return label;
        }

        private static Slider AddProgressSlider(Transform parent)
        {
            GameObject sliderObject = new GameObject("ProgressBar", typeof(RectTransform));
            sliderObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)sliderObject.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -10f);
            rect.sizeDelta = new Vector2(720f, 32f);

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.transition = Selectable.Transition.None;

            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(sliderObject.transform, false);
            RectTransform fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.96f, 0.68f, 0.24f, 1f);

            slider.fillRect = fillRect;
            slider.targetGraphic = fillImage;
            return slider;
        }

        private static LoadingScreenView CreateLoadingView(Transform parent, Slider slider, TextMeshProUGUI label)
        {
            GameObject viewObject = new GameObject("LoadingScreenView");
            viewObject.transform.SetParent(parent, false);
            LoadingScreenView view = viewObject.AddComponent<LoadingScreenView>();
            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("progressSlider").objectReferenceValue = slider;
            serializedView.FindProperty("statusLabel").objectReferenceValue = label;
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void CreateLoadingController(LoadingScreenView view)
        {
            GameObject controllerObject = new GameObject("LoadingSceneController");
            LoadingSceneController controller = controllerObject.AddComponent<LoadingSceneController>();
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("loadingScreenView").objectReferenceValue = view;
            serializedController.FindProperty("fallbackSceneName").stringValue = "Menu";
            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(LoadingScenePath, true),
                new EditorBuildSettingsScene(MainScenePath, true),
            };
        }

        private static void WireMenuPlayButton()
        {
            Scene menuScene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            GameObject playButtonObject = menuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(child => child.gameObject)
                .FirstOrDefault(gameObject => gameObject.name == "PlayButton");

            if (playButtonObject == null)
            {
                throw new InvalidOperationException("PlayButton was not found in the Menu scene.");
            }

            if (!playButtonObject.TryGetComponent(out SceneTransitionButton transitionButton))
            {
                transitionButton = playButtonObject.AddComponent<SceneTransitionButton>();
            }

            SerializedObject serializedButton = new SerializedObject(transitionButton);
            serializedButton.FindProperty("targetSceneName").stringValue = "Main";
            serializedButton.FindProperty("loadingSceneName").stringValue = "Loading";
            serializedButton.FindProperty("minimumLoadingSeconds").floatValue = SceneTransitionRequest.DefaultMinimumLoadingSeconds;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();

            if (!playButtonObject.TryGetComponent(out Button unityButton))
            {
                throw new InvalidOperationException("PlayButton does not have a Button component.");
            }

            for (int i = unityButton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(unityButton.onClick, i);
            }

            UnityEventTools.AddPersistentListener(unityButton.onClick, transitionButton.LoadTargetScene);
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
        }
    }
}

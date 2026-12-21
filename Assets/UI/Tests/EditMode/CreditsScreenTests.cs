using System.Reflection;
using NUnit.Framework;
using Otval.SceneLoading;
using UnityEngine;

namespace Otval.UI.Tests
{
    public sealed class CreditsScreenTests
    {
        [TearDown]
        public void TearDown()
        {
            SceneTransitionService.ResetForTests();
        }

        [Test]
        public void HideStartsConfiguredSceneTransitionWhenEnabled()
        {
            string loadedScene = null;
            var root = new GameObject("Credits", typeof(RectTransform), typeof(CanvasGroup));
            var imageObject = new GameObject("CreditsImage", typeof(RectTransform));

            try
            {
                imageObject.transform.SetParent(root.transform);
                SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

                Component screen = root.AddComponent(GetCreditsScreenType());
                SetPrivateField(screen, "creditsImage", imageObject.GetComponent<RectTransform>());
                SetPrivateField(screen, "canvasGroup", root.GetComponent<CanvasGroup>());
                SetPrivateField(screen, "transitionOnClose", true);
                SetPrivateField(screen, "transitionTargetSceneName", "Menu");
                SetPrivateField(screen, "transitionLoadingSceneName", "Loading");
                SetPrivateField(screen, "transitionMinimumLoadingSeconds", 0.2f);

                MethodInfo hide = screen.GetType().GetMethod("Hide", BindingFlags.Instance | BindingFlags.Public);
                Assert.That(hide, Is.Not.Null, "CreditsScreen should expose Hide().");
                hide.Invoke(screen, null);

                Assert.That(loadedScene, Is.EqualTo("Loading"));
                Assert.That(SceneTransitionService.TryConsumePendingRequest(out SceneTransitionRequest request), Is.True);
                Assert.That(request.TargetSceneName, Is.EqualTo("Menu"));
                Assert.That(request.LoadingSceneName, Is.EqualTo("Loading"));
                Assert.That(request.MinimumLoadingSeconds, Is.EqualTo(0.2f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ExternalDisableStartsConfiguredSceneTransitionWhenEnabled()
        {
            string loadedScene = null;
            var root = new GameObject("Credits", typeof(RectTransform), typeof(CanvasGroup));
            var imageObject = new GameObject("CreditsImage", typeof(RectTransform));

            try
            {
                imageObject.transform.SetParent(root.transform);
                SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

                Component screen = root.AddComponent(GetCreditsScreenType());
                SetPrivateField(screen, "creditsImage", imageObject.GetComponent<RectTransform>());
                SetPrivateField(screen, "canvasGroup", root.GetComponent<CanvasGroup>());
                SetPrivateField(screen, "transitionOnClose", true);
                SetPrivateField(screen, "transitionTargetSceneName", "Menu");
                SetPrivateField(screen, "transitionLoadingSceneName", "Loading");
                SetPrivateField(screen, "transitionMinimumLoadingSeconds", 0.2f);

                MethodInfo onDisable = screen.GetType().GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(onDisable, Is.Not.Null, "CreditsScreen should handle OnDisable().");
                onDisable.Invoke(screen, null);

                Assert.That(loadedScene, Is.EqualTo("Loading"));
                Assert.That(SceneTransitionService.TryConsumePendingRequest(out SceneTransitionRequest request), Is.True);
                Assert.That(request.TargetSceneName, Is.EqualTo("Menu"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' should exist.");
            field.SetValue(target, value);
        }

        private static System.Type GetCreditsScreenType()
        {
            System.Type type = System.Type.GetType("CreditsScreen, Assembly-CSharp");
            Assert.That(type, Is.Not.Null, "CreditsScreen type should exist.");
            return type;
        }
    }
}

using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Otval.SceneLoading.Tests
{
    public sealed class SceneTransitionButtonTests
    {
        [TearDown]
        public void TearDown()
        {
            SceneTransitionService.ResetForTests();
        }

        [Test]
        public void LoadTargetSceneStartsTransitionUsingSerializedTarget()
        {
            string loadedScene = null;
            SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

            var gameObject = new GameObject("Scene Transition Button");
            var button = gameObject.AddComponent<SceneTransitionButton>();
            SetSerializedString(button, "targetSceneName", "Main");

            button.LoadTargetScene();

            Assert.That(loadedScene, Is.EqualTo("Loading"));
            Assert.That(SceneTransitionService.TryConsumePendingRequest(out SceneTransitionRequest request), Is.True);
            Assert.That(request.TargetSceneName, Is.EqualTo("Main"));

            Object.DestroyImmediate(gameObject);
        }

        private static void SetSerializedString(Object target, string propertyName, string value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).stringValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

using NUnit.Framework;
using Otval.Events;
using Otval.SceneLoading;
using UnityEditor;
using UnityEngine;

namespace Otval.Dialogue.Tests
{
    public sealed class DialogueEndedSceneTransitionTests
    {
        [TearDown]
        public void TearDown()
        {
            SceneTransitionService.ResetForTests();
        }

        [Test]
        public void DialogueEndedEventForConfiguredDialogueStartsSceneTransition()
        {
            string loadedScene = null;
            var listenerObject = new GameObject("Dialogue Ended Scene Transition");
            var targetDialogue = CreateDialogue("final-dialogue");
            var otherDialogue = CreateDialogue("other-dialogue");

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

                var listener = listenerObject.AddComponent<DialogueEndedSceneTransition>();
                listener.SetForTests(targetDialogue, "Credits", "Loading", 0.1f);
                listener.SubscribeForTests();

                GameEventBus.Publish(new DialogueEndedEvent(otherDialogue));
                Assert.That(loadedScene, Is.Null);

                GameEventBus.Publish(new DialogueEndedEvent(targetDialogue));

                Assert.That(loadedScene, Is.EqualTo("Loading"));
                Assert.That(SceneTransitionService.TryConsumePendingRequest(out SceneTransitionRequest request), Is.True);
                Assert.That(request.TargetSceneName, Is.EqualTo("Credits"));
                Assert.That(request.LoadingSceneName, Is.EqualTo("Loading"));
                Assert.That(request.MinimumLoadingSeconds, Is.EqualTo(0.1f));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(otherDialogue);
                Object.DestroyImmediate(targetDialogue);
                Object.DestroyImmediate(listenerObject);
            }
        }

        private static DialogueData CreateDialogue(string id)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueData>();
            dialogue.name = id;

            var serializedObject = new SerializedObject(dialogue);
            serializedObject.FindProperty("dialogueId").stringValue = id;
            var lines = serializedObject.FindProperty("lines");
            lines.arraySize = 1;
            lines.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue = "Done.";
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            return dialogue;
        }
    }
}

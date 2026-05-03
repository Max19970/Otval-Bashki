using NUnit.Framework;
using Otval.Dialogue;
using Otval.Events;
using UnityEditor;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientLevelCompletedDialoguePlayerTests
    {
        [Test]
        public void LevelCompletedEventStartsConfiguredDialogue()
        {
            var listenerObject = new GameObject("Level Completed Dialogue Player");
            var managerObject = new GameObject("Dialogue Manager");
            var queueObject = new GameObject("Queue");
            var dialogue = CreateDialogue("final-dialogue");

            try
            {
                GameEventBus.Initialize(new R3EventBus());

                var manager = managerObject.AddComponent<DialogueManager>();
                var listener = listenerObject.AddComponent<ClientLevelCompletedDialoguePlayer>();
                listener.SetForTests(manager, dialogue);
                listener.SubscribeForTests();

                var queue = queueObject.AddComponent<ClientQueueController>();
                GameEventBus.Publish(new ClientLevelCompletedEvent(queue, 1, 1));

                Assert.That(manager.IsDialogueActive, Is.True);
                Assert.That(manager.CurrentDialogue, Is.SameAs(dialogue));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(dialogue);
                Object.DestroyImmediate(queueObject);
                Object.DestroyImmediate(managerObject);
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

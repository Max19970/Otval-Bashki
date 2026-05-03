using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace Otval.Dialogue.Tests
{
    public sealed class DialogueTimelinePlayableTests
    {
        [Test]
        public void ClipDurationDeterminesTypeSpeedForDialogueBlock()
        {
            var dialogue = CreateDialogue("timeline-dialogue", "Hello", "World");

            try
            {
                float typeSpeed = DialogueManager.CalculateTypeSpeedForDuration(dialogue, 2f, 40f);

                Assert.That(typeSpeed, Is.EqualTo(5f));
            }
            finally
            {
                Object.DestroyImmediate(dialogue);
            }
        }

        [Test]
        public void TimelinePlayableStartsDialogueWithPlayableDuration()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var dialogue = CreateDialogue("timeline-dialogue", "Timeline text");
            PlayableGraph graph = PlayableGraph.Create("DialogueTimelinePlayableTests");

            try
            {
                var manager = managerObject.AddComponent<DialogueManager>();
                var playable = ScriptPlayable<DialogueTimelinePlayableBehaviour>.Create(graph);
                playable.SetDuration(4d);

                DialogueTimelinePlayableBehaviour behaviour = playable.GetBehaviour();
                behaviour.DialogueManager = manager;
                behaviour.Dialogue = dialogue;

                behaviour.ProcessFrame(playable, default, null);

                Assert.That(manager.IsDialogueActive, Is.True);
                Assert.That(manager.CurrentDialogue, Is.SameAs(dialogue));
                Assert.That(manager.HasTypeSpeedOverride, Is.True);
                Assert.That(manager.CurrentTypeSpeedOverride, Is.EqualTo(3.25f));
            }
            finally
            {
                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(dialogue);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void TrackBindingStartsDialogueWithoutMissingManagerWarning()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var dialogue = CreateDialogue("timeline-dialogue", "Bound text");
            PlayableGraph graph = PlayableGraph.Create("DialogueTimelineTrackBindingTests");

            try
            {
                var manager = managerObject.AddComponent<DialogueManager>();
                var playable = ScriptPlayable<DialogueTimelinePlayableBehaviour>.Create(graph);
                playable.SetDuration(2d);

                DialogueTimelinePlayableBehaviour behaviour = playable.GetBehaviour();
                behaviour.Dialogue = dialogue;

                behaviour.OnBehaviourPlay(playable, default);
                behaviour.ProcessFrame(playable, default, manager);

                Assert.That(manager.IsDialogueActive, Is.True);
                Assert.That(manager.CurrentDialogue, Is.SameAs(dialogue));
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(dialogue);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void PlayableAssetCreatesBehaviourWithResolvedDialogueManager()
        {
            var resolverObject = new GameObject("Timeline Resolver");
            var managerObject = new GameObject("Dialogue Manager");
            var dialogue = CreateDialogue("timeline-dialogue", "Resolved");
            DialogueTimelinePlayableAsset asset = null;
            PlayableGraph graph = PlayableGraph.Create("DialogueTimelinePlayableAssetTests");

            try
            {
                var director = resolverObject.AddComponent<PlayableDirector>();
                var manager = managerObject.AddComponent<DialogueManager>();
                asset = ScriptableObject.CreateInstance<DialogueTimelinePlayableAsset>();
                asset.DialogueManager = new ExposedReference<DialogueManager> { exposedName = "dialogueManager" };
                asset.Dialogue = dialogue;
                director.SetReferenceValue("dialogueManager", manager);
                graph.SetResolver(director);

                Playable playable = asset.CreatePlayable(graph, resolverObject);
                var behaviour = ((ScriptPlayable<DialogueTimelinePlayableBehaviour>)playable).GetBehaviour();

                Assert.That(behaviour.DialogueManager, Is.SameAs(manager));
                Assert.That(behaviour.Dialogue, Is.SameAs(dialogue));
            }
            finally
            {
                Object.DestroyImmediate(asset);

                if (graph.IsValid())
                {
                    graph.Destroy();
                }

                Object.DestroyImmediate(dialogue);
                Object.DestroyImmediate(managerObject);
                Object.DestroyImmediate(resolverObject);
            }
        }

        private static DialogueData CreateDialogue(string id, params string[] lines)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueData>();
            dialogue.name = id;

            var serializedObject = new SerializedObject(dialogue);
            serializedObject.FindProperty("dialogueId").stringValue = id;
            var lineArray = serializedObject.FindProperty("lines");
            lineArray.arraySize = lines.Length;

            for (int i = 0; i < lines.Length; i++)
            {
                lineArray.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue = lines[i];
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }
    }
}

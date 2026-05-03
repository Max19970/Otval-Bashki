using NUnit.Framework;
using Otval.Cutscenes;
using Otval.Events;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.NPC.Tests
{
    public sealed class ClientLevelCompletedCutscenePlayerTests
    {
        [Test]
        public void LevelCompletedEventStartsConfiguredCutscene()
        {
            var listenerObject = new GameObject("Level Completed Cutscene Player");
            var serviceObject = new GameObject("Cutscene Service");
            var directorObject = new GameObject("Director");
            var queueObject = new GameObject("Queue");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                GameEventBus.Initialize(new R3EventBus());

                var director = directorObject.AddComponent<PlayableDirector>();
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, null, director);
                service.SetSceneEntriesForTests(new CutsceneSceneEntry("final", timeline, CutsceneOverlapPolicy.Reject));

                var listener = listenerObject.AddComponent<ClientLevelCompletedCutscenePlayer>();
                listener.SetForTests(service, "final");
                listener.SubscribeForTests();

                var queue = queueObject.AddComponent<ClientQueueController>();
                GameEventBus.Publish(new ClientLevelCompletedEvent(queue, 1, 1));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
                Assert.That(director.playableAsset, Is.SameAs(timeline));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(timeline);
                Object.DestroyImmediate(queueObject);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(serviceObject);
                Object.DestroyImmediate(listenerObject);
            }
        }
    }
}

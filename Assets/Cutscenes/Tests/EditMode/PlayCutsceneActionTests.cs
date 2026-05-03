using System;
using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Otval.Cutscenes.Tests
{
    public sealed class PlayCutsceneActionTests
    {
        [Test]
        public void ExecuteStartsConfiguredCutscene()
        {
            var actor = new GameObject("Actor");
            var actionObject = new GameObject("Action");
            var serviceObject = new GameObject("Service");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                definition.SetForTests("intro", timeline);
                var service = serviceObject.AddComponent<CutsceneService>();
                PlayableDirector director = directorObject.AddComponent<PlayableDirector>();
                service.SetReferencesForTests(null, new FakePlayerControlLock(), director);
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, definition, false);

                action.Execute(CreateRequest(actor));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentDefinition, Is.SameAs(definition));
                Assert.That(director.playableAsset, Is.SameAs(timeline));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
                UnityEngine.Object.DestroyImmediate(actionObject);
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void OneShotRejectsAfterSuccessfulExecution()
        {
            var actor = new GameObject("Actor");
            var actionObject = new GameObject("Action");
            var serviceObject = new GameObject("Service");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                definition.SetForTests("intro", timeline);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, new FakePlayerControlLock(), directorObject.AddComponent<PlayableDirector>());
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, definition, true);

                action.Execute(CreateRequest(actor));

                Assert.That(action.CanExecute(CreateRequest(actor)), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
                UnityEngine.Object.DestroyImmediate(actionObject);
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ExecuteCanStartCutsceneById()
        {
            var actor = new GameObject("Actor");
            var actionObject = new GameObject("Action");
            var serviceObject = new GameObject("Service");
            var directorObject = new GameObject("Director");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                var service = serviceObject.AddComponent<CutsceneService>();
                PlayableDirector director = directorObject.AddComponent<PlayableDirector>();
                service.SetReferencesForTests(null, new FakePlayerControlLock(), director);
                service.SetSceneEntriesForTests(new CutsceneSceneEntry("final", timeline, CutsceneOverlapPolicy.Reject));
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, null, false, "final");

                action.Execute(CreateRequest(actor));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
                Assert.That(director.playableAsset, Is.SameAs(timeline));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
                UnityEngine.Object.DestroyImmediate(actionObject);
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void TimelineAssetActionStartsConfiguredTimelineThroughCutsceneService()
        {
            var actor = new GameObject("Actor");
            var actionObject = new GameObject("Action");
            var serviceObject = new GameObject("Service");
            var directorObject = new GameObject("Director");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                timeline.name = "Add Syrup";
                PlayableDirector director = directorObject.AddComponent<PlayableDirector>();
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, new FakePlayerControlLock(), director);
                var action = actionObject.AddComponent<PlayTimelineAssetAction>();
                action.SetForTests(service, timeline, false, CutsceneOverlapPolicy.Reject);

                action.Execute(CreateRequest(actor));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("Add Syrup"));
                Assert.That(director.playableAsset, Is.SameAs(timeline));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
                UnityEngine.Object.DestroyImmediate(actionObject);
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        private static InteractionRequest CreateRequest(GameObject actor)
        {
            return new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f);
        }

        private sealed class FakePlayerControlLock : IPlayerControlLock
        {
            public bool IsLocked => false;
            public IDisposable Acquire() => new Token();

            private sealed class Token : IDisposable
            {
                public void Dispose()
                {
                }
            }
        }
    }
}

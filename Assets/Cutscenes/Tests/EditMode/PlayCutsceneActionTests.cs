using System;
using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;
using UnityEngine.Playables;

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

            try
            {
                definition.SetForTests("intro", directorObject.AddComponent<PlayableDirector>());
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, new FakePlayerControlLock());
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, definition, false);

                action.Execute(CreateRequest(actor));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentDefinition, Is.SameAs(definition));
            }
            finally
            {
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

            try
            {
                definition.SetForTests("intro", directorObject.AddComponent<PlayableDirector>());
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, new FakePlayerControlLock());
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, definition, true);

                action.Execute(CreateRequest(actor));

                Assert.That(action.CanExecute(CreateRequest(actor)), Is.False);
            }
            finally
            {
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

            try
            {
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, new FakePlayerControlLock());
                service.SetSceneEntriesForTests(new CutsceneSceneEntry("final", directorObject.AddComponent<PlayableDirector>(), CutsceneOverlapPolicy.Reject));
                var action = actionObject.AddComponent<PlayCutsceneAction>();
                action.SetForTests(service, null, false, "final");

                action.Execute(CreateRequest(actor));

                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
            }
            finally
            {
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

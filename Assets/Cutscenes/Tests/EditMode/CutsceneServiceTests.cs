using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace Otval.Cutscenes.Tests
{
    public sealed class CutsceneServiceTests
    {
        [Test]
        public void PlayRejectsDefinitionWithoutDirectorAndDoesNotLock()
        {
            var serviceObject = new GameObject("CutsceneService");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                definition.SetForTests("intro", null);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);
                LogAssert.Expect(LogType.Warning, "CutsceneService: Cutscene 'intro' has no PlayableDirector.");

                bool started = service.Play(definition);

                Assert.That(started, Is.False);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(0));
                Assert.That(service.IsPlaying, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayValidDefinitionAcquiresLockAndMarksCurrent()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                definition.SetForTests("intro", director);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);

                bool started = service.Play(definition);

                Assert.That(started, Is.True);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentDefinition, Is.SameAs(definition));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayByIdUsesSceneEntryDirector()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                var entry = new CutsceneSceneEntry("final", director, CutsceneOverlapPolicy.Reject);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);
                service.SetSceneEntriesForTests(entry);

                bool started = service.Play("final");

                Assert.That(started, Is.True);
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
                Assert.That(service.CurrentDefinition, Is.Null);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayRejectsOverlapWhenNewDefinitionUsesRejectPolicy()
        {
            var serviceObject = new GameObject("CutsceneService");
            var firstDirectorObject = new GameObject("FirstDirector");
            var secondDirectorObject = new GameObject("SecondDirector");
            CutsceneDefinition first = ScriptableObject.CreateInstance<CutsceneDefinition>();
            CutsceneDefinition second = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                first.SetForTests("first", firstDirectorObject.AddComponent<PlayableDirector>());
                second.SetForTests("second", secondDirectorObject.AddComponent<PlayableDirector>(), CutsceneOverlapPolicy.Reject);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);

                Assert.That(service.Play(first), Is.True);
                Assert.That(service.Play(second), Is.False);

                Assert.That(service.CurrentDefinition, Is.SameAs(first));
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
                Assert.That(controlLock.ReleaseCount, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(second);
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(secondDirectorObject);
                UnityEngine.Object.DestroyImmediate(firstDirectorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayInterruptsCurrentWhenNewDefinitionUsesInterruptPolicy()
        {
            var serviceObject = new GameObject("CutsceneService");
            var firstDirectorObject = new GameObject("FirstDirector");
            var secondDirectorObject = new GameObject("SecondDirector");
            CutsceneDefinition first = ScriptableObject.CreateInstance<CutsceneDefinition>();
            CutsceneDefinition second = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                first.SetForTests("first", firstDirectorObject.AddComponent<PlayableDirector>());
                second.SetForTests("second", secondDirectorObject.AddComponent<PlayableDirector>(), CutsceneOverlapPolicy.InterruptCurrent);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);

                Assert.That(service.Play(first), Is.True);
                Assert.That(service.Play(second), Is.True);

                Assert.That(service.CurrentDefinition, Is.SameAs(second));
                Assert.That(controlLock.AcquireCount, Is.EqualTo(2));
                Assert.That(controlLock.ReleaseCount, Is.EqualTo(1));
                Assert.That(service.LastEndReason, Is.EqualTo(CutsceneEndReason.Interrupted));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(second);
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(secondDirectorObject);
                UnityEngine.Object.DestroyImmediate(firstDirectorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void StopCurrentReleasesLockOnce()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                definition.SetForTests("intro", directorObject.AddComponent<PlayableDirector>());
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);
                service.Play(definition);

                bool stopped = service.StopCurrent();
                bool stoppedAgain = service.StopCurrent();

                Assert.That(stopped, Is.True);
                Assert.That(stoppedAgain, Is.False);
                Assert.That(controlLock.ReleaseCount, Is.EqualTo(1));
                Assert.That(service.LastEndReason, Is.EqualTo(CutsceneEndReason.Stopped));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void DirectorCompletionReleasesLockOnce()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                definition.SetForTests("intro", director);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock);
                service.Play(definition);

                service.HandleDirectorStoppedForTests(director);
                service.HandleDirectorStoppedForTests(director);

                Assert.That(controlLock.ReleaseCount, Is.EqualTo(1));
                Assert.That(service.IsPlaying, Is.False);
                Assert.That(service.LastEndReason, Is.EqualTo(CutsceneEndReason.Completed));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        private sealed class FakePlayerControlLock : IPlayerControlLock
        {
            public bool IsLocked => AcquireCount > ReleaseCount;
            public int AcquireCount { get; private set; }
            public int ReleaseCount { get; private set; }

            public IDisposable Acquire()
            {
                AcquireCount++;
                return new Token(this);
            }

            private sealed class Token : IDisposable
            {
                private FakePlayerControlLock owner;

                public Token(FakePlayerControlLock owner)
                {
                    this.owner = owner;
                }

                public void Dispose()
                {
                    if (owner == null)
                    {
                        return;
                    }

                    owner.ReleaseCount++;
                    owner = null;
                }
            }
        }
    }
}

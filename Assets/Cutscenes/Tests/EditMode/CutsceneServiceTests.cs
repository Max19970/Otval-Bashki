using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.TestTools;

namespace Otval.Cutscenes.Tests
{
    public sealed class CutsceneServiceTests
    {
        [Test]
        public void PlayRejectsDefinitionWithoutTimelineAndDoesNotLock()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                definition.SetForTests("intro", null);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, directorObject.AddComponent<PlayableDirector>());
                LogAssert.Expect(LogType.Warning, "CutsceneService: Cutscene 'intro' has no timeline asset.");

                bool started = service.Play(definition);

                Assert.That(started, Is.False);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(0));
                Assert.That(service.IsPlaying, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayValidDefinitionAssignsTimelineToServiceDirectorAndMarksCurrent()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                definition.SetForTests("intro", timeline);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, director);

                bool started = service.Play(definition);

                Assert.That(started, Is.True);
                Assert.That(director.playableAsset, Is.SameAs(timeline));
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentDefinition, Is.SameAs(definition));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayByIdUsesSceneEntryTimeline()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                var entry = new CutsceneSceneEntry("final", timeline, CutsceneOverlapPolicy.Reject);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, director);
                service.SetSceneEntriesForTests(entry);

                bool started = service.Play("final");

                Assert.That(started, Is.True);
                Assert.That(director.playableAsset, Is.SameAs(timeline));
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
                Assert.That(service.CurrentDefinition, Is.Null);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayByIdUnityEventWrapperUsesSceneEntryTimeline()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                var entry = new CutsceneSceneEntry("final", timeline, CutsceneOverlapPolicy.Reject);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, director);
                service.SetSceneEntriesForTests(entry);

                var method = typeof(CutsceneService).GetMethod("PlayById", new[] { typeof(string) });

                Assert.That(method, Is.Not.Null);
                Assert.That(method.ReturnType, Is.EqualTo(typeof(void)));

                method.Invoke(service, new object[] { "final" });

                Assert.That(director.playableAsset, Is.SameAs(timeline));
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("final"));
                Assert.That(service.CurrentDefinition, Is.Null);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayTimelineAssetUsesServiceDirectorAndMarksCurrentByAssetName()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                timeline.name = "Add Syrup";
                var configuredDirector = directorObject.AddComponent<PlayableDirector>();
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, configuredDirector);

                bool started = service.Play(timeline, CutsceneOverlapPolicy.Reject);

                Assert.That(started, Is.True);
                Assert.That(configuredDirector.playableAsset, Is.SameAs(timeline));
                Assert.That(service.IsPlaying, Is.True);
                Assert.That(service.CurrentId, Is.EqualTo("Add Syrup"));
                Assert.That(service.CurrentDefinition, Is.Null);
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayRejectsOverlapWhenNewDefinitionUsesRejectPolicy()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition first = ScriptableObject.CreateInstance<CutsceneDefinition>();
            CutsceneDefinition second = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset firstTimeline = ScriptableObject.CreateInstance<TimelineAsset>();
            TimelineAsset secondTimeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                first.SetForTests("first", firstTimeline);
                second.SetForTests("second", secondTimeline, CutsceneOverlapPolicy.Reject);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, directorObject.AddComponent<PlayableDirector>());

                Assert.That(service.Play(first), Is.True);
                Assert.That(service.Play(second), Is.False);

                Assert.That(service.CurrentDefinition, Is.SameAs(first));
                Assert.That(controlLock.AcquireCount, Is.EqualTo(1));
                Assert.That(controlLock.ReleaseCount, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondTimeline);
                UnityEngine.Object.DestroyImmediate(firstTimeline);
                UnityEngine.Object.DestroyImmediate(second);
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void PlayInterruptsCurrentWhenNewDefinitionUsesInterruptPolicy()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition first = ScriptableObject.CreateInstance<CutsceneDefinition>();
            CutsceneDefinition second = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset firstTimeline = ScriptableObject.CreateInstance<TimelineAsset>();
            TimelineAsset secondTimeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                first.SetForTests("first", firstTimeline);
                second.SetForTests("second", secondTimeline, CutsceneOverlapPolicy.InterruptCurrent);
                var service = serviceObject.AddComponent<CutsceneService>();
                PlayableDirector director = directorObject.AddComponent<PlayableDirector>();
                service.SetReferencesForTests(null, controlLock, director);

                Assert.That(service.Play(first), Is.True);
                Assert.That(service.Play(second), Is.True);

                Assert.That(director.playableAsset, Is.SameAs(secondTimeline));
                Assert.That(service.CurrentDefinition, Is.SameAs(second));
                Assert.That(controlLock.AcquireCount, Is.EqualTo(2));
                Assert.That(controlLock.ReleaseCount, Is.EqualTo(1));
                Assert.That(service.LastEndReason, Is.EqualTo(CutsceneEndReason.Interrupted));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondTimeline);
                UnityEngine.Object.DestroyImmediate(firstTimeline);
                UnityEngine.Object.DestroyImmediate(second);
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(directorObject);
                UnityEngine.Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void StopCurrentReleasesLockOnce()
        {
            var serviceObject = new GameObject("CutsceneService");
            var directorObject = new GameObject("Director");
            CutsceneDefinition definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                definition.SetForTests("intro", timeline);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, directorObject.AddComponent<PlayableDirector>());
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
                UnityEngine.Object.DestroyImmediate(timeline);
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
            TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var controlLock = new FakePlayerControlLock();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                definition.SetForTests("intro", timeline);
                var service = serviceObject.AddComponent<CutsceneService>();
                service.SetReferencesForTests(null, controlLock, director);
                service.Play(definition);

                service.HandleDirectorStoppedForTests(director);
                service.HandleDirectorStoppedForTests(director);

                Assert.That(controlLock.ReleaseCount, Is.EqualTo(1));
                Assert.That(service.IsPlaying, Is.False);
                Assert.That(service.LastEndReason, Is.EqualTo(CutsceneEndReason.Completed));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timeline);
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

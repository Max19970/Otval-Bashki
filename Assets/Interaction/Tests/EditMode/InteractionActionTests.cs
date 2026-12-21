using NUnit.Framework;
using Otval.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionActionTests
    {
        [Test]
        public void PickupActionDisablesConfiguredObject()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");

            try
            {
                var action = target.AddComponent<PickupItemAction>();
                action.SetObjectToDisableForTests(target);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(target.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionCreatesConfiguredItemInRightHandSocket()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("HeldItemSocket");
            var target = new GameObject("Target");
            var heldPrefab = new GameObject("Held Coffee Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("coffee-cup", heldPrefab, new Vector3(0.1f, -0.2f, 0.3f), new Vector3(0f, 90f, 0f), Vector3.one * 0.75f, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);
                action.SetDisableOriginalOnPickupForTests(false);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(rightHandSocket.transform.childCount, Is.EqualTo(1));
                Transform heldItem = rightHandSocket.transform.GetChild(0);
                Assert.That(heldItem.name, Does.StartWith("Held Coffee Cup"));
                Assert.That(heldItem.localPosition, Is.EqualTo(new Vector3(0.1f, -0.2f, 0.3f)));
                Assert.That(Quaternion.Angle(heldItem.localRotation, Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.01f));
                Assert.That(heldItem.localScale, Is.EqualTo(Vector3.one * 0.75f));
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionCanLeaveOriginalActiveForReusableSources()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var heldPrefab = new GameObject("Single Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("single-cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);
                action.SetDisableOriginalOnPickupForTests(false);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(target.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupActionDoesNotExecuteWhenHandsAreOccupiedByDefault()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var firstPrefab = new GameObject("First Item");
            var secondPrefab = new GameObject("Second Item");
            var firstDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var secondDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                firstDefinition.SetForTests("first", firstPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                secondDefinition.SetForTests("second", secondPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(rightHandSocket.transform);
                controller.SetHeldItem(firstDefinition);

                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(secondDefinition);
                action.SetHeldItemControllerForTests(controller);
                action.SetDisableOriginalOnPickupForTests(false);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(secondDefinition);
                Object.DestroyImmediate(firstDefinition);
                Object.DestroyImmediate(secondPrefab);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void HeldItemControllerDropsCurrentItemOutOfHand()
        {
            var actor = new GameObject("Actor");
            var view = new GameObject("View");
            var rightHandSocket = new GameObject("RightHandSocket");
            var heldPrefab = new GameObject("Held Item");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                view.transform.SetParent(actor.transform);
                view.transform.position = new Vector3(1f, 2f, 3f);
                view.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("single-cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(rightHandSocket.transform);
                Assert.That(controller.SetHeldItem(definition), Is.True);

                GameObject heldItem = controller.CurrentItemObject;

                Assert.That(controller.DropHeldItem(view.transform), Is.True);

                Assert.That(controller.CurrentDefinition, Is.Null);
                Assert.That(controller.CurrentItemObject, Is.Null);
                Assert.That(heldItem, Is.Not.Null);
                Assert.That(heldItem.transform.parent, Is.Null);
                Assert.That(heldItem.transform.position.z, Is.GreaterThan(view.transform.position.z));
                BoxCollider boxCollider = heldItem.GetComponent<BoxCollider>();
                Rigidbody rigidbody = heldItem.GetComponent<Rigidbody>();
                Assert.That(boxCollider, Is.Not.Null);
                Assert.That(boxCollider.enabled, Is.True);
                Assert.That(rigidbody, Is.Not.Null);
                Assert.That(rigidbody.isKinematic, Is.False);
                Assert.That(rigidbody.detectCollisions, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PickupCanExecuteDoesNotCreateHeldItemController()
        {
            var actor = new GameObject("Actor");
            var rightHandSocket = new GameObject("RightHandSocket");
            var target = new GameObject("Reusable Stack");
            var heldPrefab = new GameObject("Single Cup");
            var definition = ScriptableObject.CreateInstance<PickupItemDefinition>();

            try
            {
                rightHandSocket.transform.SetParent(actor.transform);
                definition.SetForTests("single-cup", heldPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                var action = target.AddComponent<PickupItemAction>();
                action.SetDefinitionForTests(definition);
                action.SetRightHandSocketForTests(rightHandSocket.transform);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.True);
                Assert.That(actor.GetComponentInChildren<HeldItemController>(true), Is.Null);
                Assert.That(rightHandSocket.GetComponent<HeldItemController>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(heldPrefab);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ToggleActionTogglesConfiguredObjects()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");
            var toggled = new GameObject("Toggled");

            try
            {
                var action = target.AddComponent<ToggleGameObjectAction>();
                action.SetTargetsForTests(toggled);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(toggled.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(toggled);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void InvokeUnityEventActionInvokesConfiguredEvent()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");
            int count = 0;

            try
            {
                var action = target.AddComponent<InvokeUnityEventAction>();
                UnityEvent interactionEvent = new UnityEvent();
                interactionEvent.AddListener(() => count++);
                action.SetEventForTests(interactionEvent);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void DebugLogActionWritesConfiguredMessage()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Target");

            try
            {
                var action = target.AddComponent<DebugLogInteractionAction>();
                action.SetMessageForTests("Interaction debug test");

                LogAssert.Expect(LogType.Log, "Interaction debug test");

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PlaySoundActionCyclesConfiguredClipsWhenUsingSourcePlayback()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Sound Target");
            var firstClip = AudioClip.Create("First", 64, 1, 44100, false);
            var secondClip = AudioClip.Create("Second", 64, 1, 44100, false);

            try
            {
                AudioSource audioSource = target.AddComponent<AudioSource>();
                var action = target.AddComponent<PlaySoundAction>();
                action.SetForTests(audioSource, false, firstClip, secondClip);
                var request = new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f);

                action.Execute(request);
                Assert.That(audioSource.clip, Is.EqualTo(firstClip));

                action.Execute(request);
                Assert.That(audioSource.clip, Is.EqualTo(secondClip));
            }
            finally
            {
                Object.DestroyImmediate(firstClip);
                Object.DestroyImmediate(secondClip);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PlaySoundActionDoesNotDisableSourceLoopForOneShotPlayback()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Looping Sound Target");
            var clip = AudioClip.Create("One Shot", 64, 1, 44100, false);

            try
            {
                AudioSource audioSource = target.AddComponent<AudioSource>();
                audioSource.loop = true;
                var action = target.AddComponent<PlaySoundAction>();
                action.SetForTests(audioSource, true, clip);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(audioSource.loop, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PlayAnimationActionPlaysConfiguredSingleClipState()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Animated Target");
            var clip = new AnimationClip { name = "Open" };
            SimpleAnimationPlaybackStrategy strategy = ScriptableObject.CreateInstance<SimpleAnimationPlaybackStrategy>();
            const string controllerPath = "Assets/Interaction/Tests/EditMode/TempSingleAnimation.controller";
            AnimatorController controller = CreateAnimatorController(controllerPath, clip);

            try
            {
                Animator animator = target.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var action = target.AddComponent<PlayAnimationInteractionAction>();
                strategy.SetClipForTests(clip);
                action.SetForTests(animator, strategy);

                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Open"), Is.True);
            }
            finally
            {
                AssetDatabase.DeleteAsset(controllerPath);
                Object.DestroyImmediate(strategy);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void PlayAnimationActionAlternatesBetweenTwoClipStates()
        {
            var actor = new GameObject("Actor");
            var target = new GameObject("Animated Target");
            var firstClip = new AnimationClip { name = "Open" };
            var secondClip = new AnimationClip { name = "Close" };
            AlternatingAnimationPlaybackStrategy strategy = ScriptableObject.CreateInstance<AlternatingAnimationPlaybackStrategy>();
            const string controllerPath = "Assets/Interaction/Tests/EditMode/TempAlternatingAnimation.controller";
            AnimatorController controller = CreateAnimatorController(controllerPath, firstClip, secondClip);

            try
            {
                Animator animator = target.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var action = target.AddComponent<PlayAnimationInteractionAction>();
                strategy.SetClipsForTests(firstClip, secondClip);
                action.SetForTests(animator, strategy);
                var request = new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f);

                action.Execute(request);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Open"), Is.True);

                action.Execute(request);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Close"), Is.True);

                action.Execute(request);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Open"), Is.True);
            }
            finally
            {
                AssetDatabase.DeleteAsset(controllerPath);
                Object.DestroyImmediate(strategy);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void AlternatingAnimationStateIsStoredPerActionNotSharedStrategyAsset()
        {
            var actor = new GameObject("Actor");
            var firstTarget = new GameObject("First Animated Target");
            var secondTarget = new GameObject("Second Animated Target");
            var firstClip = new AnimationClip { name = "Open" };
            var secondClip = new AnimationClip { name = "Close" };
            AlternatingAnimationPlaybackStrategy strategy = ScriptableObject.CreateInstance<AlternatingAnimationPlaybackStrategy>();
            const string firstControllerPath = "Assets/Interaction/Tests/EditMode/TempAlternatingFirst.controller";
            const string secondControllerPath = "Assets/Interaction/Tests/EditMode/TempAlternatingSecond.controller";
            AnimatorController firstController = CreateAnimatorController(firstControllerPath, firstClip, secondClip);
            AnimatorController secondController = CreateAnimatorController(secondControllerPath, firstClip, secondClip);

            try
            {
                Animator firstAnimator = firstTarget.AddComponent<Animator>();
                Animator secondAnimator = secondTarget.AddComponent<Animator>();
                firstAnimator.runtimeAnimatorController = firstController;
                secondAnimator.runtimeAnimatorController = secondController;
                var firstAction = firstTarget.AddComponent<PlayAnimationInteractionAction>();
                var secondAction = secondTarget.AddComponent<PlayAnimationInteractionAction>();
                strategy.SetClipsForTests(firstClip, secondClip);
                firstAction.SetForTests(firstAnimator, strategy);
                secondAction.SetForTests(secondAnimator, strategy);
                var request = new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f);

                firstAction.Execute(request);
                firstAction.Execute(request);
                secondAction.Execute(request);

                Assert.That(firstAnimator.GetCurrentAnimatorStateInfo(0).IsName("Close"), Is.True);
                Assert.That(secondAnimator.GetCurrentAnimatorStateInfo(0).IsName("Open"), Is.True);
            }
            finally
            {
                AssetDatabase.DeleteAsset(secondControllerPath);
                AssetDatabase.DeleteAsset(firstControllerPath);
                Object.DestroyImmediate(strategy);
                Object.DestroyImmediate(secondTarget);
                Object.DestroyImmediate(firstTarget);
                Object.DestroyImmediate(actor);
            }
        }

        private static AnimatorController CreateAnimatorController(string path, params AnimationClip[] clips)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            for (var i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                AnimatorState state = stateMachine.AddState(clip.name);
                state.motion = clip;
            }

            return controller;
        }
    }
}

using NUnit.Framework;
using Otval.Dialogue;
using Otval.Events;
using Otval.PostProcessing;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientStoryDialogueDirectorTests
    {
        [Test]
        public void RevealedOrderStartsClientRequestDialogueWithDrinkName()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Client Story Dialogue Director");

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                var director = directorObject.AddComponent<ClientStoryDialogueDirector>();
                director.SetForTests(manager, null, null, null, null);
                director.SubscribeForTests();

                GameEventBus.Publish(new ClientOrderRevealedEvent(null, null, ClientOrderRequest.CreateDrink(ClientOrderKind.RafWithSyrup3, null, null)));

                Assert.That(manager.IsDialogueActive, Is.True);
                Assert.That(manager.CurrentDialogue.GetLine(0).speakerName, Is.EqualTo("КЛИЕНТ"));
                Assert.That(manager.CurrentDialogue.GetLine(0).text, Does.Contain("Лавандовый раф"));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void SixLavenderRafsAfterFirstReactionArmFinalClientAndResetIntensity()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Client Story Dialogue Director");
            var postProcessObject = new GameObject("DistortionEffect");
            DialogueData firstRafDialogue = null;
            DialogueData finalDialogue = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                var intensity = postProcessObject.AddComponent<PostProcessIntensityService>();
                firstRafDialogue = DialogueData.CreateTransient("first-raf", CreateLine("КЛИЕНТ", "ОГО!"));
                finalDialogue = DialogueData.CreateTransient("final-client", CreateLine("КЛИЕНТ", "Лавандовый раф?"));
                var director = directorObject.AddComponent<ClientStoryDialogueDirector>();
                director.SetForTests(manager, intensity, firstRafDialogue, null, finalDialogue);
                director.SubscribeForTests();

                PublishServed(ClientOrderKind.RafWithSyrup3);
                Assert.That(manager.CurrentDialogue, Is.SameAs(firstRafDialogue));

                for (var i = 0; i < 5; i++)
                {
                    PublishServed(ClientOrderKind.RafWithSyrup3);
                }

                Assert.That(director.IsFinalClientArmed, Is.False);

                PublishServed(ClientOrderKind.RafWithSyrup3);

                Assert.That(director.IsFinalClientArmed, Is.True);
                Assert.That(intensity.Intensity, Is.EqualTo(0f));

                GameEventBus.Publish(new ClientOrderRevealedEvent(null, null, ClientOrderRequest.CreateDrink(ClientOrderKind.RafWithSyrup3, null, null)));

                Assert.That(manager.CurrentDialogue, Is.SameAs(finalDialogue));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(firstRafDialogue);
                Object.DestroyImmediate(finalDialogue);
                Object.DestroyImmediate(postProcessObject);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void IrritationUsesNamedDistortionEffectWhenExplicitReferenceIsMissing()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Client Story Dialogue Director");
            var decoyObject = new GameObject("Other Post Process");
            var distortionObject = new GameObject("DistortionEffect");
            DialogueData firstRafDialogue = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                var decoy = decoyObject.AddComponent<PostProcessIntensityService>();
                var distortion = distortionObject.AddComponent<PostProcessIntensityService>();
                decoy.Intensity = 0.5f;
                distortion.Intensity = 0.25f;
                firstRafDialogue = DialogueData.CreateTransient("first-raf", CreateLine("КЛИЕНТ", "ОГО!"));
                var director = directorObject.AddComponent<ClientStoryDialogueDirector>();
                director.SetForTests(manager, null, firstRafDialogue, null, null);
                director.SubscribeForTests();

                PublishServed(ClientOrderKind.RafWithSyrup3);
                PublishServed(ClientOrderKind.RafWithSyrup3);

                Assert.That(distortion.Intensity, Is.GreaterThan(0f));
                Assert.That(decoy.Intensity, Is.EqualTo(0.5f));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(firstRafDialogue);
                Object.DestroyImmediate(distortionObject);
                Object.DestroyImmediate(decoyObject);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void IrritationPrefersNamedDistortionEffectOverExplicitWrongReference()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Client Story Dialogue Director");
            var decoyObject = new GameObject("Other Post Process");
            var distortionObject = new GameObject("DistrortionEffect");
            DialogueData firstRafDialogue = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                var decoy = decoyObject.AddComponent<PostProcessIntensityService>();
                var distortion = distortionObject.AddComponent<PostProcessIntensityService>();
                decoy.Intensity = 0.5f;
                distortion.Intensity = 0.25f;
                firstRafDialogue = DialogueData.CreateTransient("first-raf", CreateLine("КЛИЕНТ", "ОГО!"));
                var director = directorObject.AddComponent<ClientStoryDialogueDirector>();
                director.SetForTests(manager, decoy, firstRafDialogue, null, null);
                director.SubscribeForTests();

                PublishServed(ClientOrderKind.RafWithSyrup3);
                PublishServed(ClientOrderKind.RafWithSyrup3);

                Assert.That(distortion.Intensity, Is.GreaterThan(0f));
                Assert.That(decoy.Intensity, Is.EqualTo(0.5f));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(firstRafDialogue);
                Object.DestroyImmediate(distortionObject);
                Object.DestroyImmediate(decoyObject);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void ServedMilestoneStartsConfiguredDialogue()
        {
            var managerObject = new GameObject("Dialogue Manager");
            var directorObject = new GameObject("Client Story Dialogue Director");
            DialogueData milestoneDialogue = null;

            try
            {
                GameEventBus.Initialize(new R3EventBus());
                var manager = managerObject.AddComponent<DialogueManager>();
                milestoneDialogue = DialogueData.CreateTransient("after-four-coffees", CreateLine("ВЫ", "Скучно."));
                var director = directorObject.AddComponent<ClientStoryDialogueDirector>();
                director.SetForTests(manager, null, null, null, null);
                director.SetServedDialogueCuesForTests(new ClientServedDialogueCue(4, milestoneDialogue));
                director.SubscribeForTests();

                GameEventBus.Publish(new ClientOrderServedEvent(null, null, ClientOrderRequest.CreateDrink(ClientOrderKind.SimpleCoffee, null, null), string.Empty, 4, 16));

                Assert.That(manager.CurrentDialogue, Is.SameAs(milestoneDialogue));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(milestoneDialogue);
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(managerObject);
            }
        }

        private static void PublishServed(ClientOrderKind kind)
        {
            GameEventBus.Publish(new ClientOrderServedEvent(null, null, ClientOrderRequest.CreateDrink(kind, null, null), string.Empty, 0, 0));
        }

        private static DialogueLine CreateLine(string speaker, string text)
        {
            return new DialogueLine
            {
                speakerName = speaker,
                text = text,
                typeSpeed = 20f,
                effect = TextEffect.None
            };
        }
    }
}

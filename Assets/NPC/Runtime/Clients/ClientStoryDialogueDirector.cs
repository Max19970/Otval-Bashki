using System;
using Otval.Dialogue;
using Otval.Events;
using Otval.PostProcessing;
using UnityEngine;
using UnityEngine.Serialization;

namespace Otval.NPC
{
    [DisallowMultipleComponent]
    public sealed class ClientStoryDialogueDirector : MonoBehaviour
    {
        private const int LavenderRafStreakForFinalClient = 6;
        private static readonly string[] DistortionEffectObjectNames =
        {
            "DistrortionEffect",
            "DistortionEffect"
        };

        [SerializeField] private DialogueManager dialogueManager;
        [FormerlySerializedAs("postProcessIntensity")]
        [SerializeField] private PostProcessIntensityService distortionEffect;
        [SerializeField] private ClientOrderKind lavenderRafKind = ClientOrderKind.RafWithSyrup3;
        [SerializeField] private ClientServedDialogueCue[] servedDialogueCues;
        [SerializeField] private DialogueData firstLavenderRafDialogue;
        [SerializeField] private DialogueData[] lavenderRafThoughts;
        [SerializeField] private DialogueData finalClientGreetingDialogue;
        [SerializeField] private string clientSpeakerName = "КЛИЕНТ";
        [SerializeField] private float generatedLineTypeSpeed = 20f;
        [SerializeField] private TextEffect generatedLineEffect = TextEffect.None;
        [SerializeField] private string[] orderLineTemplates =
        {
            "Здравствуйте! Мне пожалуйста {0}",
            "День добрый. Мне пожалуйста {0}",
            "Прива))), дай ка мне {0}",
            "Мужик, налей мне {0}"
        };
        [SerializeField] private string[] drinkNames =
        {
            "Обычный кофе",
            "Кофе с молоком",
            "Кофе с ванилью",
            "Кофе с мятой",
            "Кофе с лавандой",
            "Ванильный раф",
            "Мятный раф",
            "Лавандовый раф"
        };

        private IDisposable orderRevealedSubscription;
        private IDisposable orderServedSubscription;
        private int revealedOrderDialogueIndex;
        private int lavenderRafStreak;
        private bool firstLavenderRafServed;
        private bool finalClientArmed;
        private bool finalClientDialoguePlayed;
        private bool distortionEffectWarningLogged;
        private readonly System.Collections.Generic.HashSet<int> playedServedCueCounts = new();

        public bool IsFinalClientArmed => finalClientArmed;

        private void OnEnable()
        {
            EnsureSubscribed();
        }

        private void Update()
        {
            EnsureSubscribed();
        }

        private void OnDisable()
        {
            orderRevealedSubscription?.Dispose();
            orderServedSubscription?.Dispose();
            orderRevealedSubscription = null;
            orderServedSubscription = null;
        }

        private void EnsureSubscribed()
        {
            if (!GameEventBus.IsInitialized)
            {
                return;
            }

            orderRevealedSubscription ??= GameEventBus.Subscribe<ClientOrderRevealedEvent>(HandleOrderRevealed);
            orderServedSubscription ??= GameEventBus.Subscribe<ClientOrderServedEvent>(HandleOrderServed);
        }

        private void HandleOrderRevealed(ClientOrderRevealedEvent gameEvent)
        {
            if (!ResolveDialogueManager())
            {
                return;
            }

            if (finalClientArmed
                && !finalClientDialoguePlayed
                && gameEvent.RequestedOrder.Kind == lavenderRafKind
                && finalClientGreetingDialogue != null)
            {
                finalClientDialoguePlayed = true;
                finalClientArmed = false;
                dialogueManager.StartDialogue(finalClientGreetingDialogue);
                return;
            }

            dialogueManager.StartDialogue(CreateOrderRequestDialogue(gameEvent.RequestedOrder));
        }

        private void HandleOrderServed(ClientOrderServedEvent gameEvent)
        {
            TryStartServedCue(gameEvent.TotalServedClients);

            if (gameEvent.RequestedOrder.Kind != lavenderRafKind)
            {
                if (firstLavenderRafServed)
                {
                    lavenderRafStreak = 0;
                    ApplyIntensity(0f);
                }

                return;
            }

            if (!firstLavenderRafServed)
            {
                firstLavenderRafServed = true;
                lavenderRafStreak = 0;
                ApplyIntensity(0f);
                StartConfiguredDialogue(firstLavenderRafDialogue);
                return;
            }

            lavenderRafStreak++;
            ApplyIntensity((float)lavenderRafStreak / LavenderRafStreakForFinalClient);
            StartLavenderRafThought(lavenderRafStreak);

            if (lavenderRafStreak >= LavenderRafStreakForFinalClient)
            {
                ApplyIntensity(1f);
                ApplyIntensity(0f);
                finalClientArmed = true;
            }
        }

        private void TryStartServedCue(int totalServedClients)
        {
            if (servedDialogueCues == null || totalServedClients <= 0 || playedServedCueCounts.Contains(totalServedClients))
            {
                return;
            }

            for (var i = 0; i < servedDialogueCues.Length; i++)
            {
                ClientServedDialogueCue cue = servedDialogueCues[i];
                if (!cue.IsValid || cue.TotalServedClients != totalServedClients)
                {
                    continue;
                }

                playedServedCueCounts.Add(totalServedClients);
                StartConfiguredDialogue(cue.Dialogue);
                return;
            }
        }

        private DialogueData CreateOrderRequestDialogue(ClientOrderRequest request)
        {
            string template = ResolveOrderLineTemplate();
            string drinkName = ResolveDrinkName(request.Kind);
            string text = string.Format(template, drinkName);
            return DialogueData.CreateTransient(
                $"client-order-{revealedOrderDialogueIndex}",
                new DialogueLine
                {
                    speakerName = clientSpeakerName,
                    text = text,
                    typeSpeed = generatedLineTypeSpeed,
                    effect = generatedLineEffect
                });
        }

        private string ResolveOrderLineTemplate()
        {
            if (orderLineTemplates == null || orderLineTemplates.Length == 0)
            {
                return "Здравствуйте! Мне пожалуйста {0}";
            }

            int index = revealedOrderDialogueIndex % orderLineTemplates.Length;
            revealedOrderDialogueIndex++;
            string template = orderLineTemplates[index];
            return string.IsNullOrWhiteSpace(template) ? "Здравствуйте! Мне пожалуйста {0}" : template;
        }

        private string ResolveDrinkName(ClientOrderKind kind)
        {
            int index = (int)kind;
            if (drinkNames != null
                && index >= 0
                && index < drinkNames.Length
                && !string.IsNullOrWhiteSpace(drinkNames[index]))
            {
                return drinkNames[index];
            }

            return kind.ToString();
        }

        private void StartLavenderRafThought(int streak)
        {
            if (lavenderRafThoughts == null || lavenderRafThoughts.Length == 0)
            {
                return;
            }

            int index = Mathf.Clamp(streak - 1, 0, lavenderRafThoughts.Length - 1);
            StartConfiguredDialogue(lavenderRafThoughts[index]);
        }

        private void StartConfiguredDialogue(DialogueData dialogue)
        {
            if (dialogue == null || !ResolveDialogueManager())
            {
                return;
            }

            dialogueManager.StartDialogue(dialogue);
        }

        private bool ResolveDialogueManager()
        {
            if (dialogueManager == null)
            {
                dialogueManager = FindAnyObjectByType<DialogueManager>();
            }

            if (dialogueManager != null)
            {
                return true;
            }

            Debug.LogError("ClientStoryDialogueDirector: No DialogueManager found.", this);
            return false;
        }

        private void ApplyIntensity(float value)
        {
            PostProcessIntensityService effect = ResolveDistortionEffect();
            if (effect != null)
            {
                effect.Intensity = value;
                return;
            }

            if (!distortionEffectWarningLogged)
            {
                distortionEffectWarningLogged = true;
                Debug.LogWarning("ClientStoryDialogueDirector: No scene object named 'DistrortionEffect' or 'DistortionEffect' with PostProcessIntensityService was found.", this);
            }
        }

        private PostProcessIntensityService ResolveDistortionEffect()
        {
            for (var i = 0; i < DistortionEffectObjectNames.Length; i++)
            {
                GameObject distortionObject = GameObject.Find(DistortionEffectObjectNames[i]);
                if (distortionObject == null)
                {
                    continue;
                }

                var service = distortionObject.GetComponent<PostProcessIntensityService>();
                if (service != null)
                {
                    distortionEffect = service;
                    distortionEffectWarningLogged = false;
                    return distortionEffect;
                }
            }

            if (distortionEffect != null && IsDistortionEffectObjectName(distortionEffect.gameObject.name))
            {
                distortionEffectWarningLogged = false;
                return distortionEffect;
            }

            return null;
        }

        private static bool IsDistortionEffectObjectName(string objectName)
        {
            for (var i = 0; i < DistortionEffectObjectNames.Length; i++)
            {
                if (string.Equals(objectName, DistortionEffectObjectNames[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        public void SetForTests(
            DialogueManager dialogueManager,
            PostProcessIntensityService postProcessIntensity,
            DialogueData firstLavenderRafDialogue,
            DialogueData[] lavenderRafThoughts,
            DialogueData finalClientGreetingDialogue)
        {
            this.dialogueManager = dialogueManager;
            distortionEffect = postProcessIntensity;
            this.firstLavenderRafDialogue = firstLavenderRafDialogue;
            this.lavenderRafThoughts = lavenderRafThoughts;
            this.finalClientGreetingDialogue = finalClientGreetingDialogue;
            lavenderRafKind = ClientOrderKind.RafWithSyrup3;
        }

        public void SetServedDialogueCuesForTests(params ClientServedDialogueCue[] servedDialogueCues)
        {
            this.servedDialogueCues = servedDialogueCues;
            playedServedCueCounts.Clear();
        }

        public void SubscribeForTests()
        {
            EnsureSubscribed();
        }
#endif
    }
}

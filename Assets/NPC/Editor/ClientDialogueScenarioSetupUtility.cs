using Otval.Dialogue;
using Otval.NPC;
using Otval.PostProcessing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Otval.NPC.Editor
{
    public static class ClientDialogueScenarioSetupUtility
    {
        private const string MenuPath = "Otval/Setup/Configure Client Dialogue Scenario";
        private static readonly string[] DistortionEffectObjectNames =
        {
            "DistrortionEffect",
            "DistortionEffect"
        };

        [MenuItem(MenuPath)]
        public static void Configure()
        {
            DialogueData firstRaf = CreateOrUpdateDialogue(
                "Assets/DialogueSystem/Data/Day 2/FirstLavenderRafServed.asset",
                "FirstLavenderRafServed",
                "day2_first_lavender_raf_served",
                Line("КЛИЕНТ", "ОГО!", 20f, TextEffect.Shake),
                Line("КЛИЕНТ", "ТАК ВКУСНО", 20f, TextEffect.Shake),
                Line("КЛИЕНТ", "….", 20f, TextEffect.Wobble),
                Line("КЛИЕНТ", "ОБЯЗАТЕЛЬНО СЮДА ВЕРНУСЬ!", 20f, TextEffect.Shake),
                Line("ВЫ", "(О, все таки хоть кто-то понял, насколько лавандовый раф бывает вкусным)", 20f, TextEffect.Shake));

            DialogueData finalBreakdown = CreateOrUpdateDialogue(
                "Assets/DialogueSystem/Data/Final/RafBreakdownFinalThought.asset",
                "RafBreakdownFinalThought",
                "final_raf_breakdown_thought",
                Line("ВЫ", "(ПРЕКРАТИТЕ! Я ЭТОГО БОЛЬШЕ НЕ ВЫНЕСУ)", 15f, TextEffect.Shake),
                Line("ВЫ", "(%”:№?!%№”;!”*!%:№”(?!(*)", 15f, TextEffect.Shake),
                Line("ВЫ", "просто.", 10f, TextEffect.Shake),
                Line("ВЫ", "Перестаньте.", 10f, TextEffect.Shake),
                Line("ВЫ", "я…", 10f, TextEffect.Shake),
                Line("ВЫ", "я вас…", 10f, TextEffect.Shake),
                Line("ВЫ", "Н е н а в и ж у….", 3f, TextEffect.Shake),
                Line("ВЫ", "....", 10f, TextEffect.Shake));

            DialogueData finalDialogue = CreateOrUpdateDialogue(
                "Assets/DialogueSystem/Data/Final/FinalDialogue3.asset",
                "FinalDialogue3",
                "final_client_order",
                Line("КЛИЕНТ", "Привет! А… А можно… Лавандовый раф?", 10f, TextEffect.Shake),
                Line("ВЫ", "Д.. До.. Добро пожаловать! А вы случайно не хотите взять какой-нибудь другой напиток? У нас такой большой выбор!", 10f, TextEffect.Shake),
                Line("КЛИЕНТ", "Че?? Тебе сказали лавандовый раф, делай давай! Мне твои остальные тупые напитки не нужны", 10f, TextEffect.Shake),
                Line("ВЫ", "Д… Да… Извините, сейчас будет все готово))", 10f, TextEffect.Shake),
                Line("ВЫ", "(....)", 10f, TextEffect.Shake),
                Line("ВЫ", "(..........)", 10f, TextEffect.Shake),
                Line("ВЫ", "(пу пу пу)", 10f, TextEffect.Shake));

            DialogueData finalCutsceneDialogue = CreateOrUpdateDialogue(
                "Assets/DialogueSystem/Data/Final/FinalCutsceneDialogue.asset",
                "FinalCutsceneDialogue",
                "final_cutscene_monologue",
                Line("ВЫ", "Не хотите оставить чаевые??\nАХАХАХАХ\nХОТИТЕ???\nАХАХАХАХАХАХАХАХХА\nПРИХОДИТЕ ЕЩЕ В НАШУ КОФЕЙНЮ ОТВАЛ БОШКИ", 20f, TextEffect.Shake),
                Line("ВЫ", ".....", 5f, TextEffect.Shake),
                Line("ВЫ", "А..?", 5f, TextEffect.Shake),
                Line("ВЫ", "....Погодите…", 5f, TextEffect.Shake),
                Line("ВЫ", "Я его убил?", 5f, TextEffect.Shake),
                Line("ВЫ", "Ха…. Хаа…..", 5f, TextEffect.Shake),
                Line("ВЫ", "Я сплю….", 5f, TextEffect.Shake),
                Line("ВЫ", ".....", 5f, TextEffect.Shake),
                Line("ВЫ", "Я просто устал", 5f, TextEffect.Shake),
                Line("ВЫ", "Мама прости… Я не… Я не хотел стать таким…", 5f, TextEffect.Shake));

            ConfigureOrderScript();
            ConfigureScene(firstRaf, finalBreakdown, finalDialogue, finalCutsceneDialogue);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.Refresh();
        }

        private static void ConfigureOrderScript()
        {
            var config = AssetDatabase.LoadAssetAtPath<ClientOrderConfig>("Assets/NPC/Orders/ClientOrderConfig_Default.asset");
            if (config == null)
            {
                Debug.LogWarning("ClientDialogueScenarioSetupUtility: ClientOrderConfig_Default not found.");
                return;
            }

            var scripted = new[]
            {
                ClientOrderKind.SimpleCoffee,
                ClientOrderKind.SimpleCoffee,
                ClientOrderKind.SimpleCoffee,
                ClientOrderKind.SimpleCoffee,
                ClientOrderKind.CoffeeWithMilk,
                ClientOrderKind.CoffeeWithSyrup1,
                ClientOrderKind.CoffeeWithSyrup2,
                ClientOrderKind.CoffeeWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3,
                ClientOrderKind.RafWithSyrup3
            };

            var serialized = new SerializedObject(config);
            SerializedProperty scriptedProperty = serialized.FindProperty("scriptedDrinkOrders");
            scriptedProperty.arraySize = scripted.Length;

            for (var i = 0; i < scripted.Length; i++)
            {
                SerializedProperty element = scriptedProperty.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("kind").enumValueIndex = (int)scripted[i];
                element.FindPropertyRelative("requestVisual").objectReferenceValue = null;
                element.FindPropertyRelative("icon").objectReferenceValue = null;
                element.FindPropertyRelative("probabilityWeight").floatValue = 0f;
                element.FindPropertyRelative("minimumCount").intValue = 0;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void ConfigureScene(
            DialogueData firstRaf,
            DialogueData finalBreakdown,
            DialogueData finalDialogue,
            DialogueData finalCutsceneDialogue)
        {
            var queue = Object.FindAnyObjectByType<ClientQueueController>();
            if (queue == null)
            {
                Debug.LogWarning("ClientDialogueScenarioSetupUtility: ClientQueueController not found in active scene.");
                return;
            }

            var dialogueManager = Object.FindAnyObjectByType<DialogueManager>();
            var postProcess = FindDistortionEffectInScene();

            var queueSerialized = new SerializedObject(queue);
            queueSerialized.FindProperty("maxClientsPerLevel").intValue = 16;
            queueSerialized.FindProperty("initialSpawnDelay").floatValue = 18f;
            queueSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(queue);

            ConfigureStoryDirector(queue, dialogueManager, postProcess, firstRaf, finalBreakdown, finalDialogue);
            ConfigureRecipeDirector(queue, dialogueManager);
            ConfigureFinalCutsceneDialoguePlayer(queue, dialogueManager, finalCutsceneDialogue);
        }

        private static void ConfigureStoryDirector(
            ClientQueueController queue,
            DialogueManager dialogueManager,
            PostProcessIntensityService postProcess,
            DialogueData firstRaf,
            DialogueData finalBreakdown,
            DialogueData finalDialogue)
        {
            var storyDirector = queue.GetComponent<ClientStoryDialogueDirector>();
            if (storyDirector == null)
            {
                storyDirector = queue.gameObject.AddComponent<ClientStoryDialogueDirector>();
            }

            var serialized = new SerializedObject(storyDirector);
            serialized.FindProperty("dialogueManager").objectReferenceValue = dialogueManager;
            serialized.FindProperty("distortionEffect").objectReferenceValue = postProcess;
            serialized.FindProperty("lavenderRafKind").enumValueIndex = (int)ClientOrderKind.RafWithSyrup3;
            serialized.FindProperty("firstLavenderRafDialogue").objectReferenceValue = firstRaf;
            serialized.FindProperty("finalClientGreetingDialogue").objectReferenceValue = finalDialogue;

            SerializedProperty cues = serialized.FindProperty("servedDialogueCues");
            cues.arraySize = 1;
            cues.GetArrayElementAtIndex(0).FindPropertyRelative("totalServedClients").intValue = 4;
            cues.GetArrayElementAtIndex(0).FindPropertyRelative("dialogue").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Day 1/D2.asset");

            SerializedProperty thoughts = serialized.FindProperty("lavenderRafThoughts");
            var thoughtAssets = new[]
            {
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Final/D6.asset"),
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Final/D7.asset"),
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Final/D8.asset"),
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Final/D9.asset"),
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Final/D10.asset"),
                finalBreakdown
            };

            thoughts.arraySize = thoughtAssets.Length;
            for (var i = 0; i < thoughtAssets.Length; i++)
            {
                thoughts.GetArrayElementAtIndex(i).objectReferenceValue = thoughtAssets[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(storyDirector);
        }

        private static void ConfigureRecipeDirector(ClientQueueController queue, DialogueManager dialogueManager)
        {
            var recipeDirector = queue.GetComponent<DrinkRecipeDialogueDirector>();
            if (recipeDirector == null)
            {
                recipeDirector = queue.gameObject.AddComponent<DrinkRecipeDialogueDirector>();
            }

            var serialized = new SerializedObject(recipeDirector);
            serialized.FindProperty("dialogueManager").objectReferenceValue = dialogueManager;
            serialized.FindProperty("lavenderCoffeeDialogue").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Day 1/D3.asset");
            serialized.FindProperty("lavenderRafDialogue").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/DialogueSystem/Data/Day 1/D4.asset");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(recipeDirector);
        }

        private static void ConfigureFinalCutsceneDialoguePlayer(
            ClientQueueController queue,
            DialogueManager dialogueManager,
            DialogueData finalCutsceneDialogue)
        {
            GameObject targetObject = Object.FindAnyObjectByType<ClientLevelCompletedCutscenePlayer>()?.gameObject;
            if (targetObject == null)
            {
                targetObject = queue.gameObject;
            }

            var dialoguePlayer = targetObject.GetComponent<ClientLevelCompletedDialoguePlayer>();
            if (dialoguePlayer == null)
            {
                dialoguePlayer = targetObject.AddComponent<ClientLevelCompletedDialoguePlayer>();
            }

            var serialized = new SerializedObject(dialoguePlayer);
            serialized.FindProperty("dialogueManager").objectReferenceValue = dialogueManager;
            serialized.FindProperty("dialogue").objectReferenceValue = finalCutsceneDialogue;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dialoguePlayer);
        }

        private static PostProcessIntensityService FindDistortionEffectInScene()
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
                    return service;
                }
            }

            Debug.LogWarning("ClientDialogueScenarioSetupUtility: No scene object named 'DistrortionEffect' or 'DistortionEffect' with PostProcessIntensityService found.");
            return null;
        }

        private static DialogueLine Line(string speaker, string text, float speed, TextEffect effect)
        {
            return new DialogueLine
            {
                speakerName = speaker,
                text = text,
                typeSpeed = speed,
                effect = effect
            };
        }

        private static DialogueData CreateOrUpdateDialogue(string path, string name, string dialogueId, params DialogueLine[] lines)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (dialogue == null)
            {
                dialogue = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(dialogue, path);
            }

            dialogue.name = name;
            var serialized = new SerializedObject(dialogue);
            serialized.FindProperty("dialogueId").stringValue = dialogueId;
            SerializedProperty linesProperty = serialized.FindProperty("lines");
            linesProperty.arraySize = lines.Length;

            for (var i = 0; i < lines.Length; i++)
            {
                SerializedProperty element = linesProperty.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("speakerName").stringValue = lines[i].speakerName;
                element.FindPropertyRelative("text").stringValue = lines[i].text;
                element.FindPropertyRelative("typeSpeed").floatValue = lines[i].typeSpeed;
                element.FindPropertyRelative("effect").enumValueIndex = (int)lines[i].effect;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dialogue);
            return dialogue;
        }
    }
}

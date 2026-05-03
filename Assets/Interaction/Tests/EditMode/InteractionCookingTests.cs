using NUnit.Framework;
using Otval.Events;
using Otval.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionCookingTests
    {
        [Test]
        public void DrinkStateAllowsLidBeforeCupAndThenCoffeeAndMilk()
        {
            var state = DrinkState.Empty;

            Assert.That(state.TryApply(DrinkIngredient.Lid), Is.True);
            Assert.That(state.HasLid, Is.True);
            Assert.That(state.HasCup, Is.False);

            Assert.That(state.TryApply(DrinkIngredient.Cup), Is.True);
            Assert.That(state.TryApply(DrinkIngredient.Coffee), Is.True);
            Assert.That(state.TryApply(DrinkIngredient.Milk), Is.True);

            Assert.That(state.HasCup, Is.True);
            Assert.That(state.HasCoffee, Is.True);
            Assert.That(state.HasMilk, Is.True);
            Assert.That(state.HasLid, Is.True);
            Assert.That(state.Syrup, Is.EqualTo(DrinkSyrupKind.None));
        }

        [Test]
        public void DrinkStateRejectsIngredientsThatNeedMissingPrerequisites()
        {
            var state = DrinkState.Empty;

            Assert.That(state.TryApply(DrinkIngredient.Coffee), Is.False);
            Assert.That(state.TryApply(DrinkIngredient.Milk), Is.False);
            Assert.That(state.TryApply(DrinkIngredient.Syrup1), Is.False);

            Assert.That(state.TryApply(DrinkIngredient.Cup), Is.True);
            Assert.That(state.TryApply(DrinkIngredient.Milk), Is.False);
            Assert.That(state.TryApply(DrinkIngredient.Syrup1), Is.False);

            Assert.That(state.TryApply(DrinkIngredient.Coffee), Is.True);
            Assert.That(state.TryApply(DrinkIngredient.Syrup1), Is.True);
            Assert.That(state.TryApply(DrinkIngredient.Syrup2), Is.False);
            Assert.That(state.Syrup, Is.EqualTo(DrinkSyrupKind.Syrup1));
        }

        [Test]
        public void DrinkStateDifferentLogicalOrdersReachSameFinalState()
        {
            var lidFirst = DrinkState.Empty;
            lidFirst.TryApply(DrinkIngredient.Lid);
            lidFirst.TryApply(DrinkIngredient.Cup);
            lidFirst.TryApply(DrinkIngredient.Coffee);
            lidFirst.TryApply(DrinkIngredient.Milk);

            var lidLast = DrinkState.Empty;
            lidLast.TryApply(DrinkIngredient.Cup);
            lidLast.TryApply(DrinkIngredient.Coffee);
            lidLast.TryApply(DrinkIngredient.Milk);
            lidLast.TryApply(DrinkIngredient.Lid);

            Assert.That(lidFirst, Is.EqualTo(lidLast));
        }

        [Test]
        public void HeldItemControllerAppliesDrinkIngredientAndUpdatesVisual()
        {
            var actor = new GameObject("Actor");
            var socket = new GameObject("RightHandSocket");
            var cupPrefab = new GameObject("Cup Visual");
            var lidPrefab = new GameObject("Lid Visual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var lidDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();

            try
            {
                socket.transform.SetParent(actor.transform);
                cupDefinition.SetForTests("cup-visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                lidDefinition.SetForTests("lid-visual", lidPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(2, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition),
                    new DrinkVisualRule(1, false, true, false, false, DrinkSyrupMatch.Any, lidDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Lid), Is.True);
                Assert.That(controller.CurrentDrinkState.HasLid, Is.True);
                Assert.That(controller.CurrentDefinition, Is.SameAs(lidDefinition));

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);
                Assert.That(controller.CurrentDrinkState.HasCup, Is.True);
                Assert.That(controller.CurrentDefinition, Is.SameAs(cupDefinition));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(lidDefinition);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(lidPrefab);
                Object.DestroyImmediate(cupPrefab);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void HeldItemControllerUsesSeparateVisualForOnlyCupAndLid()
        {
            var actor = new GameObject("Actor");
            var socket = new GameObject("RightHandSocket");
            var cupPrefab = new GameObject("Cup Visual");
            var cupLidPrefab = new GameObject("Cup And Lid Visual");
            var coffeePrefab = new GameObject("Coffee Visual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var cupLidDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var coffeeDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();

            try
            {
                socket.transform.SetParent(actor.transform);
                cupDefinition.SetForTests("cup-visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                cupLidDefinition.SetForTests("cup-lid-visual", cupLidPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                coffeeDefinition.SetForTests("coffee-visual", coffeePrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition),
                    new DrinkVisualRule(2, true, true, false, false, DrinkSyrupMatch.None, cupLidDefinition, false, false, true, true),
                    new DrinkVisualRule(3, true, false, true, false, DrinkSyrupMatch.Any, coffeeDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);
                Assert.That(controller.CurrentDefinition, Is.SameAs(cupDefinition));

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Lid), Is.True);
                Assert.That(controller.CurrentDrinkState.HasCup, Is.True);
                Assert.That(controller.CurrentDrinkState.HasLid, Is.True);
                Assert.That(controller.CurrentDrinkState.HasCoffee, Is.False);
                Assert.That(controller.CurrentDrinkState.HasMilk, Is.False);
                Assert.That(controller.CurrentDrinkState.Syrup, Is.EqualTo(DrinkSyrupKind.None));
                Assert.That(controller.CurrentDefinition, Is.SameAs(cupLidDefinition));

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Coffee), Is.True);
                Assert.That(controller.CurrentDefinition, Is.SameAs(coffeeDefinition));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(coffeeDefinition);
                Object.DestroyImmediate(cupLidDefinition);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(coffeePrefab);
                Object.DestroyImmediate(cupLidPrefab);
                Object.DestroyImmediate(cupPrefab);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void DefaultDrinkVisualCatalogUsesCompositeCupWithLidVisual()
        {
            DrinkVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<DrinkVisualCatalog>(
                "Assets/Interaction/Cooking/DrinkVisualCatalog_Default.asset");
            PickupItemDefinition emptyCup = AssetDatabase.LoadAssetAtPath<PickupItemDefinition>(
                "Assets/Interaction/Cooking/PickupItemDefinition_EmptyCup.asset");
            PickupItemDefinition cupWithLid = AssetDatabase.LoadAssetAtPath<PickupItemDefinition>(
                "Assets/Interaction/Cooking/PickupItemDefinition_CupWithLid.asset");

            Assert.That(catalog, Is.Not.Null);
            Assert.That(emptyCup, Is.Not.Null);
            Assert.That(cupWithLid, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(emptyCup.HeldItemPrefab), Is.EqualTo("Assets/Models/Props/Items/Coffe_Cup.fbx"));
            Assert.That(emptyCup.HeldLocalEulerAngles.x, Is.EqualTo(195.2f).Within(0.001f));
            Assert.That(emptyCup.HeldLocalEulerAngles.y, Is.EqualTo(180f).Within(0.001f));
            Assert.That(emptyCup.HeldLocalEulerAngles.z, Is.EqualTo(180f).Within(0.001f));
            Assert.That(AssetDatabase.GetAssetPath(cupWithLid.HeldItemPrefab), Is.EqualTo("Assets/Interaction/Cooking/PickupVisual_CupWithLid.prefab"));

            var cupOnly = DrinkState.Empty;
            Assert.That(cupOnly.TryApply(DrinkIngredient.Cup), Is.True);

            Assert.That(catalog.Resolve(cupOnly), Is.SameAs(emptyCup));

            var cupWithLidOnly = cupOnly;
            Assert.That(cupWithLidOnly.TryApply(DrinkIngredient.Lid), Is.True);

            Assert.That(catalog.Resolve(cupWithLidOnly), Is.SameAs(cupWithLid));

            var cupLidCoffee = cupWithLidOnly;
            Assert.That(cupLidCoffee.TryApply(DrinkIngredient.Coffee), Is.True);

            Assert.That(catalog.Resolve(cupLidCoffee), Is.SameAs(cupWithLid));
        }

        [Test]
        public void HeldItemControllerPublishesDrinkStateChangedWhenIngredientApplies()
        {
            var actor = new GameObject("Actor");
            var socket = new GameObject("RightHandSocket");
            var cupPrefab = new GameObject("Cup Visual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();
            DrinkStateChangedEvent capturedEvent = null;
            int eventCount = 0;

            try
            {
                GameEventBus.Initialize(new R3EventBus());

                socket.transform.SetParent(actor.transform);
                cupDefinition.SetForTests("cup-visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);

                using (GameEventBus.Subscribe<DrinkStateChangedEvent>(gameEvent =>
                {
                    capturedEvent = gameEvent;
                    eventCount++;
                }))
                {
                    Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);
                }

                Assert.That(eventCount, Is.EqualTo(1));
                Assert.That(capturedEvent.Controller, Is.SameAs(controller));
                Assert.That(capturedEvent.Ingredient, Is.EqualTo(DrinkIngredient.Cup));
                Assert.That(capturedEvent.PreviousState, Is.EqualTo(DrinkState.Empty));
                Assert.That(capturedEvent.CurrentState.HasCup, Is.True);
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(cupPrefab);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void HeldItemControllerAppliesIngredientWhenCatalogHasNoMoreSpecificVisual()
        {
            var actor = new GameObject("Actor");
            var socket = new GameObject("RightHandSocket");
            var cupPrefab = new GameObject("Cup Visual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();

            try
            {
                socket.transform.SetParent(actor.transform);
                cupDefinition.SetForTests("cup-visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);

                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Cup), Is.True);
                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Coffee), Is.True);
                Assert.That(controller.TryApplyDrinkIngredient(DrinkIngredient.Syrup1), Is.True);

                Assert.That(controller.CurrentDrinkState.HasCoffee, Is.True);
                Assert.That(controller.CurrentDrinkState.Syrup, Is.EqualTo(DrinkSyrupKind.Syrup1));
                Assert.That(controller.CurrentDefinition, Is.SameAs(cupDefinition));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(cupPrefab);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void DrinkStateConsoleLoggerWritesCurrentStateWhenEventArrives()
        {
            var listener = new GameObject("Drink State Logger");
            var actor = new GameObject("Drink Actor");
            var currentState = DrinkState.Empty;

            try
            {
                GameEventBus.Initialize(new R3EventBus());

                var controller = actor.AddComponent<HeldItemController>();
                listener.AddComponent<DrinkStateConsoleLogger>();
                currentState.TryApply(DrinkIngredient.Cup);
                currentState.TryApply(DrinkIngredient.Coffee);
                currentState.TryApply(DrinkIngredient.Milk);
                currentState.TryApply(DrinkIngredient.Syrup2);

                LogAssert.Expect(
                    LogType.Log,
                    "[Drink] Source=Drink Actor | Ingredient=Syrup2 | Cup=Yes | Coffee=Yes | Milk=Yes | Lid=No | Syrup=Syrup2");

                GameEventBus.Publish(new DrinkStateChangedEvent(
                    controller,
                    DrinkIngredient.Syrup2,
                    DrinkState.Empty,
                    currentState));
            }
            finally
            {
                GameEventBus.Reset();
                Object.DestroyImmediate(listener);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ApplyDrinkIngredientActionInvokesSuccessOnlyWhenIngredientApplies()
        {
            var actor = new GameObject("Actor");
            var station = new GameObject("Coffee Machine");
            var socket = new GameObject("RightHandSocket");
            var cupPrefab = new GameObject("Cup Visual");
            var coffeePrefab = new GameObject("Coffee Visual");
            var cupDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var coffeeDefinition = ScriptableObject.CreateInstance<PickupItemDefinition>();
            var catalog = ScriptableObject.CreateInstance<DrinkVisualCatalog>();
            int successCount = 0;

            try
            {
                socket.transform.SetParent(actor.transform);
                cupDefinition.SetForTests("cup-visual", cupPrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                coffeeDefinition.SetForTests("coffee-visual", coffeePrefab, Vector3.zero, Vector3.zero, Vector3.one, true, true);
                catalog.SetRulesForTests(
                    new DrinkVisualRule(1, true, false, false, false, DrinkSyrupMatch.Any, cupDefinition),
                    new DrinkVisualRule(2, true, false, true, false, DrinkSyrupMatch.Any, coffeeDefinition));

                var controller = actor.AddComponent<HeldItemController>();
                controller.SetSocketForTests(socket.transform);
                controller.SetDrinkVisualCatalogForTests(catalog);

                var action = station.AddComponent<ApplyDrinkIngredientAction>();
                action.SetHeldItemControllerForTests(controller);
                action.SetIngredientForTests(DrinkIngredient.Coffee);
                UnityEvent successEvent = new UnityEvent();
                successEvent.AddListener(() => successCount++);
                action.SetSuccessEventForTests(successEvent);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.False);
                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));
                Assert.That(successCount, Is.EqualTo(0));

                controller.TryApplyDrinkIngredient(DrinkIngredient.Cup);

                Assert.That(action.CanExecute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.None, 1f)), Is.True);
                action.Execute(new InteractionRequest(actor, actor.transform, null, InteractionInputPhase.Performed, 1f));

                Assert.That(successCount, Is.EqualTo(1));
                Assert.That(controller.CurrentDrinkState.HasCoffee, Is.True);
                Assert.That(controller.CurrentDefinition, Is.SameAs(coffeeDefinition));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(coffeeDefinition);
                Object.DestroyImmediate(cupDefinition);
                Object.DestroyImmediate(coffeePrefab);
                Object.DestroyImmediate(cupPrefab);
                Object.DestroyImmediate(station);
                Object.DestroyImmediate(actor);
            }
        }
    }
}

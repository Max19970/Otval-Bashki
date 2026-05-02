using System.Linq;
using NUnit.Framework;
using Otval.Interaction;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientSceneSetupTests
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";

        [Test]
        public void MainSceneWiresClientQueueAndDrinkStations()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            var queue = FindSceneComponent<ClientQueueController>();
            var pool = FindSceneComponent<NpcPool>();
            var heldItemController = FindSceneComponent<HeldItemController>();
            ApplyDrinkIngredientAction[] drinkActions = FindSceneComponents<ApplyDrinkIngredientAction>();

            Assert.That(queue, Is.Not.Null);
            Assert.That(queue.OrderConfig, Is.Not.Null);
            Assert.That(queue.OrderConfig.TryResolveOrder(out PickupItemDefinition orderItem, out Sprite _), Is.True);
            Assert.That(orderItem, Is.Not.Null);
            Assert.That(FindSceneComponent<ClientDrinkOfferConsoleLogger>(), Is.Not.Null);
            Assert.That(FindSceneComponent<ClientLevelProgressConsoleLogger>(), Is.Not.Null);
            Assert.That(pool, Is.Not.Null);
            Assert.That(heldItemController, Is.Not.Null);
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Coffee_NoCap_Stack"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Coffe_Cap_Stack"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("MilkStack"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Coffee_Machine"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Syrop"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Syrop.001"));
            Assert.That(drinkActions.Select(action => action.name), Has.Member("Syrop.002"));
            Assert.That(drinkActions.Length, Is.GreaterThanOrEqualTo(7));
            Assert.That(heldItemController.Socket, Is.Not.Null);
        }

        private static T FindSceneComponent<T>() where T : Component
        {
            return FindSceneComponents<T>().FirstOrDefault();
        }

        private static T[] FindSceneComponents<T>() where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>()
                .Where(component => component != null && component.gameObject.scene.path == MainScenePath)
                .ToArray();
        }
    }
}

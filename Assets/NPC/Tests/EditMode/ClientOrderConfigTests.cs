using System;
using System.Collections.Generic;
using NUnit.Framework;
using Otval.Interaction;
using UnityEngine;

namespace Otval.NPC.Tests
{
    public sealed class ClientOrderConfigTests
    {
        [TestCase(ClientOrderKind.SimpleCoffee, false, DrinkSyrupKind.None)]
        [TestCase(ClientOrderKind.CoffeeWithMilk, true, DrinkSyrupKind.None)]
        [TestCase(ClientOrderKind.CoffeeWithSyrup1, false, DrinkSyrupKind.Syrup1)]
        [TestCase(ClientOrderKind.CoffeeWithSyrup2, false, DrinkSyrupKind.Syrup2)]
        [TestCase(ClientOrderKind.CoffeeWithSyrup3, false, DrinkSyrupKind.Syrup3)]
        [TestCase(ClientOrderKind.RafWithSyrup1, true, DrinkSyrupKind.Syrup1)]
        [TestCase(ClientOrderKind.RafWithSyrup2, true, DrinkSyrupKind.Syrup2)]
        [TestCase(ClientOrderKind.RafWithSyrup3, true, DrinkSyrupKind.Syrup3)]
        public void OrderKindBuildsExpectedRequiredDrinkState(ClientOrderKind kind, bool hasMilk, DrinkSyrupKind syrup)
        {
            DrinkState state = ClientOrderRecipe.CreateRequiredState(kind);

            Assert.That(state.HasCup, Is.True);
            Assert.That(state.HasLid, Is.True);
            Assert.That(state.HasCoffee, Is.True);
            Assert.That(state.HasMilk, Is.EqualTo(hasMilk));
            Assert.That(state.Syrup, Is.EqualTo(syrup));
        }

        [Test]
        public void ResolveOrderUsesWeightedEntriesWhenNoMinimumIsUrgent()
        {
            var config = ScriptableObject.CreateInstance<ClientOrderConfig>();

            try
            {
                config.SetDrinkOrdersForTests(
                    new ClientDrinkOrderOption(ClientOrderKind.SimpleCoffee, null, null, 0f, 0),
                    new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithMilk, null, null, 10f, 0));

                var counts = new int[ClientOrderRecipe.KindCount];

                Assert.That(config.TryResolveOrder(0, 5, counts, new System.Random(0), out ClientOrderRequest order), Is.True);
                Assert.That(order.Kind, Is.EqualTo(ClientOrderKind.CoffeeWithMilk));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ResolveOrderForcesMinimumCountsBeforeLevelOrderLimitRunsOut()
        {
            var config = ScriptableObject.CreateInstance<ClientOrderConfig>();

            try
            {
                config.SetDrinkOrdersForTests(
                    new ClientDrinkOrderOption(ClientOrderKind.SimpleCoffee, null, null, 0f, 1),
                    new ClientDrinkOrderOption(ClientOrderKind.RafWithSyrup2, null, null, 0f, 1),
                    new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithMilk, null, null, 100f, 0));

                var counts = new int[ClientOrderRecipe.KindCount];
                var selectedKinds = new HashSet<ClientOrderKind>();

                for (var spawned = 0; spawned < 2; spawned++)
                {
                    Assert.That(config.TryResolveOrder(spawned, 2, counts, new System.Random(spawned), out ClientOrderRequest order), Is.True);
                    selectedKinds.Add(order.Kind);
                    counts[(int)order.Kind]++;
                }

                Assert.That(selectedKinds, Contains.Item(ClientOrderKind.SimpleCoffee));
                Assert.That(selectedKinds, Contains.Item(ClientOrderKind.RafWithSyrup2));
                Assert.That(selectedKinds, Has.No.Member(ClientOrderKind.CoffeeWithMilk));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ResolveOrderUsesScriptedDrinkOrderForSpawnIndexBeforeWeightedOrders()
        {
            var config = ScriptableObject.CreateInstance<ClientOrderConfig>();

            try
            {
                config.SetScriptedDrinkOrdersForTests(
                    ClientOrderKind.SimpleCoffee,
                    ClientOrderKind.RafWithSyrup3);
                config.SetDrinkOrdersForTests(
                    new ClientDrinkOrderOption(ClientOrderKind.CoffeeWithMilk, null, null, 100f, 0));

                var counts = new int[ClientOrderRecipe.KindCount];

                Assert.That(config.TryResolveOrder(1, 5, counts, new System.Random(0), out ClientOrderRequest order), Is.True);
                Assert.That(order.Kind, Is.EqualTo(ClientOrderKind.RafWithSyrup3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
    }
}

using NUnit.Framework;
using Otval.Interaction;
using System.Reflection;
using UnityEngine;

namespace Otval.Interaction.Tests
{
    public sealed class InteractionOutlineTests
    {
        [TearDown]
        public void TearDown()
        {
            InteractionOutlineController.ClearImmediate();
        }

        [Test]
        public void TargetCollectsChildRenderersWhenEnabled()
        {
            var root = new GameObject("Root");
            var child = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                child.transform.SetParent(root.transform);
                var target = root.AddComponent<InteractionOutlineTarget>();

                Renderer[] renderers = target.GetRenderers();

                Assert.That(renderers, Has.Length.EqualTo(1));
                Assert.That(renderers[0], Is.SameAs(child.GetComponent<Renderer>()));
            }
            finally
            {
                Object.DestroyImmediate(child);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ControllerFadesActiveTargetInAndOut()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);

            try
            {
                var target = root.AddComponent<InteractionOutlineTarget>();
                target.SetTimingsForTests(0.5f, 0.25f);

                InteractionOutlineController.SetActiveTarget(target);
                InteractionOutlineController.Step(0.25f, 0f);

                Assert.That(InteractionOutlineController.Intensity, Is.EqualTo(0.5f).Within(0.001f));

                InteractionOutlineController.SetActiveTarget(null);
                InteractionOutlineController.Step(0.125f, 0f);

                Assert.That(InteractionOutlineController.Intensity, Is.EqualTo(0.25f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ControllerSnapshotUsesTargetStyleAndRenderers()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material = new Material(Shader.Find("Otval/Interaction/Outline Composite"));

            try
            {
                var target = root.AddComponent<InteractionOutlineTarget>();
                target.SetStyleForTests(Color.cyan, 3f, 0.25f, 2f);
                target.SetMaterialForTests(material);
                InteractionOutlineController.SetActiveTarget(target);
                InteractionOutlineController.Step(1f, 0.5f);

                InteractionOutlineSnapshot snapshot = InteractionOutlineController.GetSnapshot();

                Assert.That(snapshot.IsVisible, Is.True);
                Assert.That(snapshot.Renderers, Has.Length.EqualTo(1));
                Assert.That(snapshot.Color, Is.EqualTo(Color.cyan));
                Assert.That(snapshot.Width, Is.EqualTo(3f));
                Assert.That(snapshot.PulseStrength, Is.EqualTo(0.25f));
                Assert.That(snapshot.PulsePhase, Is.EqualTo(1f).Within(0.001f));
                Assert.That(snapshot.OutlineMaterial, Is.SameAs(material));
            }
            finally
            {
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererFeatureUsesRuntimeCopyForCustomOutlineMaterial()
        {
            var defaultMaterial = new Material(Shader.Find("Otval/Interaction/Outline Composite"));
            var customMaterial = new Material(Shader.Find("Otval/Interaction/Outline Glow Composite"));

            try
            {
                System.Type passType = typeof(InteractionOutlineRendererFeature).GetNestedType("OutlinePass", BindingFlags.NonPublic);
                Assert.That(passType, Is.Not.Null);
                object pass = System.Activator.CreateInstance(passType, true);
                MethodInfo method = passType.GetMethod("ResolveCompositeMaterial", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);

                var resolved = (Material)method.Invoke(pass, new object[] { defaultMaterial, customMaterial });

                Assert.That(resolved, Is.Not.SameAs(customMaterial));
                Assert.That(resolved.shader, Is.SameAs(customMaterial.shader));
                Assert.That(resolved.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            }
            finally
            {
                Object.DestroyImmediate(defaultMaterial);
                Object.DestroyImmediate(customMaterial);
            }
        }

        [Test]
        public void ControllerPrunesDestroyedTargetReferences()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var target = root.AddComponent<InteractionOutlineTarget>();
            FieldInfo activeTargetField = typeof(InteractionOutlineController).GetField("activeTarget", BindingFlags.Static | BindingFlags.NonPublic);

            InteractionOutlineController.SetActiveTarget(target);
            Object.DestroyImmediate(root);

            InteractionOutlineSnapshot snapshot = InteractionOutlineController.GetSnapshot();

            Assert.That(snapshot.IsVisible, Is.False);
            Assert.That(activeTargetField.GetValue(null), Is.Null);
        }
    }
}

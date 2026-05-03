using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Otval.Cutscenes.Tests
{
    public sealed class CutsceneCatalogTests
    {
        [Test]
        public void TryGetDefinitionReturnsDefinitionById()
        {
            CutsceneDefinition intro = CreateDefinition("intro");
            CutsceneDefinition outro = CreateDefinition("outro");
            CutsceneCatalog catalog = CreateCatalog(intro, outro);

            try
            {
                bool found = catalog.TryGetDefinition("intro", out CutsceneDefinition result);

                Assert.That(found, Is.True);
                Assert.That(result, Is.SameAs(intro));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(outro);
                Object.DestroyImmediate(intro);
            }
        }

        [Test]
        public void TryGetDefinitionRejectsBlankId()
        {
            CutsceneDefinition intro = CreateDefinition("intro");
            CutsceneCatalog catalog = CreateCatalog(intro);

            try
            {
                bool found = catalog.TryGetDefinition(" ", out CutsceneDefinition result);

                Assert.That(found, Is.False);
                Assert.That(result, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(intro);
            }
        }

        [Test]
        public void HasDuplicateIdsDetectsRepeatedNonBlankIds()
        {
            CutsceneDefinition first = CreateDefinition("intro");
            CutsceneDefinition second = CreateDefinition("intro");
            CutsceneCatalog catalog = CreateCatalog(first, second);

            try
            {
                Assert.That(catalog.HasDuplicateIds(), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(first);
            }
        }

        private static CutsceneDefinition CreateDefinition(string id)
        {
            var definition = ScriptableObject.CreateInstance<CutsceneDefinition>();
            SetPrivateField(definition, "id", id);
            return definition;
        }

        private static CutsceneCatalog CreateCatalog(params CutsceneDefinition[] definitions)
        {
            var catalog = ScriptableObject.CreateInstance<CutsceneCatalog>();
            SetPrivateField(catalog, "definitions", definitions);
            return catalog;
        }

        private static void SetPrivateField<TTarget, TValue>(TTarget target, string fieldName, TValue value)
        {
            FieldInfo field = typeof(TTarget).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(target, value);
        }
    }
}

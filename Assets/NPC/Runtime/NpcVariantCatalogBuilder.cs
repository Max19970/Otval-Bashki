using System;
using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    public static class NpcVariantCatalogBuilder
    {
        public static IReadOnlyList<NpcVariantDefinition> Build(NpcPartCatalog catalog, NpcSex sex = NpcSex.Any)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var variants = new List<NpcVariantDefinition>();

            if (sex is NpcSex.Any or NpcSex.Male)
            {
                AddVariants(variants, NpcSex.Male, catalog.MaleBodies, catalog.MaleHeads);
            }

            if (sex is NpcSex.Any or NpcSex.Female)
            {
                AddVariants(variants, NpcSex.Female, catalog.FemaleBodies, catalog.FemaleHeads);
            }

            return variants;
        }

        private static void AddVariants(List<NpcVariantDefinition> variants, NpcSex sex, NpcPartDefinition[] bodies, NpcPartDefinition[] heads)
        {
            var validBodies = FilterValidParts(bodies);
            var validHeads = FilterValidParts(heads);

            if (validBodies.Count == 0 || validHeads.Count == 0)
            {
                Debug.LogWarning($"NPC variant catalog skipped {sex}: requires at least one body and one head.");
                return;
            }

            for (var bodyIndex = 0; bodyIndex < validBodies.Count; bodyIndex++)
            {
                for (var headIndex = 0; headIndex < validHeads.Count; headIndex++)
                {
                    variants.Add(new NpcVariantDefinition(sex, validBodies[bodyIndex], validHeads[headIndex], bodyIndex, headIndex));
                }
            }
        }

        private static List<NpcPartDefinition> FilterValidParts(NpcPartDefinition[] parts)
        {
            var validParts = new List<NpcPartDefinition>();
            if (parts == null)
            {
                return validParts;
            }

            foreach (var part in parts)
            {
                if (part.IsValid)
                {
                    validParts.Add(part);
                }
            }

            return validParts;
        }
    }
}

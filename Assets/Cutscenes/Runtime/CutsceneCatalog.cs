using System.Collections.Generic;
using UnityEngine;

namespace Otval.Cutscenes
{
    [CreateAssetMenu(menuName = "Otval/Cutscenes/Cutscene Catalog", fileName = "CutsceneCatalog")]
    public sealed class CutsceneCatalog : ScriptableObject
    {
        [SerializeField] private CutsceneDefinition[] definitions = new CutsceneDefinition[0];

        public IReadOnlyList<CutsceneDefinition> Definitions => definitions;

        public bool TryGetDefinition(string id, out CutsceneDefinition definition)
        {
            definition = null;

            if (string.IsNullOrWhiteSpace(id) || definitions == null)
            {
                return false;
            }

            for (int i = 0; i < definitions.Length; i++)
            {
                CutsceneDefinition candidate = definitions[i];

                if (candidate != null && string.Equals(candidate.Id, id, System.StringComparison.Ordinal))
                {
                    definition = candidate;
                    return true;
                }
            }

            return false;
        }

        public bool HasDuplicateIds()
        {
            if (definitions == null || definitions.Length <= 1)
            {
                return false;
            }

            var seenIds = new HashSet<string>();

            for (int i = 0; i < definitions.Length; i++)
            {
                CutsceneDefinition definition = definitions[i];

                if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
                {
                    continue;
                }

                if (!seenIds.Add(definition.Id))
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        public void SetDefinitionsForTests(params CutsceneDefinition[] definitions)
        {
            this.definitions = definitions;
        }
#endif
    }
}

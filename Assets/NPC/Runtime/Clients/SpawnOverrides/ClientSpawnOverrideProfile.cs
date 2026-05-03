using UnityEngine;

namespace Otval.NPC
{
    [CreateAssetMenu(menuName = "Otval/NPC/Client Spawn Override", fileName = "ClientSpawnOverrideProfile")]
    public sealed class ClientSpawnOverrideProfile : ScriptableObject
    {
        [SerializeField] private NpcVariantFilterProfile variantFilter;
        [SerializeField] private ClientSpawnCondition[] conditions;
        [SerializeField] private ClientSpawnModifier[] modifiers;

        public NpcVariantFilterProfile VariantFilter => variantFilter;

        public bool IsMatch(
            int queueIndex,
            int totalSpawnedClientCount,
            int maxClientsPerLevel)
        {
            if (conditions == null)
            {
                return true;
            }

            for (var i = 0; i < conditions.Length; i++)
            {
                if (!IsConditionMatch(conditions[i], queueIndex, totalSpawnedClientCount, maxClientsPerLevel))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsConditionMatch(
            ClientSpawnCondition condition,
            int queueIndex,
            int totalSpawnedClientCount,
            int maxClientsPerLevel)
        {
            if (condition == null)
            {
                return true;
            }

            var matchedKnownRequirement = false;

            if (condition is IClientSpawnQueueIndexCondition queueIndexCondition)
            {
                matchedKnownRequirement = true;
                if (!queueIndexCondition.IsMatch(queueIndex))
                {
                    return false;
                }
            }

            if (condition is IClientSpawnLevelProgressCondition levelProgressCondition)
            {
                matchedKnownRequirement = true;
                if (!levelProgressCondition.IsMatch(totalSpawnedClientCount, maxClientsPerLevel))
                {
                    return false;
                }
            }

            return matchedKnownRequirement;
        }

        public void ApplyModifiers(ClientNpc client)
        {
            if (modifiers == null)
            {
                return;
            }

            for (var i = 0; i < modifiers.Length; i++)
            {
                modifiers[i]?.Apply(client);
            }
        }

#if UNITY_EDITOR
        public void SetForTests(NpcVariantFilterProfile variantFilter, params ClientSpawnCondition[] conditions)
        {
            this.variantFilter = variantFilter;
            this.conditions = conditions;
            modifiers = null;
        }

        public void SetForTests(
            NpcVariantFilterProfile variantFilter,
            ClientSpawnCondition[] conditions,
            params ClientSpawnModifier[] modifiers)
        {
            this.variantFilter = variantFilter;
            this.conditions = conditions;
            this.modifiers = modifiers;
        }
#endif
    }
}

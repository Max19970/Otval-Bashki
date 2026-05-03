using System.Collections.Generic;
using UnityEngine;

namespace Otval.NPC
{
    public abstract class ClientQueueMatchingSelectionStrategy : ClientQueueSelectionStrategy
    {
        [SerializeField] private ClientQueueSelectionCondition[] conditions;

        protected bool Matches(ClientNpc client)
        {
            if (!IsSelectable(client))
            {
                return false;
            }

            if (conditions == null)
            {
                return true;
            }

            for (var i = 0; i < conditions.Length; i++)
            {
                if (conditions[i] != null && !conditions[i].IsMatch(client))
                {
                    return false;
                }
            }

            return true;
        }

#if UNITY_EDITOR
        public void SetConditionsForTests(params ClientQueueSelectionCondition[] conditions)
        {
            this.conditions = conditions;
        }
#endif
    }
}

using System;
using UnityEngine;

namespace Otval.Interaction
{
    public enum DrinkSyrupMatch
    {
        Any = 0,
        None = 1,
        Syrup1 = 2,
        Syrup2 = 3,
        Syrup3 = 4
    }

    [Serializable]
    public sealed class DrinkVisualRule
    {
        [SerializeField] private int priority;
        [SerializeField] private bool requireCup;
        [SerializeField] private bool requireLid;
        [SerializeField] private bool requireCoffee;
        [SerializeField] private bool requireMilk;
        [SerializeField] private bool forbidCup;
        [SerializeField] private bool forbidLid;
        [SerializeField] private bool forbidCoffee;
        [SerializeField] private bool forbidMilk;
        [SerializeField] private DrinkSyrupMatch syrupMatch;
        [SerializeField] private PickupItemDefinition definition;

        public DrinkVisualRule()
        {
        }

        public DrinkVisualRule(
            int priority,
            bool requireCup,
            bool requireLid,
            bool requireCoffee,
            bool requireMilk,
            DrinkSyrupMatch syrupMatch,
            PickupItemDefinition definition,
            bool forbidCup = false,
            bool forbidLid = false,
            bool forbidCoffee = false,
            bool forbidMilk = false)
        {
            this.priority = priority;
            this.requireCup = requireCup;
            this.requireLid = requireLid;
            this.requireCoffee = requireCoffee;
            this.requireMilk = requireMilk;
            this.forbidCup = forbidCup;
            this.forbidLid = forbidLid;
            this.forbidCoffee = forbidCoffee;
            this.forbidMilk = forbidMilk;
            this.syrupMatch = syrupMatch;
            this.definition = definition;
        }

        public int Priority => priority;
        public PickupItemDefinition Definition => definition;

        public bool Matches(DrinkState state)
        {
            return definition != null
                && (!requireCup || state.HasCup)
                && (!requireLid || state.HasLid)
                && (!requireCoffee || state.HasCoffee)
                && (!requireMilk || state.HasMilk)
                && (!forbidCup || !state.HasCup)
                && (!forbidLid || !state.HasLid)
                && (!forbidCoffee || !state.HasCoffee)
                && (!forbidMilk || !state.HasMilk)
                && MatchesSyrup(state.Syrup);
        }

        private bool MatchesSyrup(DrinkSyrupKind syrup)
        {
            switch (syrupMatch)
            {
                case DrinkSyrupMatch.Any:
                    return true;
                case DrinkSyrupMatch.None:
                    return syrup == DrinkSyrupKind.None;
                case DrinkSyrupMatch.Syrup1:
                    return syrup == DrinkSyrupKind.Syrup1;
                case DrinkSyrupMatch.Syrup2:
                    return syrup == DrinkSyrupKind.Syrup2;
                case DrinkSyrupMatch.Syrup3:
                    return syrup == DrinkSyrupKind.Syrup3;
                default:
                    return false;
            }
        }
    }

    [CreateAssetMenu(menuName = "Otval/Interaction/Drink Visual Catalog")]
    public sealed class DrinkVisualCatalog : ScriptableObject
    {
        [SerializeField] private DrinkVisualRule[] rules;

        public PickupItemDefinition Resolve(DrinkState state)
        {
            PickupItemDefinition bestDefinition = null;
            int bestPriority = int.MinValue;

            if (rules == null)
            {
                return null;
            }

            for (int i = 0; i < rules.Length; i++)
            {
                DrinkVisualRule rule = rules[i];

                if (rule != null && rule.Priority >= bestPriority && rule.Matches(state))
                {
                    bestDefinition = rule.Definition;
                    bestPriority = rule.Priority;
                }
            }

            return bestDefinition;
        }

#if UNITY_EDITOR
        public void SetRulesForTests(params DrinkVisualRule[] rules)
        {
            this.rules = rules;
        }
#endif
    }
}

using System;
using UnityEngine;

namespace Otval.Interaction
{
    [Serializable]
    public struct DrinkState : IEquatable<DrinkState>
    {
        [SerializeField] private bool hasCup;
        [SerializeField] private bool hasLid;
        [SerializeField] private bool hasCoffee;
        [SerializeField] private bool hasMilk;
        [SerializeField] private DrinkSyrupKind syrup;

        public static DrinkState Empty => default;

        public bool HasCup => hasCup;
        public bool HasLid => hasLid;
        public bool HasCoffee => hasCoffee;
        public bool HasMilk => hasMilk;
        public DrinkSyrupKind Syrup => syrup;

        public bool HasIngredient(DrinkIngredient ingredient)
        {
            switch (ingredient)
            {
                case DrinkIngredient.Cup:
                    return hasCup;
                case DrinkIngredient.Lid:
                    return hasLid;
                case DrinkIngredient.Coffee:
                    return hasCoffee;
                case DrinkIngredient.Milk:
                    return hasMilk;
                case DrinkIngredient.Syrup1:
                    return syrup == DrinkSyrupKind.Syrup1;
                case DrinkIngredient.Syrup2:
                    return syrup == DrinkSyrupKind.Syrup2;
                case DrinkIngredient.Syrup3:
                    return syrup == DrinkSyrupKind.Syrup3;
                default:
                    return false;
            }
        }

        public bool CanApply(DrinkIngredient ingredient)
        {
            switch (ingredient)
            {
                case DrinkIngredient.Cup:
                    return !hasCup;
                case DrinkIngredient.Lid:
                    return !hasLid;
                case DrinkIngredient.Coffee:
                    return hasCup && !hasCoffee;
                case DrinkIngredient.Milk:
                    return hasCup && hasCoffee && !hasMilk;
                case DrinkIngredient.Syrup1:
                case DrinkIngredient.Syrup2:
                case DrinkIngredient.Syrup3:
                    return hasCup && hasCoffee && syrup == DrinkSyrupKind.None;
                default:
                    return false;
            }
        }

        public bool TryApply(DrinkIngredient ingredient)
        {
            if (!CanApply(ingredient))
            {
                return false;
            }

            switch (ingredient)
            {
                case DrinkIngredient.Cup:
                    hasCup = true;
                    return true;
                case DrinkIngredient.Lid:
                    hasLid = true;
                    return true;
                case DrinkIngredient.Coffee:
                    hasCoffee = true;
                    return true;
                case DrinkIngredient.Milk:
                    hasMilk = true;
                    return true;
                case DrinkIngredient.Syrup1:
                    syrup = DrinkSyrupKind.Syrup1;
                    return true;
                case DrinkIngredient.Syrup2:
                    syrup = DrinkSyrupKind.Syrup2;
                    return true;
                case DrinkIngredient.Syrup3:
                    syrup = DrinkSyrupKind.Syrup3;
                    return true;
                default:
                    return false;
            }
        }

        public bool Equals(DrinkState other)
        {
            return hasCup == other.hasCup
                && hasLid == other.hasLid
                && hasCoffee == other.hasCoffee
                && hasMilk == other.hasMilk
                && syrup == other.syrup;
        }

        public override bool Equals(object obj)
        {
            return obj is DrinkState other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + hasCup.GetHashCode();
                hash = hash * 31 + hasLid.GetHashCode();
                hash = hash * 31 + hasCoffee.GetHashCode();
                hash = hash * 31 + hasMilk.GetHashCode();
                hash = hash * 31 + syrup.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(DrinkState left, DrinkState right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(DrinkState left, DrinkState right)
        {
            return !left.Equals(right);
        }
    }
}

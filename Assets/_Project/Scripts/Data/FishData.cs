using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// One fish species. Create via: Assets > Create > Fishing > Fish.
    /// Remember to add new fish to the FishDatabase asset so the game can find them.
    /// </summary>
    [CreateAssetMenu(fileName = "Fish_New", menuName = "Fishing/Fish")]
    public class FishData : ScriptableObject
    {
        [Header("Display")]
        public string displayName = "New Fish";
        public Sprite icon;
        [TextArea] public string description;

        [Header("Rarity")]
        public Rarity rarity = Rarity.Common;

        [Tooltip("Multiplies the rarity's minigame difficulty (Phase 2). 1 = normal.")]
        public float difficultyMultiplier = 1f;

        [Header("Weight & Price")]
        [Min(0.01f)] public float minWeight = 0.5f;
        [Min(0.01f)] public float maxWeight = 2f;
        [Tooltip("Dollars per kilogram, before the rarity multiplier.")]
        [Min(0f)] public float pricePerKg = 5f;

        [Header("Where it lives")]
        [Tooltip("Island numbers (1-5) this fish can be caught on.")]
        public int[] islands = { 1 };

        /// <summary>True if this fish can bite on the given island number.</summary>
        public bool AppearsOn(int islandNumber)
        {
            if (islands == null) return false;
            foreach (int i in islands)
            {
                if (i == islandNumber) return true;
            }
            return false;
        }

        /// <summary>Random weight between min and max (kg).</summary>
        public float RollWeight() => Random.Range(minWeight, Mathf.Max(minWeight, maxWeight));

        /// <summary>Sell price for a fish of this species with the given weight.</summary>
        public int GetPrice(float weight, RarityTable rarityTable)
        {
            float multiplier = rarityTable != null ? rarityTable.GetMultiplier(rarity) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(weight * pricePerKg * multiplier));
        }

        private void OnValidate()
        {
            if (maxWeight < minWeight) maxWeight = minWeight;
        }
    }
}

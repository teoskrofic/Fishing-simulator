using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Decides WHICH fish bites. Pure logic, no MonoBehaviour, so it is easy to test and rebalance.
    /// </summary>
    public static class CatchCalculator
    {
        /// <summary>
        /// ===== THE LUCK FORMULA (rebalance here or in the RarityTable asset) =====
        ///
        /// totalLuck = rod luck + bait luck (Phase 4). Right now it is 0 unless you set
        /// "Debug Luck" on the FishingController.
        ///
        /// For each rarity:
        ///     weight = baseWeight + totalLuck * weightPerLuck
        ///     weight = clamp(weight, minWeight, maxWeight)
        ///
        /// Default numbers in the RarityTable:
        ///     Common     60  - 0.80 per luck   (never below 10)
        ///     Uncommon   25  + 0.35 per luck
        ///     Rare       10  + 0.25 per luck
        ///     Epic        4  + 0.12 per luck   (max 12)
        ///     Legendary   1  + 0.05 per luck   (max 4, so it always stays rare)
        ///
        /// Weights are relative: chance = weight / sum of all weights.
        /// Example: luck 0 -> Common 60%, Legendary 1%. Luck 75 (best rod + best bait) -> Common ~9%, Legendary ~4%.
        /// </summary>
        public static float[] GetRarityWeights(float totalLuck, RarityTable table)
        {
            int count = System.Enum.GetValues(typeof(Rarity)).Length;
            var weights = new float[count];
            for (int i = 0; i < count; i++)
            {
                RarityTable.Entry e = table.Get((Rarity)i);
                float w = e.baseWeight + totalLuck * e.weightPerLuck;
                weights[i] = Mathf.Clamp(w, e.minWeight, e.maxWeight);
            }
            return weights;
        }

        /// <summary>Weighted random pick of a rarity.</summary>
        public static Rarity RollRarity(float totalLuck, RarityTable table)
        {
            float[] weights = GetRarityWeights(totalLuck, table);
            float sum = 0f;
            foreach (float w in weights) sum += w;

            float roll = Random.value * sum;
            for (int i = 0; i < weights.Length; i++)
            {
                if (roll < weights[i]) return (Rarity)i;
                roll -= weights[i];
            }
            return Rarity.Common;
        }

        /// <summary>
        /// Picks a random fish of the given rarity from this island's pool.
        /// If the island has no fish of that rarity, it falls back to the next LOWER rarity
        /// (Epic -> Rare -> ...). If nothing lower exists either, it tries higher ones.
        /// </summary>
        public static FishData PickFish(List<FishData> pool, Rarity rarity)
        {
            if (pool == null || pool.Count == 0) return null;

            for (int r = (int)rarity; r >= 0; r--)
            {
                FishData f = RandomOfRarity(pool, (Rarity)r);
                if (f != null) return f;
            }
            for (int r = (int)rarity + 1; r <= (int)Rarity.Legendary; r++)
            {
                FishData f = RandomOfRarity(pool, (Rarity)r);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>Full roll: rarity -> species -> weight -> price. Returns null if the island has no fish.</summary>
        public static CaughtFish RollCatch(FishDatabase database, RarityTable table, int islandNumber, float totalLuck)
        {
            if (database == null || table == null) return null;

            List<FishData> pool = database.GetPool(islandNumber);
            Rarity rarity = RollRarity(totalLuck, table);
            FishData fish = PickFish(pool, rarity);
            if (fish == null) return null;

            float weight = fish.RollWeight();
            return new CaughtFish(fish, weight, fish.GetPrice(weight, table));
        }

        private static FishData RandomOfRarity(List<FishData> pool, Rarity rarity)
        {
            var matches = new List<FishData>();
            foreach (FishData f in pool)
            {
                if (f.rarity == rarity) matches.Add(f);
            }
            return matches.Count > 0 ? matches[Random.Range(0, matches.Count)] : null;
        }
    }
}

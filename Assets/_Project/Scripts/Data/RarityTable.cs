using System;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// One asset that holds every per-rarity number in the game.
    /// Create via: Assets > Create > Fishing > Rarity Table.
    /// Phase 2 will add minigame difficulty values here too.
    /// </summary>
    [CreateAssetMenu(fileName = "RarityTable", menuName = "Fishing/Rarity Table")]
    public class RarityTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Rarity rarity;

            [Tooltip("Final sell price = weight x price per kg x this multiplier.")]
            public float priceMultiplier = 1f;

            [Tooltip("Colour used for the fish name / rarity label in the UI.")]
            public Color color = Color.white;

            [Header("Bite chance (see CatchCalculator.GetRarityWeights)")]
            [Tooltip("Spawn weight with 0 luck. Weights are relative, they don't need to add up to 100.")]
            public float baseWeight = 1f;

            [Tooltip("How much the weight changes per point of luck. Negative = luck makes this rarer.")]
            public float weightPerLuck = 0f;

            [Tooltip("The weight can never go below this.")]
            public float minWeight = 0f;

            [Tooltip("The weight can never go above this (keeps Legendary rare).")]
            public float maxWeight = 100f;

            [Header("Reel minigame difficulty (bar is 0..1 tall)")]
            [Tooltip("How fast the fish moves up/down the bar (bar heights per second).")]
            public float fishSpeed;
            [Tooltip("Chance per second that the fish suddenly darts somewhere far. 0 = calm.")]
            public float erratic;
            [Tooltip("Height of the green catch zone as a fraction of the bar (before rod Control).")]
            public float zoneSize;
            [Tooltip("Progress gained per second while the fish is in the zone (before rod Reel speed).")]
            public float progressFill;
            [Tooltip("Progress lost per second while the fish is outside the zone (before rod Control).")]
            public float progressDrain;
        }

        [Tooltip("One entry per rarity, in order Common -> Legendary.")]
        public Entry[] entries = new Entry[5];

        /// <summary>Returns the entry for a rarity (falls back to a default if missing).</summary>
        public Entry Get(Rarity rarity)
        {
            foreach (Entry e in entries)
            {
                if (e != null && e.rarity == rarity) return e;
            }
            return new Entry { rarity = rarity };
        }

        public float GetMultiplier(Rarity rarity) => Get(rarity).priceMultiplier;
        public Color GetColor(Rarity rarity) => Get(rarity).color;
    }
}

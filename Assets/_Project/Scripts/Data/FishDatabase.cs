using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// The master list of every fish in the game.
    /// Each island's fish pool is worked out from this list using FishData.islands,
    /// so there is only one place to edit when you add a fish.
    /// </summary>
    [CreateAssetMenu(fileName = "FishDatabase", menuName = "Fishing/Fish Database")]
    public class FishDatabase : ScriptableObject
    {
        public List<FishData> allFish = new List<FishData>();

        /// <summary>All fish that can be caught on an island.</summary>
        public List<FishData> GetPool(int islandNumber)
        {
            var pool = new List<FishData>();
            foreach (FishData fish in allFish)
            {
                if (fish != null && fish.AppearsOn(islandNumber)) pool.Add(fish);
            }
            return pool;
        }

        /// <summary>Finds a fish by its asset name (used by the save system later).</summary>
        public FishData GetById(string id)
        {
            foreach (FishData fish in allFish)
            {
                if (fish != null && fish.name == id) return fish;
            }
            return null;
        }
    }
}

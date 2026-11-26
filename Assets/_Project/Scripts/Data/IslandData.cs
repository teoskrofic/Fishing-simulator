using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Data for one island. Create via: Assets > Create > Fishing > Island.
    /// The fish that live here are set on each FishData (islands field).
    /// </summary>
    [CreateAssetMenu(fileName = "Island_New", menuName = "Fishing/Island")]
    public class IslandData : ScriptableObject
    {
        [Tooltip("1 = Starter Island ... 5 = last island.")]
        public int islandNumber = 1;
        public string displayName = "Starter Island";
        [TextArea] public string description;

        [Tooltip("Cash needed to build the bridge TO this island (Phase 5). 0 for the starter island.")]
        public int bridgeCost = 0;
    }
}

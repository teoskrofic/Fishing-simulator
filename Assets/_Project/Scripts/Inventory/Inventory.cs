using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// The list of fish the player is carrying, plus which species they have ever caught.
    /// UI listens to the events to refresh itself.
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }

        [SerializeField] private List<CaughtFish> fish = new List<CaughtFish>();

        // Species ids (asset names) caught at least once. Used for the "NEW!" tag.
        private readonly HashSet<string> discovered = new HashSet<string>();

        /// <summary>A fish was added. bool = first time this species was caught.</summary>
        public event Action<CaughtFish, bool> OnFishAdded;

        /// <summary>Anything in the inventory changed (added, sold, cleared).</summary>
        public event Action OnInventoryChanged;

        public IReadOnlyList<CaughtFish> Fish => fish;
        public int Count => fish.Count;

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (CaughtFish f in fish) total += f.value;
                return total;
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>Adds a fish. Returns true if this species was never caught before.</summary>
        public bool Add(CaughtFish caught)
        {
            if (caught == null || caught.fish == null) return false;
            bool isNew = discovered.Add(caught.fish.name);
            fish.Add(caught);
            OnFishAdded?.Invoke(caught, isNew);
            OnInventoryChanged?.Invoke();
            return isNew;
        }

        public bool Remove(CaughtFish caught)
        {
            bool removed = fish.Remove(caught);
            if (removed) OnInventoryChanged?.Invoke();
            return removed;
        }

        public void Clear()
        {
            fish.Clear();
            OnInventoryChanged?.Invoke();
        }

        public bool IsDiscovered(FishData data) => data != null && discovered.Contains(data.name);
    }
}

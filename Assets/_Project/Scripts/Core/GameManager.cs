using System;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// The central singleton. Holds the player's cash and which island they're on,
    /// plus references to the shared data assets (fish database, rarity table).
    /// Other scripts reach it with GameManager.Instance.
    /// </summary>
    [DefaultExecutionOrder(-100)] // runs before other scripts so Instance is ready
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Data")]
        [SerializeField] private FishDatabase fishDatabase;
        [SerializeField] private RarityTable rarityTable;
        [SerializeField] private IslandData startingIsland;

        [Header("Money")]
        [SerializeField] private int startingCash = 0;

        /// <summary>Fired whenever cash changes. The int is the new total.</summary>
        public event Action<int> OnCashChanged;

        /// <summary>Fired when the player walks onto a different island.</summary>
        public event Action<IslandData> OnIslandChanged;

        public int Cash { get; private set; }
        public IslandData CurrentIsland { get; private set; }
        public FishDatabase FishDatabase => fishDatabase;
        public RarityTable Rarities => rarityTable;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Cash = startingCash;
            CurrentIsland = startingIsland;
        }

        public void AddCash(int amount)
        {
            if (amount <= 0) return;
            Cash += amount;
            OnCashChanged?.Invoke(Cash);
        }

        /// <summary>Spends cash if the player has enough. Returns true on success.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || Cash < amount) return false;
            Cash -= amount;
            OnCashChanged?.Invoke(Cash);
            return true;
        }

        public void SetCurrentIsland(IslandData island)
        {
            if (island == null || island == CurrentIsland) return;
            CurrentIsland = island;
            OnIslandChanged?.Invoke(island);
        }
    }
}

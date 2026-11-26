using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// A place that buys fish. Put it on the Fish Market stand (with a collider).
    /// Pressing E opens the MarketUI. Selling adds cash through the GameManager.
    /// </summary>
    public class MarketManager : Interactable
    {
        [SerializeField] private MarketUI marketUI;

        [Tooltip("Price multiplier at this market (1 = full price). Handy for a worse sell point on later islands.")]
        [SerializeField] private float priceMultiplier = 1f;

        /// <summary>Fired after a sale. int = cash earned.</summary>
        public event Action<int> OnSold;

        public override string Prompt => Inventory.Instance != null && Inventory.Instance.Count > 0
            ? $"Press [E] to sell fish ({Format.Money(GetPrice(Inventory.Instance.TotalValue))})"
            : "Press [E] to open the Fish Market";

        public override void Interact() => marketUI.Open(this);

        /// <summary>What this market pays for a fish worth 'value'.</summary>
        public int GetPrice(int value) => Mathf.Max(0, Mathf.RoundToInt(value * priceMultiplier));

        public int Sell(CaughtFish fish)
        {
            if (!Inventory.Instance.Remove(fish)) return 0;
            int earned = GetPrice(fish.value);
            GameManager.Instance.AddCash(earned);
            OnSold?.Invoke(earned);
            return earned;
        }

        public int SellAll()
        {
            var all = new List<CaughtFish>(Inventory.Instance.Fish);
            if (all.Count == 0) return 0;

            int earned = 0;
            foreach (CaughtFish f in all) earned += GetPrice(f.value);
            Inventory.Instance.Clear();
            GameManager.Instance.AddCash(earned);
            OnSold?.Invoke(earned);
            return earned;
        }
    }
}

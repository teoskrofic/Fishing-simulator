using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// The Tackle Shop stand. Press E to open. Handles the actual buying.
    /// </summary>
    public class ShopManager : Interactable
    {
        [SerializeField] private ShopUI shopUI;

        public override string Prompt => "Press [E] to open the Tackle Shop";
        public override void Interact() => shopUI.Open(this);

        /// <summary>Buys a rod (and equips it). Returns true on success.</summary>
        public bool BuyRod(RodData rod)
        {
            PlayerEquipment eq = PlayerEquipment.Instance;
            if (rod == null || eq.OwnsRod(rod)) return false;
            if (!GameManager.Instance.TrySpend(rod.price)) return false;
            eq.AddRod(rod);
            eq.EquipRod(rod);
            return true;
        }

        /// <summary>Buys one stack of bait. Returns true on success.</summary>
        public bool BuyBait(BaitData bait)
        {
            if (bait == null || !GameManager.Instance.TrySpend(bait.pricePerStack)) return false;
            PlayerEquipment.Instance.AddBait(bait, bait.stackSize);
            return true;
        }
    }
}

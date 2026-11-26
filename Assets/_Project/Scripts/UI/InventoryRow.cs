using System;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>One line in a fish list (inventory or market). The Sell button is optional.</summary>
    public class InventoryRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text rarityText;
        [SerializeField] private Text weightText;
        [SerializeField] private Text valueText;
        [Tooltip("Only used in the market list.")]
        [SerializeField] private Button sellButton;

        public CaughtFish Fish { get; private set; }

        public void Setup(CaughtFish caught, RarityTable rarities, Action onSell = null)
        {
            Fish = caught;
            Color color = rarities.GetColor(caught.fish.rarity);

            icon.sprite = caught.fish.icon;
            icon.enabled = caught.fish.icon != null;
            nameText.text = caught.fish.displayName;
            nameText.color = color;
            rarityText.text = caught.fish.rarity.ToString();
            rarityText.color = color;
            weightText.text = Format.Weight(caught.weight);
            valueText.text = Format.Money(caught.value);

            if (sellButton != null)
            {
                sellButton.gameObject.SetActive(onSell != null);
                sellButton.onClick.RemoveAllListeners();
                if (onSell != null) sellButton.onClick.AddListener(() => onSell());
            }
        }
    }
}

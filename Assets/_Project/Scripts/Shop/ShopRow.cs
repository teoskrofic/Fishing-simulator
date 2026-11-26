using System;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>One item line in the Tackle Shop (a rod or a bait).</summary>
    public class ShopRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text statsText;   // rich text: green/red comparison arrows
        [SerializeField] private Text priceText;
        [SerializeField] private Button actionButton;
        [SerializeField] private Text actionLabel;
        [SerializeField] private CanvasGroup group;

        public void Setup(string displayName, Color iconColor, string stats, string price, string action,
                          bool buttonEnabled, bool greyedOut, Action onClick)
        {
            icon.color = iconColor;
            nameText.text = displayName;
            statsText.text = stats;
            priceText.text = price;
            actionLabel.text = action;
            actionButton.interactable = buttonEnabled;
            actionButton.onClick.RemoveAllListeners();
            if (onClick != null) actionButton.onClick.AddListener(() => onClick());
            group.alpha = greyedOut ? 0.45f : 1f; // can't afford -> greyed out
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// Tackle Shop window with two tabs: Rods and Bait.
    /// Rods show Buy / Equip / Equipped. Stats are compared with the equipped rod
    /// (green ↑ = better, red ↓ = worse). Items you can't afford are greyed out.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private ShopRow rowTemplate;
        [SerializeField] private Button rodsTab;
        [SerializeField] private Button baitTab;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text cashText;
        [SerializeField] private HUDController hud;

        private const string Green = "#5BE36B";
        private const string Red = "#FF6B5B";

        private readonly List<ShopRow> rows = new List<ShopRow>();
        private ShopManager shop;
        private bool showingRods = true;
        private int openedFrame;

        public bool IsOpen => panel.activeSelf;

        private void Start()
        {
            rowTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
            rodsTab.onClick.AddListener(() => { showingRods = true; Refresh(); });
            baitTab.onClick.AddListener(() => { showingRods = false; Refresh(); });
            closeButton.onClick.AddListener(Close);
            GameManager.Instance.OnCashChanged += _ => Refresh();
            PlayerEquipment.Instance.OnEquipmentChanged += Refresh;
        }

        private void Update()
        {
            if (IsOpen && Time.frameCount != openedFrame && (GameInput.EscapePressed || GameInput.InteractPressed)) Close();
        }

        public void Open(ShopManager source)
        {
            shop = source;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            UIManager.Instance.OpenMenu(this);
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            UIManager.Instance.CloseMenu(this);
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            foreach (ShopRow r in rows) Destroy(r.gameObject);
            rows.Clear();

            cashText.text = "Cash: " + Format.Money(GameManager.Instance.Cash);
            rodsTab.interactable = !showingRods; // the active tab looks "pressed"
            baitTab.interactable = showingRods;

            if (showingRods) BuildRodRows();
            else BuildBaitRows();
        }

        private void BuildRodRows()
        {
            PlayerEquipment eq = PlayerEquipment.Instance;
            RodData current = eq.EquippedRod;
            int cash = GameManager.Instance.Cash;

            foreach (RodData rod in eq.AllRods)
            {
                bool owned = eq.OwnsRod(rod);
                bool equipped = rod == current;
                bool canAfford = cash >= rod.price;

                string stats =
                    $"Luck {Num(rod.luck, "0")}{Compare(rod.luck, current.luck)}   " +
                    $"Control {Num(rod.control, "0.0#")}{Compare(rod.control, current.control)}   " +
                    $"Reel {Num(rod.reelSpeed, "0.0#")}{Compare(rod.reelSpeed, current.reelSpeed)}";

                string action = equipped ? "Equipped" : owned ? "Equip" : "Buy";
                string price = owned ? "Owned" : rod.price == 0 ? "Free" : Format.Money(rod.price);
                bool enabled = !equipped && (owned || canAfford);

                RodData r = rod;
                AddRow(rod.displayName, rod.color, stats, price, action, enabled, !owned && !canAfford, () =>
                {
                    if (eq.OwnsRod(r)) eq.EquipRod(r);
                    else if (shop.BuyRod(r)) hud.ShowMessage($"Bought the {r.displayName}!");
                });
            }
        }

        private void BuildBaitRows()
        {
            PlayerEquipment eq = PlayerEquipment.Instance;
            int cash = GameManager.Instance.Cash;

            // "No bait" option so the player can save their bait.
            AddRow("No Bait", new Color(0.5f, 0.5f, 0.5f), "No bonus", "Free",
                   eq.EquippedBait == null ? "Equipped" : "Equip", eq.EquippedBait != null, false, () => eq.EquipBait(null));

            foreach (BaitData bait in eq.AllBait)
            {
                int count = eq.GetBaitCount(bait);
                bool canAfford = cash >= bait.pricePerStack;
                string stats = $"<color={Green}>+{bait.luckBonus:0} luck</color>" +
                               (bait.biteSpeedBonus > 0f ? $"   <color={Green}>{bait.biteSpeedBonus * 100f:0}% faster bites</color>" : "") +
                               $"   (you have {count})";
                string price = $"{Format.Money(bait.pricePerStack)} for {bait.stackSize}";

                BaitData b = bait;
                AddRow(bait.displayName, BaitColor(bait), stats, price, "Buy", canAfford, !canAfford, () =>
                {
                    if (shop.BuyBait(b)) hud.ShowMessage($"Bought {b.stackSize} {b.displayName}!");
                });

                // Owned bait that isn't equipped gets a second "Equip" row button? Keep it simple:
                // buying auto-equips your first bait; equip others from here:
                if (count > 0 && eq.EquippedBait != bait)
                {
                    AddRow($"   Use {bait.displayName}", BaitColor(bait), $"{count} left", "", "Equip", true, false, () => eq.EquipBait(b));
                }
            }
        }

        private void AddRow(string name, Color color, string stats, string price, string action, bool enabled, bool greyed, System.Action onClick)
        {
            ShopRow row = Instantiate(rowTemplate, rowContainer);
            row.gameObject.SetActive(true);
            row.Setup(name, color, stats, price, action, enabled, greyed, onClick);
            rows.Add(row);
        }

        /// <summary>Green ↑ if better than the equipped rod, red ↓ if worse, nothing if equal.</summary>
        private static string Compare(float value, float current)
        {
            if (Mathf.Approximately(value, current)) return "";
            return value > current ? $"<color={Green}>↑</color>" : $"<color={Red}>↓</color>";
        }

        /// <summary>"1.25" style numbers regardless of the PC's language settings.</summary>
        private static string Num(float v, string format) => v.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

        private static Color BaitColor(BaitData bait) =>
            Color.HSVToRGB(Mathf.Repeat(0.08f + bait.luckBonus / 40f, 1f), 0.6f, 0.95f);
    }
}

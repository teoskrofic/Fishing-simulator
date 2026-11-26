using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// The sell menu: every fish with its own Sell button, a Sell All button,
    /// and the total inventory value at the top. E or Esc closes it.
    /// </summary>
    public class MarketUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private InventoryRow rowTemplate;
        [SerializeField] private Text valueText;
        [SerializeField] private GameObject emptyLabel;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private HUDController hud;

        private readonly List<InventoryRow> rows = new List<InventoryRow>();
        private MarketManager market;
        private int openedFrame;

        public bool IsOpen => panel.activeSelf;

        private void Start()
        {
            rowTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
            sellAllButton.onClick.AddListener(SellAll);
            closeButton.onClick.AddListener(Close);
            Inventory.Instance.OnInventoryChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (Inventory.Instance != null) Inventory.Instance.OnInventoryChanged -= Refresh;
        }

        private void Update()
        {
            // Same E press that opened it must not close it straight away.
            if (IsOpen && Time.frameCount != openedFrame && (GameInput.EscapePressed || GameInput.InteractPressed))
            {
                Close();
            }
        }

        public void Open(MarketManager source)
        {
            market = source;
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

        private void SellAll()
        {
            int earned = market.SellAll();
            if (earned > 0) hud.ShowMessage($"Sold everything for {Format.Money(earned)}!");
        }

        private void SellOne(CaughtFish fish)
        {
            int earned = market.Sell(fish);
            if (earned > 0) hud.ShowMessage($"Sold {fish.fish.displayName} for {Format.Money(earned)}");
        }

        private void Refresh()
        {
            if (!IsOpen || market == null) return;

            foreach (InventoryRow row in rows) Destroy(row.gameObject);
            rows.Clear();

            Inventory inv = Inventory.Instance;
            RarityTable rarities = GameManager.Instance.Rarities;
            for (int i = inv.Fish.Count - 1; i >= 0; i--)
            {
                CaughtFish fish = inv.Fish[i];
                InventoryRow row = Instantiate(rowTemplate, rowContainer);
                row.gameObject.SetActive(true);
                row.Setup(fish, rarities, () => SellOne(fish));
                rows.Add(row);
            }

            valueText.text = "Inventory value: " + Format.Money(market.GetPrice(inv.TotalValue));
            emptyLabel.SetActive(inv.Count == 0);
            sellAllButton.interactable = inv.Count > 0;
        }
    }
}

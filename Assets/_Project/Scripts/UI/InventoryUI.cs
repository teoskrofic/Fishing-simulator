using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// The inventory panel. Tab or I opens/closes it (Esc also closes).
    /// Rows are copies of a hidden template row, rebuilt whenever the inventory changes.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private InventoryRow rowTemplate;
        [SerializeField] private Text titleText;
        [SerializeField] private Text totalText;
        [SerializeField] private GameObject emptyLabel;

        private readonly List<InventoryRow> rows = new List<InventoryRow>();

        public bool IsOpen => panel.activeSelf;

        private void Start()
        {
            rowTemplate.gameObject.SetActive(false);
            panel.SetActive(false);
            Inventory.Instance.OnInventoryChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (Inventory.Instance != null) Inventory.Instance.OnInventoryChanged -= Refresh;
        }

        private void Update()
        {
            if (GameInput.InventoryPressed)
            {
                if (IsOpen) Close();
                else if (!UIManager.IsMenuOpen) Open(); // don't open on top of a shop
            }
            else if (IsOpen && GameInput.EscapePressed)
            {
                Close();
            }
        }

        public void Open()
        {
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

            foreach (InventoryRow row in rows) Destroy(row.gameObject);
            rows.Clear();

            Inventory inv = Inventory.Instance;
            RarityTable rarities = GameManager.Instance.Rarities;

            // Newest fish at the top.
            for (int i = inv.Fish.Count - 1; i >= 0; i--)
            {
                InventoryRow row = Instantiate(rowTemplate, rowContainer);
                row.gameObject.SetActive(true);
                row.Setup(inv.Fish[i], rarities);
                rows.Add(row);
            }

            titleText.text = $"Inventory ({inv.Count})";
            totalText.text = "Inventory value: " + Format.Money(inv.TotalValue);
            emptyLabel.SetActive(inv.Count == 0);
        }
    }
}

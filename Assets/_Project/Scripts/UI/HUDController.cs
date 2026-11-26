using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// The always-visible HUD: cash, island name, equipped gear, prompts,
    /// the cast power bar and the "!" that appears over the bobber on a bite.
    /// It only listens to events, it never changes game data.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishingController fishing;
        [SerializeField] private Camera worldCamera;

        [Header("Texts")]
        [SerializeField] private Text cashText;
        [SerializeField] private Text islandText;
        [SerializeField] private Text equipmentText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text messageText;
        [SerializeField] private Text biteText;

        [Header("Cast power bar")]
        [SerializeField] private GameObject castPowerRoot;
        [SerializeField] private Image castPowerFill;

        [Header("Timing")]
        [SerializeField] private float messageDuration = 2.5f;

        private float messageTimer;
        private string interactionPrompt; // set by shops/bridges in later phases

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            gm.OnCashChanged += UpdateCash;
            gm.OnIslandChanged += UpdateIsland;
            fishing.OnMessage += ShowMessage;

            UpdateCash(gm.Cash);
            UpdateIsland(gm.CurrentIsland);
            if (PlayerEquipment.Instance != null) PlayerEquipment.Instance.OnEquipmentChanged += UpdateEquipment;
            UpdateEquipment();
            messageText.text = "";
            biteText.enabled = false;
            castPowerRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCashChanged -= UpdateCash;
                GameManager.Instance.OnIslandChanged -= UpdateIsland;
            }
            if (fishing != null) fishing.OnMessage -= ShowMessage;
            if (PlayerEquipment.Instance != null) PlayerEquipment.Instance.OnEquipmentChanged -= UpdateEquipment;
        }

        /// <summary>Shops, NPCs and bridges call this to show "Press E to ..." (null to clear).</summary>
        public void SetInteractionPrompt(string prompt) => interactionPrompt = prompt;

        public void ShowMessage(string message)
        {
            messageText.text = message;
            messageTimer = messageDuration;
        }

        private void Update()
        {
            // Fade out the temporary message.
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                Color c = messageText.color;
                c.a = Mathf.Clamp01(messageTimer / 0.5f);
                messageText.color = c;
            }

            // Cast power bar.
            bool charging = fishing.State == FishingState.Charging;
            castPowerRoot.SetActive(charging);
            if (charging) castPowerFill.fillAmount = fishing.CastPower;

            UpdatePrompt();
            UpdateBiteMarker();
        }

        private void UpdatePrompt()
        {
            if (UIManager.IsMenuOpen) { promptText.text = ""; return; }
            if (!string.IsNullOrEmpty(interactionPrompt) && fishing.State == FishingState.Idle)
            {
                promptText.text = interactionPrompt;
                return;
            }

            promptText.text = fishing.State switch
            {
                FishingState.Idle => "Hold [Left Click] to cast   •   [Tab] Inventory",
                FishingState.Charging => "Release to cast!",
                FishingState.Casting => "",
                FishingState.Waiting => "Wait for the bite...   [Right Click] reel in",
                FishingState.Bite => "CLICK NOW!",
                FishingState.Reeling => "Hold [Left Click] or [Space] to lift the green zone. Keep the fish inside!",
                _ => ""
            };
        }

        private void UpdateBiteMarker()
        {
            bool bite = fishing.State == FishingState.Bite && fishing.BobberTransform != null;
            biteText.enabled = bite;
            if (!bite) return;

            // Place the "!" on screen just above the bobber, and make it pulse.
            Vector3 screen = worldCamera.WorldToScreenPoint(fishing.BobberTransform.position + Vector3.up * 0.8f);
            if (screen.z < 0f) { biteText.enabled = false; return; }
            biteText.rectTransform.position = screen;
            float pulse = 1f + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.3f;
            biteText.rectTransform.localScale = Vector3.one * pulse;
        }

        private void UpdateCash(int cash) => cashText.text = Format.Money(cash);

        private void UpdateEquipment()
        {
            if (equipmentText == null) return;
            PlayerEquipment eq = PlayerEquipment.Instance;
            string rod = eq != null && eq.EquippedRod != null ? eq.EquippedRod.displayName : "Twig Rod";
            string bait = eq != null && eq.EquippedBait != null
                ? $"{eq.EquippedBait.displayName} x{eq.GetBaitCount(eq.EquippedBait)}"
                : "None";
            equipmentText.text = $"Rod: {rod}   |   Bait: {bait}";
        }

        private void UpdateIsland(IslandData island)
        {
            islandText.text = island != null ? island.displayName : "";
        }
    }
}

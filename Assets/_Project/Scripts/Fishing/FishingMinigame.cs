using System;
using UnityEngine;
using UnityEngine.UI;

namespace FishingGame
{
    /// <summary>
    /// The reel minigame (Phase 2).
    /// A vertical bar with a moving fish and a green catch zone.
    /// Hold Left Click / Space to push the zone up, release to let it fall.
    /// Fish inside the zone -> progress fills. Outside -> it drains.
    /// Full = caught, empty = it got away.
    /// </summary>
    public class FishingMinigame : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform barArea;   // the tall bar the zone and fish move in
        [SerializeField] private RectTransform zone;      // green catch zone
        [SerializeField] private Image zoneImage;
        [SerializeField] private RectTransform fishMarker;
        [SerializeField] private Image fishIcon;
        [SerializeField] private Image progressFill;      // vertical filled image
        [SerializeField] private Text titleText;

        [Header("Zone physics")]
        [SerializeField] private float zoneLift = 3.2f;      // upward acceleration while holding
        [SerializeField] private float zoneGravity = 2.6f;   // downward acceleration when released
        [SerializeField] private float zoneBounce = 0.35f;   // bounce off the bottom
        [SerializeField] private float startProgress = 0.3f;

        [Header("Colours")]
        [SerializeField] private Color zoneInColor = new Color(0.3f, 0.95f, 0.4f, 0.75f);
        [SerializeField] private Color zoneOutColor = new Color(0.3f, 0.95f, 0.4f, 0.4f);

        public bool IsRunning { get; private set; }

        // Current round settings
        private float fishSpeed, erratic, zoneSize, fill, drain;
        private Action<bool> onFinished;

        // Live state (all 0..1 along the bar)
        private float fishPos, fishTarget, fishMoveSpeed;
        private float zonePos, zoneVelocity;
        private float progress;
        private float retargetTimer;

        private void Awake()
        {
            root.SetActive(false);
        }

        /// <summary>
        /// Starts the minigame.
        /// control = rod Control (1 = twig rod): bigger zone, slower drain.
        /// reelSpeed = rod Reel speed (1 = twig rod): faster fill.
        /// </summary>
        public void Begin(CaughtFish caught, RarityTable rarities, float control, float reelSpeed, Action<bool> finished)
        {
            RarityTable.Entry d = rarities.Get(caught.fish.rarity);
            float fishMult = Mathf.Max(0.1f, caught.fish.difficultyMultiplier);

            fishSpeed = d.fishSpeed * fishMult;
            erratic = d.erratic * fishMult;
            zoneSize = Mathf.Clamp(d.zoneSize * control, 0.08f, 0.6f);
            fill = d.progressFill * reelSpeed;
            drain = d.progressDrain / Mathf.Max(0.1f, control);
            onFinished = finished;

            fishPos = 0.5f;
            fishTarget = 0.5f;
            fishMoveSpeed = fishSpeed;
            zonePos = 0f;
            zoneVelocity = 0f;
            progress = startProgress;
            retargetTimer = 0f;

            fishIcon.sprite = caught.fish.icon;
            titleText.text = "Reel it in!";
            titleText.color = rarities.GetColor(caught.fish.rarity);
            zone.sizeDelta = new Vector2(zone.sizeDelta.x, barArea.rect.height * zoneSize);

            root.SetActive(true);
            IsRunning = true;
            UpdateVisuals(false);
        }

        public void Cancel()
        {
            if (!IsRunning) return;
            Finish(false);
        }

        private void Update()
        {
            if (!IsRunning) return;
            float dt = Time.deltaTime;

            MoveFish(dt);
            MoveZone(dt);

            // Is the fish inside the zone?
            bool inside = fishPos >= zonePos && fishPos <= zonePos + zoneSize;
            progress += (inside ? fill : -drain) * dt;
            progress = Mathf.Clamp01(progress);

            UpdateVisuals(inside);

            if (progress >= 1f) Finish(true);
            else if (progress <= 0f) Finish(false);
        }

        private void MoveFish(float dt)
        {
            retargetTimer -= dt;
            bool reached = Mathf.Abs(fishPos - fishTarget) < 0.01f;

            // Erratic fish sometimes dart far away at high speed.
            if (erratic > 0f && UnityEngine.Random.value < erratic * dt)
            {
                fishTarget = fishPos > 0.5f ? UnityEngine.Random.Range(0f, 0.3f) : UnityEngine.Random.Range(0.7f, 1f);
                fishMoveSpeed = fishSpeed * 2.5f;
                retargetTimer = 1.5f;
            }
            else if (reached || retargetTimer <= 0f)
            {
                // Normal wandering: pick a nearby-ish spot, sometimes pause.
                fishTarget = Mathf.Clamp01(fishPos + UnityEngine.Random.Range(-0.45f, 0.45f));
                fishMoveSpeed = fishSpeed * UnityEngine.Random.Range(0.6f, 1.2f);
                retargetTimer = UnityEngine.Random.Range(0.6f, 1.8f);
            }

            fishPos = Mathf.MoveTowards(fishPos, fishTarget, fishMoveSpeed * dt);
        }

        private void MoveZone(float dt)
        {
            zoneVelocity += (GameInput.ReelHeld ? zoneLift : -zoneGravity) * dt;
            zonePos += zoneVelocity * dt;

            float max = 1f - zoneSize;
            if (zonePos < 0f)
            {
                zonePos = 0f;
                zoneVelocity = -zoneVelocity * zoneBounce;
            }
            else if (zonePos > max)
            {
                zonePos = max;
                zoneVelocity = 0f;
            }
        }

        private void UpdateVisuals(bool inside)
        {
            float h = barArea.rect.height;
            zone.anchoredPosition = new Vector2(zone.anchoredPosition.x, zonePos * h);
            fishMarker.anchoredPosition = new Vector2(fishMarker.anchoredPosition.x, fishPos * h);
            progressFill.fillAmount = progress;
            progressFill.color = Color.Lerp(new Color(1f, 0.35f, 0.25f), new Color(0.35f, 1f, 0.45f), progress);
            zoneImage.color = inside ? zoneInColor : zoneOutColor;

            // Little wiggle on the fish icon.
            fishMarker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 20f) * 10f);
        }

        private void Finish(bool success)
        {
            IsRunning = false;
            root.SetActive(false);
            Action<bool> callback = onFinished;
            onFinished = null;
            callback?.Invoke(success);
        }
    }
}

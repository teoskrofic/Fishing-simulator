using System;
using UnityEngine;

namespace FishingGame
{
    /// <summary>The steps of one fishing attempt.</summary>
    public enum FishingState
    {
        Idle,      // rod ready
        Charging,  // holding left mouse, power bar filling
        Casting,   // bobber flying through the air
        Waiting,   // bobber floating, waiting for a bite
        Bite,      // "!" - click now!
        Reeling    // Phase 2: reel minigame
    }

    /// <summary>
    /// Handles cast -> wait -> bite -> hook.
    /// Hooking a fish starts the reel minigame (Phase 2); winning it adds the fish to the inventory.
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform rodPivot;
        [SerializeField] private Transform rodTip;
        [SerializeField] private Bobber bobber;
        [Tooltip("Phase 2 reel minigame. Leave empty for instant catches.")]
        [SerializeField] private FishingMinigame minigame;

        [Header("Casting")]
        [SerializeField] private float minCastDistance = 4f;
        [SerializeField] private float maxCastDistance = 16f;
        [Tooltip("Seconds of holding the mouse to reach full power.")]
        [SerializeField] private float chargeTime = 1.1f;
        [SerializeField] private float castFlightTime = 0.7f;
        [SerializeField] private float castArcHeight = 3f;

        [Header("Waiting for a bite")]
        [SerializeField] private float minWaitTime = 2f;
        [SerializeField] private float maxWaitTime = 6f;
        [Tooltip("How long you have to click after the '!' appears.")]
        [SerializeField] private float biteWindow = 1f;

        [Header("Luck")]
        [Tooltip("Extra luck for testing. Phase 4 adds rod + bait luck on top of this.")]
        [SerializeField] private float debugLuck = 0f;

        [Header("Rod animation")]
        [SerializeField] private float rodIdleAngle = 40f;
        [SerializeField] private float rodChargeAngle = -20f;
        [SerializeField] private float rodCastAngle = 70f;

        public event Action<FishingState> OnStateChanged;
        /// <summary>A short message for the HUD ("The fish got away!").</summary>
        public event Action<string> OnMessage;

        public FishingState State { get; private set; } = FishingState.Idle;
        /// <summary>0..1 while charging a cast.</summary>
        public float CastPower { get; private set; }
        /// <summary>0..1 how much of the bite window is left (for the "!" pulse).</summary>
        public float BiteTimeLeft01 => State == FishingState.Bite ? Mathf.Clamp01(stateTimer / biteWindow) : 0f;
        public Transform BobberTransform => bobber != null ? bobber.transform : null;

        private float stateTimer;
        private WaterZone castWater;
        private BaitData castBait; // bait used for the current cast (null = none)

        private void Update()
        {
            AnimateRod();

            // Menus pause fishing input (but a bobber already in the water stays there).
            if (UIManager.IsMenuOpen)
            {
                if (State == FishingState.Charging) SetState(FishingState.Idle);
                return;
            }

            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;

            switch (State)
            {
                case FishingState.Idle:
                    if (cursorLocked && GameInput.PrimaryPressed)
                    {
                        CastPower = 0f;
                        SetState(FishingState.Charging);
                    }
                    break;

                case FishingState.Charging:
                    CastPower = Mathf.Clamp01(CastPower + Time.deltaTime / chargeTime);
                    if (GameInput.PrimaryReleased || !GameInput.PrimaryHeld) TryCast();
                    break;

                case FishingState.Waiting:
                    stateTimer -= Time.deltaTime;
                    if (GameInput.PrimaryPressed || GameInput.CancelPressed)
                    {
                        ReelIn("Reeled in too early. Wait for the '!'");
                    }
                    else if (stateTimer <= 0f)
                    {
                        StartBite();
                    }
                    break;

                case FishingState.Bite:
                    stateTimer -= Time.deltaTime;
                    if (GameInput.PrimaryPressed)
                    {
                        HookFish();
                    }
                    else if (stateTimer <= 0f || GameInput.CancelPressed)
                    {
                        ReelIn("The fish got away!");
                    }
                    break;

                case FishingState.Casting:
                    if (GameInput.CancelPressed) ReelIn(null);
                    break;
            }
        }

        // ---------- Steps ----------

        private void TryCast()
        {
            // Cast straight ahead in the direction the camera faces.
            Vector3 dir = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            float distance = Mathf.Lerp(minCastDistance, maxCastDistance, CastPower);
            Vector3 target = player.transform.position + dir * distance;

            // Look straight down at the landing spot: is the first thing we hit water?
            // (QueryTriggerInteraction.Collide because the water collider is a trigger.)
            if (!Physics.Raycast(target + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Collide)
                || !hit.collider.TryGetComponent(out WaterZone water))
            {
                SetState(FishingState.Idle);
                OnMessage?.Invoke("Face the water to cast!");
                return;
            }

            castWater = water;
            // One bait is used per cast; its bonuses last until this cast is over.
            castBait = PlayerEquipment.Instance != null ? PlayerEquipment.Instance.ConsumeBait() : null;
            player.FaceDirection(dir);
            player.CanMove = false;

            Vector3 landing = new Vector3(target.x, water.SurfaceY + 0.02f, target.z);
            SetState(FishingState.Casting);
            bobber.Launch(rodTip.position, landing, castFlightTime, castArcHeight, OnBobberLanded);
        }

        private void OnBobberLanded()
        {
            if (State != FishingState.Casting) return;
            // Bait shortens the wait (e.g. 0.2 bite speed = 20% shorter).
            float baitSpeed = castBait != null ? castBait.biteSpeedBonus : 0f;
            stateTimer = UnityEngine.Random.Range(minWaitTime, maxWaitTime) * (1f - baitSpeed);
            SetState(FishingState.Waiting);
            OnMessage?.Invoke("Waiting for a bite...");
        }

        private void StartBite()
        {
            stateTimer = biteWindow;
            bobber.Dip();
            SetState(FishingState.Bite);
        }

        private void HookFish()
        {
            GameManager gm = GameManager.Instance;
            IslandData island = castWater != null && castWater.IslandOverride != null ? castWater.IslandOverride : gm.CurrentIsland;
            int islandNumber = island != null ? island.islandNumber : 1;

            CaughtFish caught = CatchCalculator.RollCatch(gm.FishDatabase, gm.Rarities, islandNumber, GetTotalLuck());
            if (caught == null)
            {
                ReelIn("Nothing seems to live here...");
                return;
            }

            // No minigame assigned? Fall back to the Phase 1 instant catch.
            if (minigame == null)
            {
                Inventory.Instance.Add(caught);
                ReelIn(null);
                return;
            }

            // ---- Phase 2: the reel minigame decides if we keep the fish. ----
            bobber.StopDip();
            SetState(FishingState.Reeling);
            minigame.Begin(caught, gm.Rarities, GetRodControl(), GetRodReelSpeed(), success =>
            {
                if (success)
                {
                    Inventory.Instance.Add(caught);
                    ReelIn(null);
                }
                else
                {
                    ReelIn($"The {caught.fish.displayName} got away!");
                }
            });
        }

        /// <summary>Rod Control (zone size / drain) from the equipped rod.</summary>
        public float GetRodControl() => PlayerEquipment.Instance != null ? PlayerEquipment.Instance.RodControl : 1f;

        /// <summary>Rod Reel speed (progress fill) from the equipped rod.</summary>
        public float GetRodReelSpeed() => PlayerEquipment.Instance != null ? PlayerEquipment.Instance.RodReelSpeed : 1f;

        /// <summary>Total luck used for the rarity roll = rod luck + bait luck (+ debug luck).</summary>
        public float GetTotalLuck()
        {
            float rodLuck = PlayerEquipment.Instance != null ? PlayerEquipment.Instance.RodLuck : 0f;
            float baitLuck = castBait != null ? castBait.luckBonus : 0f;
            return debugLuck + rodLuck + baitLuck;
        }

        private void ReelIn(string message)
        {
            bobber.StopDip();
            bobber.Retrieve(rodTip);
            player.CanMove = true;
            castWater = null;
            castBait = null;
            SetState(FishingState.Idle);
            if (!string.IsNullOrEmpty(message)) OnMessage?.Invoke(message);
        }

        private void SetState(FishingState newState)
        {
            if (State == newState) return;
            State = newState;
            if (newState != FishingState.Charging) CastPower = 0f;
            OnStateChanged?.Invoke(newState);
        }

        // ---------- Visuals ----------

        private void AnimateRod()
        {
            if (rodPivot == null) return;
            float angle = State switch
            {
                FishingState.Charging => Mathf.Lerp(rodIdleAngle, rodChargeAngle, CastPower),
                FishingState.Casting or FishingState.Waiting => rodCastAngle,
                FishingState.Bite => rodCastAngle - 15f + Mathf.Sin(Time.time * 40f) * 4f, // rod twitches
                FishingState.Reeling => rodIdleAngle + Mathf.Sin(Time.time * 25f) * 6f,     // rod bends while fighting
                _ => rodIdleAngle
            };
            Quaternion target = Quaternion.Euler(angle, 0f, 0f);
            rodPivot.localRotation = Quaternion.Slerp(rodPivot.localRotation, target, 15f * Time.deltaTime);
        }
    }
}

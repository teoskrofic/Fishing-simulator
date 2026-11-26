using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Which rods the player owns, which one is equipped, and how much of each bait they have.
    /// The FishingController reads luck / control / reel speed from here.
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public class PlayerEquipment : MonoBehaviour
    {
        public static PlayerEquipment Instance { get; private set; }

        [Header("All gear in the game (shown in the shop in this order)")]
        [SerializeField] private List<RodData> allRods = new List<RodData>();
        [SerializeField] private List<BaitData> allBait = new List<BaitData>();

        [Header("Starting gear")]
        [SerializeField] private RodData startingRod;

        /// <summary>Fired whenever rods, bait counts or the equipped items change.</summary>
        public event Action OnEquipmentChanged;

        public IReadOnlyList<RodData> AllRods => allRods;
        public IReadOnlyList<BaitData> AllBait => allBait;
        public RodData EquippedRod { get; private set; }
        /// <summary>null = fishing without bait.</summary>
        public BaitData EquippedBait { get; private set; }

        private readonly HashSet<RodData> ownedRods = new HashSet<RodData>();
        private readonly Dictionary<BaitData, int> baitCounts = new Dictionary<BaitData, int>();

        private void Awake()
        {
            Instance = this;
            if (startingRod != null)
            {
                ownedRods.Add(startingRod);
                EquippedRod = startingRod;
            }
        }

        // ---------- Rods ----------
        public bool OwnsRod(RodData rod) => rod != null && ownedRods.Contains(rod);

        public void AddRod(RodData rod)
        {
            if (rod == null || !ownedRods.Add(rod)) return;
            OnEquipmentChanged?.Invoke();
        }

        public void EquipRod(RodData rod)
        {
            if (!OwnsRod(rod)) return;
            EquippedRod = rod;
            OnEquipmentChanged?.Invoke();
        }

        // ---------- Bait ----------
        public int GetBaitCount(BaitData bait) => bait != null && baitCounts.TryGetValue(bait, out int n) ? n : 0;

        public void AddBait(BaitData bait, int amount)
        {
            if (bait == null || amount <= 0) return;
            baitCounts[bait] = GetBaitCount(bait) + amount;
            if (EquippedBait == null) EquippedBait = bait; // auto-equip your first bait
            OnEquipmentChanged?.Invoke();
        }

        /// <summary>Pass null to fish without bait.</summary>
        public void EquipBait(BaitData bait)
        {
            if (bait != null && GetBaitCount(bait) <= 0) return;
            EquippedBait = bait;
            OnEquipmentChanged?.Invoke();
        }

        /// <summary>Uses one of the equipped bait (called once per cast). Returns the bait used, or null.</summary>
        public BaitData ConsumeBait()
        {
            BaitData bait = EquippedBait;
            if (bait == null || GetBaitCount(bait) <= 0) return null;
            baitCounts[bait] = GetBaitCount(bait) - 1;
            if (baitCounts[bait] <= 0) EquippedBait = null; // ran out
            OnEquipmentChanged?.Invoke();
            return bait;
        }

        // ---------- Stats used by fishing ----------
        public float RodLuck => EquippedRod != null ? EquippedRod.luck : 0f;
        public float RodControl => EquippedRod != null ? EquippedRod.control : 1f;
        public float RodReelSpeed => EquippedRod != null ? EquippedRod.reelSpeed : 1f;
    }
}

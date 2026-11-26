using UnityEngine;

namespace FishingGame
{
    /// <summary>A bait type. One is used per cast. Create via: Assets > Create > Fishing > Bait.</summary>
    [CreateAssetMenu(fileName = "Bait_New", menuName = "Fishing/Bait")]
    public class BaitData : ScriptableObject
    {
        public string displayName = "New Bait";
        public Sprite icon;

        [Header("Shop")]
        [Min(0)] public int pricePerStack = 10;
        [Min(1)] public int stackSize = 10;

        [Header("Effects")]
        [Tooltip("Adds to rod luck.")]
        public float luckBonus = 0f;
        [Tooltip("0.2 = bites come 20% faster.")]
        [Range(0f, 0.9f)] public float biteSpeedBonus = 0f;
    }
}

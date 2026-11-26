using UnityEngine;

namespace FishingGame
{
    /// <summary>A fishing rod. Create via: Assets > Create > Fishing > Rod.</summary>
    [CreateAssetMenu(fileName = "Rod_New", menuName = "Fishing/Rod")]
    public class RodData : ScriptableObject
    {
        public string displayName = "New Rod";
        public Sprite icon;
        [Min(0)] public int price;
        [Tooltip("Higher tier = better rod. Used for 'minimum rod tier' rules.")]
        public int tier = 1;

        [Header("Stats")]
        [Tooltip("Adds to bite luck: shifts chances from Common toward rarer fish.")]
        public float luck = 0f;
        [Tooltip("Bigger catch zone and slower progress drain. 1 = starter rod.")]
        public float control = 1f;
        [Tooltip("Progress fills faster. 1 = starter rod.")]
        public float reelSpeed = 1f;

        [Tooltip("Rod color in the player's hand (placeholder art).")]
        public Color color = new Color(0.45f, 0.3f, 0.15f);
    }
}

using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Put this on any water surface that has a (trigger) collider.
    /// The fishing controller only lets you cast where it finds a WaterZone.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WaterZone : MonoBehaviour
    {
        [Tooltip("Optional: which island's fish live in this water. Empty = use the island the player is on.")]
        [SerializeField] private IslandData islandOverride;

        public IslandData IslandOverride => islandOverride;

        /// <summary>Height of the water surface (where the bobber floats).</summary>
        public float SurfaceY => transform.position.y;
    }
}

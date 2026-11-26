using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Base class for anything the player can press E on (market, shop, bridge sign...).
    /// Needs a Collider on the same object (or a child) so the PlayerInteractor can find it.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] private string promptText = "Press [E] to interact";

        /// <summary>Text shown on the HUD when the player is close enough.</summary>
        public virtual string Prompt => promptText;

        /// <summary>Return false to hide the prompt (e.g. bridge already built).</summary>
        public virtual bool CanInteract => true;

        public abstract void Interact();
    }
}

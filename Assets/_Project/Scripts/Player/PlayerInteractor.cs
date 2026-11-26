using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Finds the closest Interactable near the player, shows its prompt on the HUD,
    /// and calls Interact() when E is pressed.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private HUDController hud;
        [SerializeField] private FishingController fishing;
        [SerializeField] private float range = 3f;

        private readonly Collider[] hits = new Collider[16];
        private Interactable current;

        private void Update()
        {
            current = null;
            bool busyFishing = fishing != null && fishing.State != FishingState.Idle;

            if (!UIManager.IsMenuOpen && !busyFishing)
            {
                Vector3 center = transform.position + Vector3.up;
                int count = Physics.OverlapSphereNonAlloc(center, range, hits, ~0, QueryTriggerInteraction.Collide);
                float best = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    Interactable it = hits[i].GetComponentInParent<Interactable>();
                    if (it == null || !it.CanInteract) continue;
                    float d = (hits[i].ClosestPoint(center) - center).sqrMagnitude;
                    if (d < best) { best = d; current = it; }
                }
            }

            hud.SetInteractionPrompt(current != null ? current.Prompt : null);

            if (current != null && GameInput.InteractPressed && Time.frameCount != UIManager.LastCloseFrame)
            {
                current.Interact();
            }
        }
    }
}

using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Over-the-shoulder orbit camera. The mouse rotates it around the player.
    /// It pulls in closer when something is between the camera and the player.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float distance = 5.5f;
        [SerializeField] private float shoulderOffset = 0.6f;
        [SerializeField] private float sensitivity = 0.12f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float collisionRadius = 0.25f;

        private float yaw;
        private float pitch = 12f;

        private void Start()
        {
            if (target != null) yaw = target.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (!UIManager.IsMenuOpen && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = GameInput.Look;
                yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 desired = pivot + rotation * new Vector3(shoulderOffset, 0f, -distance);

            // Camera collision: don't go through walls or the ground.
            Vector3 toCam = desired - pivot;
            float maxDist = toCam.magnitude;
            RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, toCam.normalized, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float closest = maxDist;
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform.IsChildOf(target)) continue; // ignore the player
                if (hit.distance > 0f && hit.distance < closest) closest = hit.distance;
            }

            transform.position = pivot + toCam.normalized * closest;
            transform.rotation = rotation;
        }
    }
}

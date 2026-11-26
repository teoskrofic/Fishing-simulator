using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Third-person movement with a CharacterController.
    /// WASD moves relative to where the camera looks, Shift sprints.
    /// The player can't swim: stepping into the sea puts you back on land.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float turnSpeed = 12f;
        [SerializeField] private float gravity = -20f;

        [Header("Water")]
        [Tooltip("If the player's feet drop below this height they are put back on land.")]
        [SerializeField] private float drownHeight = 0.25f;

        /// <summary>Other scripts (fishing, menus) switch this off to freeze the player.</summary>
        public bool CanMove { get; set; } = true;

        /// <summary>0 = standing still, 1 = full sprint. Handy for animations later.</summary>
        public float Speed01 { get; private set; }

        private CharacterController controller;
        private float verticalVelocity;
        private Vector3 lastSafePosition;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            lastSafePosition = transform.position;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            Vector2 input = (CanMove && !UIManager.IsMenuOpen) ? GameInput.Move : Vector2.zero;

            // Turn the input into a world direction based on the camera's facing (ignoring tilt).
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }
            Vector3 moveDir = forward * input.y + right * input.x;

            float speed = GameInput.Sprint ? sprintSpeed : walkSpeed;
            Vector3 velocity = moveDir * speed;
            Speed01 = velocity.magnitude / sprintSpeed;

            // Face the way we are walking.
            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            // Gravity.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            velocity.y = verticalVelocity;

            controller.Move(velocity * Time.deltaTime);

            // Remember the last spot on dry land, and go back there if we fall in the sea.
            if (controller.isGrounded && transform.position.y > drownHeight + 0.3f)
            {
                lastSafePosition = transform.position;
            }
            else if (transform.position.y < drownHeight)
            {
                Teleport(lastSafePosition);
            }
        }

        /// <summary>Instantly turn to face a direction (used when casting).</summary>
        public void FaceDirection(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        public void Teleport(Vector3 position)
        {
            controller.enabled = false; // CharacterController ignores position changes while enabled
            transform.position = position;
            controller.enabled = true;
            verticalVelocity = 0f;
        }
    }
}

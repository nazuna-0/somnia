using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person character movement.
/// WASD moves relative to the camera, the character turns towards the movement
/// direction, and the final speed is passed to the Animator as a float.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    public float turnSpeed = 12f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;

    [Header("Animation")]
    public Animator animator;
    public string speedParameter = "Speed";

    private CharacterController controller;
    private Vector3 velocity;
    private Transform cam;
    private int speedHash;
    private bool hasSpeedParameter;

    /// <summary>Movement speed in metres per second (used by the Animator).</summary>
    public float CurrentSpeed { get; private set; }

    public bool IsGrounded => controller != null && controller.isGrounded;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (Camera.main != null) cam = Camera.main.transform;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            speedHash = Animator.StringToHash(speedParameter);
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == speedHash && p.type == AnimatorControllerParameterType.Float)
                {
                    hasSpeedParameter = true;
                    break;
                }
            }
        }
    }

    void Update()
    {
        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;

        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y = 1;
            if (Keyboard.current.sKey.isPressed) input.y = -1;
            if (Keyboard.current.aKey.isPressed) input.x = -1;
            if (Keyboard.current.dKey.isPressed) input.x = 1;
        }

        // Camera-relative directions, flattened so looking down does not slow movement.
        Vector3 forward = cam != null ? cam.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
        forward.Normalize();
        right.Normalize();

        Vector3 move = forward * input.y + right * input.x;
        if (move.sqrMagnitude > 1f) move.Normalize();

        CurrentSpeed = move.magnitude * speed;

        // Turn the character towards the direction of travel.
        if (move.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        controller.Move(move * speed * Time.deltaTime);

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && controller.isGrounded)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null && hasSpeedParameter)
            animator.SetFloat(speedHash, Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.01f, speed)));
    }
}

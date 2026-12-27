using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    public float turnSpeed = 12f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;

    [Header("Walk / Run")]
    [Tooltip("When enabled, the player walks at walkSpeed and holds Left Shift to run at runSpeed. When disabled, speed is used directly (legacy behaviour).")]
    public bool walkByDefault = false;
    public float walkSpeed = 2.1f;
    public float runSpeed = 5f;

    [Header("Jumping")]
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.12f;
    public float groundedStickVelocity = -2f;

    [Header("Animation")]
    public Animator animator;
    public string speedParameter = "Speed";
    public string runningParameter = "Running";
    public string groundedParameter = "Grounded";
    public string jumpParameter = "Jump";

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private Transform cam;
    private int speedHash;
    private int runningHash;
    private int groundedHash;
    private int jumpHash;
    private bool hasSpeedParameter;
    private bool hasRunningParameter;
    private bool hasGroundedParameter;
    private bool hasJumpParameter;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool spaceWasPressed;
    private float animatorSpeed;

    /// <summary>Actual planar movement speed in metres per second (used by the Animator).</summary>
    public float CurrentSpeed { get; private set; }

    /// <summary>Normalised planar speed (0 idle .. 1 top speed) driven into the Animator.</summary>
    public float NormalisedSpeed { get; private set; }

    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsRunning { get; private set; }
    public float ActiveTopSpeed => GetTopSpeed();

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (Camera.main != null) cam = Camera.main.transform;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            speedHash = Animator.StringToHash(speedParameter);
            runningHash = Animator.StringToHash(runningParameter);
            groundedHash = Animator.StringToHash(groundedParameter);
            jumpHash = Animator.StringToHash(jumpParameter);

            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == speedHash && p.type == AnimatorControllerParameterType.Float) hasSpeedParameter = true;
                else if (p.nameHash == runningHash && p.type == AnimatorControllerParameterType.Bool) hasRunningParameter = true;
                else if (p.nameHash == groundedHash && p.type == AnimatorControllerParameterType.Bool) hasGroundedParameter = true;
                else if (p.nameHash == jumpHash && p.type == AnimatorControllerParameterType.Trigger) hasJumpParameter = true;
            }
        }
    }

    float GetTopSpeed()
    {
        if (!walkByDefault) return Mathf.Max(0.01f, speed);
        return Mathf.Max(walkSpeed, runSpeed > 0.01f ? runSpeed : speed);
    }

    float GetMoveSpeed(bool running)
    {
        if (!walkByDefault) return speed;
        if (running) return runSpeed > 0.01f ? runSpeed : speed;
        return walkSpeed;
    }

    void Update()
    {
        if (controller == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        bool grounded = controller.isGrounded;
        if (grounded) coyoteTimer = coyoteTime;
        else coyoteTimer -= dt;

        Keyboard keyboard = Keyboard.current;
        Vector2 input = Vector2.zero;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) input.y = 1;
            if (keyboard.sKey.isPressed) input.y = -1;
            if (keyboard.aKey.isPressed) input.x = -1;
            if (keyboard.dKey.isPressed) input.x = 1;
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

        bool runHeld = keyboard != null && keyboard.leftShiftKey.isPressed;
        IsRunning = walkByDefault ? (runHeld && move.sqrMagnitude > 0.0001f) : true;
        float moveSpeed = GetMoveSpeed(IsRunning);

        // Turn the character towards the direction of travel.
        if (move.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * dt));
        }

        // Buffer jump presses slightly so a press just before landing still works.
        // Track the rising edge explicitly from isPressed so jump input behaves identically
        // regardless of when the Input System's update step runs relative to gameplay scripts.
        bool spacePressed = keyboard != null && keyboard.spaceKey.isPressed;
        if (spacePressed && !spaceWasPressed)
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= dt;
        spaceWasPressed = spacePressed;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            verticalVelocity.y = Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight) * -2f * gravity);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            if (animator != null && hasJumpParameter) animator.SetTrigger(jumpHash);
        }

        if (controller.isGrounded && verticalVelocity.y < 0f)
            verticalVelocity.y = groundedStickVelocity;

        verticalVelocity.y += gravity * dt;

        // A single CharacterController.Move per frame keeps collisions and grounding consistent.
        Vector3 planar = move * moveSpeed;
        controller.Move((planar + verticalVelocity) * dt);

        if ((controller.collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity.y > 0f)
            verticalVelocity.y = 0f;

        Vector3 actualVelocity = controller.velocity;
        CurrentSpeed = new Vector2(actualVelocity.x, actualVelocity.z).magnitude;

        float topSpeed = GetTopSpeed();
        NormalisedSpeed = Mathf.Clamp01(CurrentSpeed / topSpeed);

        if (animator != null)
        {
            animatorSpeed = Mathf.MoveTowards(animatorSpeed, NormalisedSpeed, 6f * dt);
            if (hasSpeedParameter) animator.SetFloat(speedHash, animatorSpeed);
            if (hasRunningParameter) animator.SetBool(runningHash, IsRunning);
            if (hasGroundedParameter) animator.SetBool(groundedHash, controller.isGrounded);
        }
    }
}

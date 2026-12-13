using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple third-person orbit camera.
/// Mouse moves the camera around the target, a sphere cast pulls the camera in
/// when a wall is between it and the player so it never clips through geometry.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float heightOffset = 1.45f;

    [Header("Orbit")]
    public float distance = 4.2f;
    public float mouseSensitivity = 0.15f;
    public float minPitch = -30f;
    public float maxPitch = 70f;
    public float startPitch = 12f;

    [Header("Smoothing")]
    public float followSmooth = 14f;
    public float collisionRadius = 0.25f;

    [Header("Cursor")]
    public bool lockCursor = true;

    private float yaw;
    private float pitch;
    private Vector3 smoothPivot;

    void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        pitch = startPitch;

        if (target != null)
        {
            yaw = target.eulerAngles.y;
            smoothPivot = target.position + Vector3.up * heightOffset;
        }

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        // Esc releases the mouse, left click captures it again.
        if (lockCursor && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (lockCursor && Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool canLook = !lockCursor || Cursor.lockState == CursorLockMode.Locked;

        if (canLook && Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch -= delta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Vector3 pivot = target.position + Vector3.up * heightOffset;
        smoothPivot = Vector3.Lerp(smoothPivot, pivot, followSmooth * Time.deltaTime);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = smoothPivot - rotation * Vector3.forward * distance;

        float allowed = distance;
        Vector3 dir = desired - smoothPivot;
        float len = dir.magnitude;
        if (len > 0.001f)
        {
            dir /= len;
            RaycastHit[] hits = Physics.SphereCastAll(smoothPivot, collisionRadius, dir, distance,
                ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                // Ignore the player's own colliders.
                if (hits[i].collider.transform.IsChildOf(target)) continue;
                if (hits[i].distance < allowed) allowed = Mathf.Max(0.4f, hits[i].distance);
            }
        }

        transform.position = smoothPivot - rotation * Vector3.forward * allowed;
        transform.rotation = rotation;
    }
}

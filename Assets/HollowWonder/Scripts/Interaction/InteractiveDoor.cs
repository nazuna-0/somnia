using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable hinged door. Attach to the hinge transform (with the leaf and its collider as children).
/// The hinge's authored rotation is the closed pose; <see cref="openAngle"/> is applied around the
/// hinge's local up axis with smooth easing. Toggling is driven by <see cref="InteractiveDoorManager"/>,
/// but Open()/Close()/Toggle() can also be called from other scripts or UnityEvents.
/// </summary>
[DisallowMultipleComponent]
public class InteractiveDoor : MonoBehaviour
{
    public static readonly List<InteractiveDoor> All = new List<InteractiveDoor>();

    [Header("Hinge")]
    [Tooltip("Transform that rotates. Defaults to this transform (the component should live on the hinge).")]
    public Transform hinge;
    [Tooltip("Signed rotation in degrees from the closed pose to the fully open pose, around the hinge's local up axis.")]
    public float openAngle = 95f;

    [Header("Motion")]
    public float openSeconds = 1.1f;
    public float closeSeconds = 0.9f;
    [Tooltip("When enabled the door starts fully open; otherwise it starts closed.")]
    public bool startsOpen = false;

    [Header("Prompt")]
    public string doorName = "Door";
    [TextArea] public string openPrompt = "E to open";
    [TextArea] public string closePrompt = "E to close";

    [Header("Double doors (optional)")]
    [Tooltip("Second leaf of a double door. Opening/closing this door also toggles the partner.")]
    public InteractiveDoor pairedDoor;

    Quaternion closedRotation;
    Quaternion openRotation;
    float openAmount;
    float target;
    bool initialised;
    float leafLength = 1f;

    /// <summary>True when the door is commanded open (even while the leaf is still swinging).</summary>
    public bool IsOpen => initialised ? target >= 0.5f : startsOpen;

    /// <summary>0 = closed, 1 = fully open. Useful for tests and animation.</summary>
    public float OpenAmount => openAmount;

    /// <summary>True while the leaf is still moving towards its target pose.</summary>
    public bool IsMoving => Mathf.Abs(openAmount - target) > 0.0005f;

    /// <summary>Prompt the manager should currently display for this door.</summary>
    public string Prompt => IsOpen ? closePrompt : openPrompt;

    /// <summary>Direction the leaf extends from the hinge when closed (flat, world space).</summary>
    public Vector3 ClosedLeafDirection
    {
        get
        {
            EnsureInitialised();
            Vector3 d = closedRotation * Vector3.right;
            d.y = 0f;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }
    }

    /// <summary>World-space point roughly at the centre of the closed leaf, used for prompt distance checks.</summary>
    public Vector3 FocusPoint
    {
        get
        {
            EnsureInitialised();
            return hinge.position + ClosedLeafDirection * (leafLength * 0.5f) + Vector3.up * 1.15f;
        }
    }

    public float LeafLength => leafLength;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry()
    {
        All.Clear();
    }

    void Awake()
    {
        EnsureInitialised();
        openAmount = startsOpen ? 1f : 0f;
        target = openAmount;
        ApplyRotation();
    }

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void EnsureInitialised()
    {
        if (initialised) return;
        if (hinge == null) hinge = transform;
        closedRotation = hinge.localRotation;
        openRotation = closedRotation * Quaternion.AngleAxis(openAngle, Vector3.up);

        // The leaf is the child carrying the BoxCollider; its local X size is the leaf width.
        BoxCollider leaf = hinge.GetComponentInChildren<BoxCollider>(true);
        if (leaf != null)
        {
            Vector3 scale = leaf.transform.lossyScale;
            float sx = Mathf.Abs(scale.x) > 0.0001f ? Mathf.Abs(scale.x) : 1f;
            leafLength = leaf.size.x * sx;
        }
        initialised = true;
    }

    void Update()
    {
        if (!initialised) EnsureInitialised();
        if (Mathf.Approximately(openAmount, target)) return;

        float duration = target > openAmount ? Mathf.Max(0.01f, openSeconds) : Mathf.Max(0.01f, closeSeconds);
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / duration);
        ApplyRotation();
    }

    void ApplyRotation()
    {
        float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openAmount));
        hinge.localRotation = Quaternion.Slerp(closedRotation, openRotation, eased);
    }

    void ApplyTarget(bool open)
    {
        EnsureInitialised();
        target = open ? 1f : 0f;
    }

    void ApplyImmediate(bool open)
    {
        EnsureInitialised();
        target = open ? 1f : 0f;
        openAmount = target;
        ApplyRotation();
    }

    public void Open()
    {
        ApplyTarget(true);
        if (pairedDoor != null && pairedDoor != this) pairedDoor.ApplyTarget(true);
    }

    public void Close()
    {
        ApplyTarget(false);
        if (pairedDoor != null && pairedDoor != this) pairedDoor.ApplyTarget(false);
    }

    public void Toggle()
    {
        EnsureInitialised();
        bool open = target < 0.5f;
        ApplyTarget(open);
        if (pairedDoor != null && pairedDoor != this) pairedDoor.ApplyTarget(open);
    }

    /// <summary>Set the target state without animation and snap the leaf there immediately.</summary>
    public void SetOpenImmediate(bool open)
    {
        ApplyImmediate(open);
        if (pairedDoor != null && pairedDoor != this) pairedDoor.ApplyImmediate(open);
    }

    /// <summary>
    /// True when a character standing at <paramref name="feetPosition"/> is inside the swept area
    /// of the closing leaf. Used to avoid closing a door through the player.
    /// </summary>
    public bool BlocksClosing(Vector3 feetPosition, float radius = 0.32f)
    {
        EnsureInitialised();
        Vector3 hingePos = hinge.position;
        if (Mathf.Abs(feetPosition.y - hingePos.y) > 1.9f) return false;

        Vector3 a = new Vector3(hingePos.x, 0f, hingePos.z);
        Vector3 dir = ClosedLeafDirection;
        Vector3 b = a + dir * leafLength;
        Vector3 p = new Vector3(feetPosition.x, 0f, feetPosition.z);
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq) : 0f;
        Vector3 closest = a + ab * t;
        return Vector3.Distance(p, closest) < radius + 0.06f;
    }
}

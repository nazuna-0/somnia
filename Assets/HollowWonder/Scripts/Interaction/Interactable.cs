using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base for anything Alice can use with E. Add a subclass to an object, set its range, and
/// <see cref="PlayerInteractor"/> finds it by itself. To make a new kind of interaction, derive
/// from this class and implement <see cref="Interact"/>.
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [Tooltip("Text shown after the [E] key in the prompt.")]
    public string prompt = "Interact";
    [Tooltip("How close Alice must be, in metres, measured along the floor.")]
    public float range = 1.3f;
    [Tooltip("Point she looks at and the range is measured from, in this object's local space.")]
    public Vector3 focusOffset;
    [Tooltip("Alice turns towards the object before the interaction starts.")]
    public bool turnToFace = true;

    public virtual Vector3 FocusPoint => transform.TransformPoint(focusOffset);

    /// <summary>Return false to hide the prompt for now, for example while a door is moving.</summary>
    public virtual bool IsAvailable(PlayerInteractor player) => true;

    /// <summary>Called once Alice has finished turning. Call player.Say(...) to show dialogue.</summary>
    public abstract void Interact(PlayerInteractor player);

    protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() => All.Clear();

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.7f, 0.3f);
        Gizmos.DrawWireSphere(FocusPoint, range);
    }
}

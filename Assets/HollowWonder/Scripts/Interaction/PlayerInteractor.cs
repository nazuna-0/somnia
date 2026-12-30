using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Finds the nearest usable <see cref="Interactable"/>, shows its prompt and runs it when E is pressed.
/// This is the only script in the scene that reads E. Movement and camera input stay with
/// PlayerController and ThirdPersonCamera, which are switched off while Alice turns and speaks
/// and switched back on afterwards.
/// </summary>
[DefaultExecutionOrder(50)] // after PlayerController, so the idle blend below has the last word
[RequireComponent(typeof(PlayerController))]
public class PlayerInteractor : MonoBehaviour
{
    public ThirdPersonCamera playerCamera;
    public DialogueUI ui;
    [Tooltip("Time Alice takes to turn right around. Smaller turns are quicker.")]
    public float turnSeconds = 0.8f;
    [Tooltip("Short pause between facing the object and speaking.")]
    public float settleSeconds = 0.15f;

    /// <summary>The object the prompt currently refers to, or null.</summary>
    public Interactable Current { get; private set; }
    /// <summary>True from the E press until control is handed back.</summary>
    public bool Busy { get; private set; }

    PlayerController controller;
    string[] pendingLines;
    bool eWasDown = true; // a key already held when the scene starts does not count as a press
    float easeUntil;

    void Awake() => controller = GetComponent<PlayerController>();

    /// <summary>Shows dialogue. Alice stays locked until the last line is closed.</summary>
    public void Say(params string[] lines) => pendingLines = lines;

    void Update()
    {
        bool pressed = PressedE();
        if (Busy) { if (pressed) ui.Advance(); return; }

        // PlayerController resumes from the speed it had when it was switched off. Hold the Animator to
        // her real speed for a moment so she does not take a phantom step after the dialogue.
        if (Time.time < easeUntil && controller.animator != null && controller.enabled)
            controller.animator.SetFloat(controller.speedParameter, Mathf.Min(controller.animator.GetFloat(controller.speedParameter), controller.NormalisedSpeed));

        Current = ui.IsOpen ? null : Nearest();
        ui.ShowPrompt(Current != null ? Current.prompt : null);
        if (pressed && Current != null && controller.enabled && controller.IsGrounded) StartCoroutine(Run(Current));
    }

    /// <summary>True only on the frame E goes down, so holding it never opens, closes or repeats anything.</summary>
    bool PressedE()
    {
        bool down = Keyboard.current != null && Keyboard.current.eKey.isPressed, pressed = down && !eWasDown;
        eWasDown = down;
        return pressed;
    }

    Interactable Nearest()
    {
        Interactable best = null; float bestDistance = float.MaxValue;
        foreach (Interactable i in Interactable.All)
        {
            Vector3 d = i.FocusPoint - transform.position;
            if (Mathf.Abs(d.y) > 2.2f) continue;
            d.y = 0;
            if (d.magnitude > i.range || d.magnitude >= bestDistance || !i.IsAvailable(this) || !CanSee(i)) continue;
            best = i; bestDistance = d.magnitude;
        }
        return best;
    }

    /// <summary>Stops things being used through walls.</summary>
    bool CanSee(Interactable i)
    {
        Vector3 eye = transform.position + Vector3.up * 1.45f, to = i.FocusPoint - eye;
        foreach (RaycastHit h in Physics.RaycastAll(eye, to.normalized, Mathf.Max(0, to.magnitude - 0.08f), ~0, QueryTriggerInteraction.Ignore))
            if (!h.transform.IsChildOf(transform) && !h.transform.IsChildOf(i.transform)) return false;
        return true;
    }

    IEnumerator Run(Interactable target)
    {
        Busy = true;
        ui.ShowPrompt(null);
        controller.enabled = false;
        if (playerCamera != null) playerCamera.enabled = false;

        Animator an = controller.animator;
        float startSpeed = an != null ? an.GetFloat(controller.speedParameter) : 0;
        Quaternion from = transform.rotation, to = from;
        Vector3 flat = target.FocusPoint - transform.position; flat.y = 0;
        if (target.turnToFace && flat.sqrMagnitude > 0.01f) to = Quaternion.LookRotation(flat);
        float duration = Mathf.Max(0.25f, turnSeconds * Mathf.Sqrt(Quaternion.Angle(from, to) / 180f));
        for (float t = 0; t < 1;)
        {
            t = Mathf.Min(1, t + Time.deltaTime / duration);
            transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
            if (an != null) an.SetFloat(controller.speedParameter, startSpeed * (1 - Mathf.Clamp01(t * 1.5f)));
            yield return null;
        }

        pendingLines = null;
        if (target != null) target.Interact(this);
        if (pendingLines != null && pendingLines.Length > 0)
        {
            yield return new WaitForSeconds(settleSeconds);
            ui.Open(pendingLines);
            while (ui.IsOpen && !ui.IsClosing) yield return null;
        }

        controller.enabled = true;
        if (playerCamera != null) playerCamera.enabled = true;
        easeUntil = Time.time + 0.4f;
        Busy = false;
    }

    void OnDisable()
    {
        // Never leave Alice frozen if this object is switched off part-way through.
        if (!Busy) return;
        if (controller != null) controller.enabled = true;
        if (playerCamera != null) playerCamera.enabled = true;
        Busy = false;
    }
}

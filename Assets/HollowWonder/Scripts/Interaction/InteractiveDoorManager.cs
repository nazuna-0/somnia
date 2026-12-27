using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player-side door interaction: finds the nearest interactive door in front of the player,
/// exposes the prompt text ("E to open" / "E to close"), toggles the door when E is pressed
/// and draws a small, subtle bottom-centre prompt. Reusable in any scene:
/// add it to the player object and place <see cref="InteractiveDoor"/> on door hinges.
/// </summary>
[DisallowMultipleComponent]
public class InteractiveDoorManager : MonoBehaviour
{
    [Header("Interaction")]
    public float searchRadius = 3.0f;
    public float maxVerticalDistance = 2.2f;
    [Tooltip("Minimum dot product between the player's facing and the direction to the door. Negative values allow slightly behind.")]
    public float facingThreshold = -0.25f;
    public Key interactKey = Key.E;

    [Header("HUD")]
    public int fontSize = 15;
    public int bottomMargin = 46;

    public InteractiveDoor FocusedDoor { get; private set; }
    public string PromptText { get; private set; } = "";
    public bool CloseBlocked { get; private set; }

    GUIStyle promptStyle;
    bool interactWasPressed;

    void Update()
    {
        FocusedDoor = FindBestDoor();
        CloseBlocked = false;

        // Rising-edge press from the raw key state, matching PlayerController's jump input, so a
        // single E press toggles exactly once regardless of when the Input System updates.
        Keyboard keyboard = Keyboard.current;
        var key = keyboard != null ? keyboard[interactKey] : null;
        bool pressed = key != null && key.isPressed;
        bool pressedThisUpdate = pressed && !interactWasPressed;
        interactWasPressed = pressed;

        if (FocusedDoor == null)
        {
            PromptText = "";
            return;
        }

        InteractiveDoor partner = FocusedDoor.pairedDoor;
        CloseBlocked = FocusedDoor.IsOpen &&
                       (FocusedDoor.BlocksClosing(transform.position) ||
                        (partner != null && partner.BlocksClosing(transform.position)));

        // The prompt always reflects only the door state: "E to open" or "E to close".
        PromptText = FocusedDoor.Prompt;

        if (pressedThisUpdate && !CloseBlocked)
            FocusedDoor.Toggle();
    }

    InteractiveDoor FindBestDoor()
    {
        InteractiveDoor best = null;
        float bestScore = float.MaxValue;
        Vector3 origin = transform.position + Vector3.up * 1.05f;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        for (int i = InteractiveDoor.All.Count - 1; i >= 0; i--)
        {
            InteractiveDoor door = InteractiveDoor.All[i];
            if (door == null) { InteractiveDoor.All.RemoveAt(i); continue; }
            if (!door.isActiveAndEnabled) continue;

            Vector3 delta = door.FocusPoint - origin;
            if (Mathf.Abs(delta.y) > maxVerticalDistance) continue;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > searchRadius) continue;

            float facing = distance > 0.45f ? Vector3.Dot(delta / distance, forward) : 1f;
            if (facing < facingThreshold) continue;

            float score = distance - facing * 0.35f;
            if (score < bestScore)
            {
                bestScore = score;
                best = door;
            }
        }
        return best;
    }

    void OnGUI()
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        if (string.IsNullOrEmpty(PromptText)) return;

        float scale = Mathf.Max(1f, Screen.height / 720f);
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Normal,
                wordWrap = false
            };
        }
        promptStyle.fontSize = Mathf.RoundToInt(fontSize * scale);

        var content = new GUIContent(PromptText);
        Vector2 size = promptStyle.CalcSize(content);
        float padX = 14f * scale, padY = 7f * scale;
        float w = size.x + padX * 2f;
        float h = size.y + padY * 2f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, Screen.height - (bottomMargin * scale) - h, w, h);

        // Small, subdued backing and text so the prompt stays readable without pulling focus.
        Texture2D white = Texture2D.whiteTexture;
        Color previous = GUI.color;
        GUI.color = new Color(0.02f, 0.025f, 0.032f, 0.44f);
        GUI.DrawTexture(rect, white);
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, w, h), content, promptStyle);
        GUI.color = new Color(0.86f, 0.85f, 0.80f, 0.88f);
        GUI.Label(rect, content, promptStyle);
        GUI.color = previous;
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Input bridge used only by the automated Scene 1 runtime test harness (test-only helper that
/// is spawned at runtime and not referenced by any scene). Runs before gameplay scripts
/// (DefaultExecutionOrder -10000) and feeds the synthetic test devices into the Input System
/// synchronously so PlayerController / ThirdPersonCamera read them during their normal
/// Update / LateUpdate calls.
/// </summary>
[DefaultExecutionOrder(-10000)]
public class OrphanagePlayProbe : MonoBehaviour
{
    public static Keyboard TestKeyboard;
    public static Mouse TestMouse;
    public static bool KeyW, KeyA, KeyS, KeyD, KeyShift, KeySpace, KeyE;
    public static Vector2 PendingMouseDelta;
    public static float PendingScroll;

    void Update()
    {
        if (TestKeyboard == null) return;

        var keys = new List<Key>();
        if (KeyW) keys.Add(Key.W);
        if (KeyA) keys.Add(Key.A);
        if (KeyS) keys.Add(Key.S);
        if (KeyD) keys.Add(Key.D);
        if (KeyShift) keys.Add(Key.LeftShift);
        if (KeySpace) keys.Add(Key.Space);
        if (KeyE) keys.Add(Key.E);
        InputSystem.QueueStateEvent(TestKeyboard, new KeyboardState(keys.ToArray()));

        if (TestMouse != null)
        {
            InputSystem.QueueStateEvent(TestMouse, new MouseState
            {
                delta = PendingMouseDelta,
                scroll = new Vector2(0f, PendingScroll)
            });
            PendingMouseDelta = Vector2.zero;
            PendingScroll = 0f;
        }

        // Batch mode has no focused Game View, so the Input System's own dynamic update does not
        // run. Flush the queued test-device states synchronously here.
        InputSystem.Update();
    }
}

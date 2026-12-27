using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>
    /// Automated play-mode walkthrough tests for Scene 1. Uses the real Input System devices
    /// (WASD, Left Shift, Space, mouse delta) so PlayerController and ThirdPersonCamera are
    /// exercised exactly as a player would drive them.
    ///
    /// Run from batch mode:
    ///   Unity.exe -batchmode -projectPath ... -executeMethod HollowWonder.OrphanageEditor.OrphanageRuntimeTests.RunFromCommandLine
    /// (do not pass -quit; the harness exits the editor itself when finished).
    /// </summary>
    [InitializeOnLoad]
    public static class OrphanageRuntimeTests
    {
        const string ActiveKey = "HW_OrphanageRuntimeTests_Active";

        static readonly Stack<IEnumerator> routineStack = new Stack<IEnumerator>();
        static bool started;
        static int failures;
        static Keyboard testKeyboard;
        static Mouse testMouse;
        static PlayerController pc;
        static CharacterController cc;
        static ThirdPersonCamera tpc;
        static Animator animator;
        static Transform player;
        static Transform cam;
        static bool keyW, keyA, keyS, keyD, keyShift, keySpace;
        static Vector2 pendingMouseDelta;
        static float jumpPeakObserved;
        static bool jumpSawAirborne;
        static bool jumpSawUngroundedParam;
        static float animSpeedDuringWalk;
        static float animSpeedDuringRun;
        static bool animRunningDuringWalk;
        static bool animRunningDuringRun;
        static InteractiveDoorManager doorManager;
        static bool aliceIdleStateOk;
        static bool aliceWalkStateOk;
        static bool aliceRunStateOk;
        static bool aliceJumpStateSeen;
        static bool aliceLocomotionAfterLanding;

        static OrphanageRuntimeTests()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ActiveKey, true);
            EditorSceneManager.OpenScene(OrphanageLayout.ScenePath, OpenSceneMode.Single);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (!started)
            {
                started = true;
                routineStack.Clear();
                routineStack.Push(RunAll());
            }

            try
            {
                bool advanced;
                do
                {
                    advanced = false;
                    if (routineStack.Count == 0)
                    {
                        Finish();
                        return;
                    }
                    IEnumerator top = routineStack.Peek();
                    if (!top.MoveNext())
                    {
                        routineStack.Pop();
                        advanced = true;
                    }
                    else if (top.Current is IEnumerator nested)
                    {
                        routineStack.Push(nested);
                        advanced = true;
                    }
                } while (advanced && routineStack.Count > 0 && !EditorApplication.isPlaying);
            }
            catch (Exception ex)
            {
                Fail("Harness exception: " + ex);
                Finish();
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            ClearKeys();
            SessionState.SetBool(ActiveKey, false);
            Debug.Log("ORPHANAGE_RUNTIME_RESULT|" + (failures == 0 ? "PASS" : "FAIL") + "|failures=" + failures);
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static void Note(string message)
        {
            Debug.Log("ORPHANAGE_RUNTIME|" + message);
        }

        static void Check(bool condition, string message)
        {
            if (!condition) Fail(message);
        }

        static void Fail(string message)
        {
            failures++;
            Debug.LogError("ORPHANAGE_RUNTIME_FAIL|" + message);
        }

        // ---- Input helpers -------------------------------------------------------

        static void SetKeys(bool w = false, bool a = false, bool s = false, bool d = false, bool shift = false, bool space = false)
        {
            keyW = w; keyA = a; keyS = s; keyD = d; keyShift = shift; keySpace = space;
            OrphanagePlayProbe.KeyW = w;
            OrphanagePlayProbe.KeyA = a;
            OrphanagePlayProbe.KeyS = s;
            OrphanagePlayProbe.KeyD = d;
            OrphanagePlayProbe.KeyShift = shift;
            OrphanagePlayProbe.KeySpace = space;
        }

        static void ClearKeys()
        {
            keyW = keyA = keyS = keyD = keyShift = keySpace = false;
            OrphanagePlayProbe.KeyW = OrphanagePlayProbe.KeyA = OrphanagePlayProbe.KeyS = false;
            OrphanagePlayProbe.KeyD = OrphanagePlayProbe.KeyShift = OrphanagePlayProbe.KeySpace = false;
            OrphanagePlayProbe.KeyE = false;
        }

        static void SetMoveDirection(Vector3 worldDir)
        {
            // Camera is kept at yaw 90 for all navigation tests:
            // camera forward = +X (W), camera right = -Z (D), so +Z = A and -X = S.
            float ix = -worldDir.z;
            float iy = worldDir.x;
            SetKeys(w: iy > 0.25f, s: iy < -0.25f, a: ix < -0.25f, d: ix > 0.25f);
        }

        // ---- Yield helpers -------------------------------------------------------

        static IEnumerator WaitGame(float seconds)
        {
            float start = Time.time;
            while (Time.time - start < seconds) yield return null;
        }

        static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string label)
        {
            float start = Time.time;
            while (!condition())
            {
                if (Time.time - start > timeoutSeconds)
                {
                    Fail("Timeout waiting for " + label);
                    yield break;
                }
                yield return null;
            }
        }

        static void Teleport(Vector3 position, float yaw = 90f)
        {
            ClearKeys();
            cc.enabled = false;
            player.position = position;
            player.rotation = Quaternion.Euler(0f, yaw, 0f);
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        static IEnumerator TeleportAndSettle(Vector3 position, string label, float yaw = 90f)
        {
            Teleport(position, yaw);
            yield return WaitGame(0.55f);
            Check(cc.isGrounded, "Player not grounded after teleport to " + label + " pos=" + player.position);
            if (!cc.isGrounded) Note("afterTeleportNotGrounded|" + label + "|pos=" + player.position.ToString("F2"));
        }

        static IEnumerator WalkPath(string label, float timeoutSeconds, params Vector3[] points)
        {
            float start = Time.time;
            float lastProgressTime = Time.time;
            float bestDistance = float.MaxValue;
            int index = 0;
            while (index < points.Length)
            {
                Vector3 target = points[index];
                Vector3 pos = player.position;
                Vector3 flat = new Vector3(target.x - pos.x, 0f, target.z - pos.z);
                float dist = flat.magnitude;
                if (dist < 0.16f)
                {
                    index++;
                    bestDistance = float.MaxValue;
                    lastProgressTime = Time.time;
                    continue;
                }

                SetMoveDirection(flat / dist);

                if (dist < bestDistance - 0.03f)
                {
                    bestDistance = dist;
                    lastProgressTime = Time.time;
                }
                if (Time.time - lastProgressTime > 1.4f)
                {
                    Fail("Stuck during " + label + " at " + pos.ToString("F2") + " heading to " + target.ToString("F2") +
                         " dist=" + dist.ToString("F2"));
                    ClearKeys();
                    yield break;
                }
                if (Time.time - start > timeoutSeconds)
                {
                    Fail("Path timeout during " + label + " at " + pos.ToString("F2") + " target=" + target.ToString("F2"));
                    ClearKeys();
                    yield break;
                }
                yield return null;
            }
            ClearKeys();
            yield return WaitGame(0.12f);
        }

        static IEnumerator HoldKeys(float seconds, bool w = false, bool a = false, bool s = false, bool d = false, bool shift = false)
        {
            SetKeys(w: w, a: a, s: s, d: d, shift: shift);
            yield return WaitGame(seconds);
            ClearKeys();
            yield return WaitGame(0.15f);
        }

        static IEnumerator MouseDelta(float dx, float dy)
        {
            if (testMouse == null) yield break;
            OrphanagePlayProbe.PendingMouseDelta = new Vector2(dx, dy);
            yield return null;
            yield return WaitGame(0.25f);
        }

        static IEnumerator Wheel(float notches)
        {
            if (testMouse == null) yield break;
            int count = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(notches)));
            float dir = Mathf.Sign(notches);
            for (int i = 0; i < count; i++)
            {
                OrphanagePlayProbe.PendingScroll = 120f * dir;
                int guard = 0;
                while (OrphanagePlayProbe.PendingScroll != 0f && guard++ < 500) yield return null;
                yield return null;
            }
        }

        // ---- Door and animator helpers -------------------------------------------

        static IEnumerator PressE()
        {
            OrphanagePlayProbe.KeyE = true;
            yield return WaitGame(0.14f);
            OrphanagePlayProbe.KeyE = false;
            yield return WaitGame(0.08f);
        }

        static InteractiveDoor FindDoor(string doorName)
        {
            foreach (InteractiveDoor d in InteractiveDoor.All)
                if (d != null && d.doorName == doorName) return d;
            return null;
        }

        static bool DoorMatches(InteractiveDoor door, string pattern)
        {
            if (door == null || pattern == null) return false;
            if (pattern.EndsWith("*")) return door.doorName.StartsWith(pattern.Substring(0, pattern.Length - 1));
            return door.doorName == pattern;
        }

        static IEnumerator WaitForDoorFocus(string pattern, float timeoutSeconds)
        {
            if (doorManager == null) yield break;
            float start = Time.time;
            while (!DoorMatches(doorManager.FocusedDoor, pattern))
            {
                if (Time.time - start > timeoutSeconds)
                {
                    Fail("Door not focused: wanted " + pattern + " got " +
                         (doorManager.FocusedDoor != null ? doorManager.FocusedDoor.doorName : "none") +
                         " prompt='" + doorManager.PromptText + "' player=" + player.position.ToString("F2") +
                         " fwd=" + player.forward.ToString("F2"));
                    yield break;
                }
                yield return null;
            }
            yield return WaitGame(0.06f);
        }

        static IEnumerator OpenFocusedDoorByE(string pattern, float timeoutSeconds = 2.5f)
        {
            yield return WaitForDoorFocus(pattern, 1.5f);
            if (doorManager == null || !DoorMatches(doorManager.FocusedDoor, pattern)) yield break;
            InteractiveDoor door = doorManager.FocusedDoor;
            Check(!door.IsOpen, "Door already open before pressing E: " + door.doorName);
            Check(!doorManager.CloseBlocked, "CloseBlocked unexpectedly true for closed door " + door.doorName);
            Check(doorManager.PromptText == "E to open",
                "Open prompt unexpected for " + door.doorName + ": '" + doorManager.PromptText + "'");
            yield return PressE();
            Check(door.IsOpen, "Door did not react to E (open): " + door.doorName);
            float mid = door.OpenAmount;
            yield return WaitUntil(() => !door.IsMoving && door.OpenAmount > 0.995f, timeoutSeconds, "door open " + door.doorName);
            yield return WaitGame(0.08f);
            Check(mid > 0.005f && mid < 0.95f, "Door snapped open instead of swinging smoothly: " + door.doorName + " mid=" + mid);
            Check(DoorMatches(doorManager.FocusedDoor, pattern) && doorManager.PromptText == "E to close",
                "Close prompt unexpected for " + door.doorName + ": '" + doorManager.PromptText + "'");
            if (door.pairedDoor != null)
                Check(door.pairedDoor.IsOpen && door.pairedDoor.OpenAmount > 0.995f,
                    "Paired leaf did not open with " + door.doorName);
            Note("doorE|open|" + door.doorName + "|midAmount=" + mid.ToString("F2") + "|amount=" + door.OpenAmount.ToString("F2") +
                 "|paired=" + (door.pairedDoor != null));
        }

        static IEnumerator CloseFocusedDoorByE(string pattern, float timeoutSeconds = 2.5f)
        {
            yield return WaitForDoorFocus(pattern, 1.5f);
            if (doorManager == null || !DoorMatches(doorManager.FocusedDoor, pattern)) yield break;
            InteractiveDoor door = doorManager.FocusedDoor;
            Check(door.IsOpen, "Door is not open before pressing E to close: " + door.doorName);
            Check(!doorManager.CloseBlocked, "CloseBlocked unexpectedly true while clear of " + door.doorName);
            Check(doorManager.PromptText == "E to close",
                "Close prompt unexpected for " + door.doorName + ": '" + doorManager.PromptText + "'");
            yield return PressE();
            Check(!door.IsOpen, "Door did not react to E (close): " + door.doorName);
            float mid = door.OpenAmount;
            yield return WaitUntil(() => !door.IsMoving && door.OpenAmount < 0.005f, timeoutSeconds, "door close " + door.doorName);
            yield return WaitGame(0.08f);
            Check(mid > 0.05f && mid < 0.995f, "Door snapped closed instead of swinging smoothly: " + door.doorName + " mid=" + mid);
            Check(DoorMatches(doorManager.FocusedDoor, pattern) && doorManager.PromptText == "E to open",
                "Open prompt not restored for " + door.doorName + ": '" + doorManager.PromptText + "'");
            if (door.pairedDoor != null)
                Check(!door.pairedDoor.IsOpen && door.pairedDoor.OpenAmount < 0.005f,
                    "Paired leaf did not close with " + door.doorName);
            Note("doorE|close|" + door.doorName + "|midAmount=" + mid.ToString("F2") + "|amount=" + door.OpenAmount.ToString("F2") +
                 "|paired=" + (door.pairedDoor != null));
        }

        static string AnimatorClipSummary()
        {
            AnimatorClipInfo[] infos = animator.GetCurrentAnimatorClipInfo(0);
            string s = "";
            for (int i = 0; i < infos.Length; i++)
                s += (i > 0 ? "+" : "") + (infos[i].clip != null ? infos[i].clip.name : "null") + ":" + infos[i].weight.ToString("F2");
            return s;
        }

        static IEnumerator FaceCameraYaw(float targetYaw, string label)
        {
            Vector3 f = cam.forward;
            f.y = 0f;
            float current = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(current, targetYaw);
            if (Mathf.Abs(delta) > 1f) yield return MouseDelta(delta / tpc.mouseSensitivity, 0f);
            yield return null;
        }

        static float CameraYaw()
        {
            Vector3 f = cam.forward;
            f.y = 0f;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        static float ZoomDistance()
        {
            Vector3 pivot = player.position + Vector3.up * tpc.heightOffset;
            return Vector3.Distance(cam.position, pivot);
        }

        static bool IsInsideAlice(Vector3 point)
        {
            SkinnedMeshRenderer[] smrs = player.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (smrs.Length == 0) return false;
            Bounds b = smrs[0].bounds;
            for (int i = 1; i < smrs.Length; i++) b.Encapsulate(smrs[i].bounds);
            return b.Contains(point);
        }

        // ---- Main test routine ---------------------------------------------------

        static IEnumerator RunAll()
        {
            while (Time.frameCount < 4) yield return null;

            pc = UnityEngine.Object.FindObjectOfType<PlayerController>();
            cc = pc != null ? pc.GetComponent<CharacterController>() : null;
            tpc = UnityEngine.Object.FindObjectOfType<ThirdPersonCamera>();
            animator = pc != null ? pc.animator : null;
            doorManager = pc != null ? pc.GetComponent<InteractiveDoorManager>() : null;
            player = pc != null ? pc.transform : null;
            cam = Camera.main != null ? Camera.main.transform : null;
            Check(pc != null && cc != null && tpc != null && animator != null && player != null && cam != null,
                "Required scene components missing at play start|pc=" + (pc != null) + "|cc=" + (cc != null) +
                "|tpc=" + (tpc != null) + "|anim=" + (animator != null) + "|player=" + (player != null) +
                "|cam=" + (cam != null) + "|scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path +
                "|roots=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().rootCount);
            if (pc == null || cc == null || tpc == null || animator == null || player == null || cam == null)
            {
                foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    string comps = "";
                    foreach (Component c in root.GetComponentsInChildren<Component>(true))
                        comps += c != null ? c.GetType().Name + "," : "MISSING,";
                    Note("rootDiag|" + root.name + "|active=" + root.activeSelf + "|inactiveHierarchy=" + root.activeInHierarchy +
                         "|comps=" + comps.Substring(0, Mathf.Min(comps.Length, 220)));
                }
                yield break;
            }

            testKeyboard = InputSystem.AddDevice<Keyboard>("HW_TestKeyboard");
            testMouse = InputSystem.AddDevice<Mouse>("HW_TestMouse");
            testKeyboard.MakeCurrent();
            testMouse.MakeCurrent();
            var probeGO = new GameObject("Probe_TEMP");
            probeGO.AddComponent<OrphanagePlayProbe>();
            OrphanagePlayProbe.TestKeyboard = testKeyboard;
            OrphanagePlayProbe.TestMouse = testMouse;
            OrphanagePlayProbe.PendingMouseDelta = Vector2.zero;
            OrphanagePlayProbe.PendingScroll = 0f;
            ClearKeys();
            yield return WaitGame(0.7f);
            Note("start|player=" + player.position.ToString("F2") + "|grounded=" + cc.isGrounded +
                 "|camera=" + cam.position.ToString("F2") +
                 "|animCtl=" + (animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "null"));

            // 1. Spawn state.
            Check(Vector3.Distance(new Vector3(player.position.x, 0f, player.position.z),
                      new Vector3(OrphanageLayout.SpawnPosition.x, 0f, OrphanageLayout.SpawnPosition.z)) < 0.2f,
                "Spawn position drifted: " + player.position);
            Check(cc.isGrounded, "Player not grounded at spawn");
            Check(Camera.main != null && Camera.main.WorldToViewportPoint(player.position + Vector3.up * 1.1f).z > 0f,
                "Camera does not see player at spawn");
            AnimatorStateInfo idleInfo = animator.GetCurrentAnimatorStateInfo(0);
            aliceIdleStateOk = idleInfo.IsName("Locomotion") && animator.GetFloat("Speed") < 0.12f;
            Check(aliceIdleStateOk, "Alice not idling in Locomotion at spawn: stateLocomotion=" + idleInfo.IsName("Locomotion") +
                  " speedParam=" + animator.GetFloat("Speed") + " clips=" + AnimatorClipSummary());
            Note("aliceIdle|stateLocomotion=" + idleInfo.IsName("Locomotion") + "|speedParam=" + animator.GetFloat("Speed").ToString("F2") +
                 "|clips=" + AnimatorClipSummary());
            Note("spawn|ok|y=" + player.position.y.ToString("F3"));

            // 1b. Editable temporary lighting stays muted/cold/dark at runtime.
            GameObject lightingRoot = GameObject.Find("Lighting_Temporary");
            Check(lightingRoot != null, "Lighting_Temporary root missing in play mode");
            if (lightingRoot != null)
            {
                Light[] tempLights = lightingRoot.GetComponentsInChildren<Light>(true);
                int dirLights = 0, spotLights = 0, pointLights = 0;
                bool warmOrWhite = false;
                foreach (Light l in tempLights)
                {
                    Color c = l.color;
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    if (max > 0.88f || c.b < c.r - 0.06f) warmOrWhite = true;
                    if (l.type == LightType.Directional)
                    {
                        dirLights++;
                        Check(l.intensity >= 0.15f && l.intensity <= 0.65f, "Directional key not dim: " + l.intensity);
                        Check(l.shadowStrength >= 0.75f && l.shadows != LightShadows.None, "Directional shadows not deep: " + l.shadowStrength);
                    }
                    else if (l.type == LightType.Spot)
                    {
                        spotLights++;
                        Check(l.intensity > 0.1f && l.intensity <= 4.0f, "Spot light not in range: " + l.intensity);
                        Check(l.shadowStrength >= 0.70f && l.shadows != LightShadows.None, "Spot shadows not deep: " + l.shadowStrength);
                    }
                    else if (l.type == LightType.Point) pointLights++;
                }
                Check(tempLights.Length == 21 && dirLights == 1 && spotLights == 4 && pointLights == 16,
                    "Temporary lights unexpected: total=" + tempLights.Length + " dir=" + dirLights + " spot=" + spotLights + " point=" + pointLights);
                Check(!warmOrWhite, "A temporary light is too white or warm/yellow");
                Check(UnityEngine.Object.FindObjectsOfType<Light>().Length == tempLights.Length,
                    "Found lights outside Lighting_Temporary at runtime");
                Color ambSky = RenderSettings.ambientSkyColor, ambEq = RenderSettings.ambientEquatorColor, ambGr = RenderSettings.ambientGroundColor;
                Check(RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight &&
                      Mathf.Max(ambSky.r, Mathf.Max(ambSky.g, ambSky.b)) <= 0.27f &&
                      Mathf.Max(ambEq.r, Mathf.Max(ambEq.g, ambEq.b)) <= 0.16f &&
                      Mathf.Max(ambGr.r, Mathf.Max(ambGr.g, ambGr.b)) <= 0.12f,
                    "Ambient lighting not dark/cold: " + ambSky + " / " + ambEq + " / " + ambGr);
                Check(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear &&
                      Mathf.Max(RenderSettings.fogColor.r, Mathf.Max(RenderSettings.fogColor.g, RenderSettings.fogColor.b)) <= 0.10f,
                    "Fog not enabled/dark at runtime: " + RenderSettings.fogColor);
                Note("lighting|total=" + tempLights.Length + "|dir=" + dirLights + "|spot=" + spotLights + "|point=" + pointLights + "|ambientSky=" + ambSky +
                     "|fog=" + RenderSettings.fogColor + "|warmOrWhite=" + warmOrWhite);
            }

            // 2. Walk (default, no Shift) with W. Camera starts facing +X, so W should move east.
            Vector3 p0 = player.position;
            SetKeys(w: true);
            yield return WaitGame(1.3f);
            animSpeedDuringWalk = animator.GetFloat("Speed");
            animRunningDuringWalk = animator.GetBool("Running");
            string walkClips = AnimatorClipSummary();
            aliceWalkStateOk = animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") && walkClips.Length > 0;
            Vector3 p1 = player.position;
            yield return WaitGame(0.6f);
            Vector3 p2 = player.position;
            float walkSpeed = Vector3.Distance(new Vector3(p1.x, 0, p1.z), new Vector3(p2.x, 0, p2.z)) / 0.6f;
            ClearKeys();
            yield return WaitGame(0.3f);
            Check(Vector3.Dot((p2 - p0).normalized, Vector3.right) > 0.9f, "W did not move along camera forward (+X): " + (p2 - p0));
            Check(walkSpeed > 1.85f && walkSpeed < 2.35f, "Walk speed not ~2.1 m/s: " + walkSpeed);
            Check(Mathf.Abs(walkSpeed - pc.walkSpeed) < 0.2f, "Walk speed differs from walkSpeed field: " + walkSpeed);
            Check(!animRunningDuringWalk, "Animator Running=true while walking");
            // NormalisedSpeed = measured planar speed / top (run) speed, so walking at 2.1 of 5.0 reads 0.42.
            Check(animSpeedDuringWalk > 0.3f && animSpeedDuringWalk < 0.6f, "Animator Speed not driven while walking: " + animSpeedDuringWalk);
            Check(aliceWalkStateOk, "Alice not in Locomotion with an active walk clip: stateLocomotion=" +
                  animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") + " clips=" + walkClips);
            Note("walk|speed=" + walkSpeed.ToString("F2") + "|animSpeed=" + animSpeedDuringWalk.ToString("F2") +
                 "|runningParam=" + animRunningDuringWalk + "|stateLocomotion=" + animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") +
                 "|clips=" + walkClips);

            // 3. Run (hold Left Shift). Teleport to the west end of the hall so there is a clear run lane east.
            yield return TeleportAndSettle(new Vector3(-10.6f, 0f, -2.6f), "spawn for run");
            Vector3 r0 = player.position;
            SetKeys(w: true, shift: true);
            yield return WaitGame(0.7f);
            animSpeedDuringRun = animator.GetFloat("Speed");
            animRunningDuringRun = animator.GetBool("Running");
            string runClips = AnimatorClipSummary();
            aliceRunStateOk = animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") && runClips.Length > 0;
            Vector3 r1 = player.position;
            yield return WaitGame(0.35f);
            Vector3 r2 = player.position;
            float runSpeed = Vector3.Distance(new Vector3(r1.x, 0, r1.z), new Vector3(r2.x, 0, r2.z)) / 0.35f;
            ClearKeys();
            yield return WaitGame(0.3f);
            Check(runSpeed > 4.5f && runSpeed < 5.5f, "Run speed not ~5.0 m/s: " + runSpeed);
            Check(animRunningDuringRun, "Animator Running=false while running");
            Check(animSpeedDuringRun > 0.85f, "Animator Speed not near 1 while running: " + animSpeedDuringRun);
            Check(aliceRunStateOk, "Alice not in Locomotion with an active run clip: clips=" + runClips);
            Note("run|speed=" + runSpeed.ToString("F2") + "|animSpeed=" + animSpeedDuringRun.ToString("F2") +
                 "|runningParam=" + animRunningDuringRun + "|isRunning=" + pc.IsRunning +
                 "|stateLocomotion=" + animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") + "|clips=" + runClips);

            // 4. Jump with Space (from rest on the hall floor).
            yield return TeleportAndSettle(OrphanageLayout.SpawnPosition, "spawn for jump");
            float floorY = player.position.y;
            jumpPeakObserved = floorY;
            jumpSawAirborne = false;
            jumpSawUngroundedParam = false;
            aliceJumpStateSeen = false;
            aliceLocomotionAfterLanding = false;
            SetKeys(space: true);
            float jStart = Time.time;
            int heldTicks = 0;
            while (Time.time - jStart < 2.2f)
            {
                if (heldTicks == 1) SetKeys();
                heldTicks++;
                jumpPeakObserved = Mathf.Max(jumpPeakObserved, player.position.y);
                if (!cc.isGrounded) jumpSawAirborne = true;
                if (!animator.GetBool("Grounded")) jumpSawUngroundedParam = true;
                AnimatorStateInfo jumpInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (jumpInfo.IsName("Jump") && jumpInfo.normalizedTime > 0.02f) aliceJumpStateSeen = true;
                yield return null;
            }
            Note("jumpHoldTicks|ticks=" + heldTicks);
            ClearKeys();
            yield return WaitGame(0.2f);
            float rise = jumpPeakObserved - floorY;
            float landWait = Time.time;
            while (Time.time - landWait < 2.0f && !animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")) yield return null;
            aliceLocomotionAfterLanding = animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion");
            Check(jumpSawAirborne, "Jump never left the ground");
            Check(rise > 0.75f && rise < 1.45f, "Jump apex height unexpected: " + rise);
            Check(cc.isGrounded && Mathf.Abs(player.position.y - floorY) < 0.08f,
                "Did not land back on floor after jump: y=" + player.position.y + " grounded=" + cc.isGrounded);
            Check(jumpSawUngroundedParam, "Animator Grounded param stayed true while airborne");
            Check(aliceJumpStateSeen, "Animator never entered the Jump state during the jump");
            Check(aliceLocomotionAfterLanding, "Animator did not return to Locomotion after landing");
            Check(animator.GetBool("Grounded"), "Animator Grounded param not restored after landing");
            Note("jump|rise=" + rise.ToString("F2") + "|airborne=" + jumpSawAirborne + "|landY=" + player.position.y.ToString("F3") +
                 "|groundedParamFalse=" + jumpSawUngroundedParam + "|jumpState=" + aliceJumpStateSeen +
                 "|locomotionAfterLanding=" + aliceLocomotionAfterLanding + "|clips=" + AnimatorClipSummary());

            // 5. Solid wall collision (walk into Main Hall west wall, south of the main entrance).
            yield return TeleportAndSettle(new Vector3(-9.0f, 0f, -3.0f), "hall for wall collision");
            yield return HoldKeys(2.2f, s: true); // S = -X with camera yaw 90
            float stopX = player.position.x;
            Check(stopX <= -11.05f && stopX >= -11.42f, "Wall collision stop position unexpected: x=" + stopX);
            Check(player.position.y > -0.1f && Mathf.Abs(player.position.z + 3.0f) < 0.2f, "Player deflected during wall test: " + player.position);
            Note("wallCollision|stopX=" + stopX.ToString("F3") + "|wallInnerX=-11.6|radius=0.29");

            // 5b. Interactive doors: proximity prompt, E opens/closes with a smooth hinge swing,
            //     close is refused while standing in the leaf sweep, double doors move as a pair,
            //     and the grand main entrance can be walked through into the porch.
            Check(doorManager != null, "InteractiveDoorManager missing on Player at runtime");
            Check(InteractiveDoor.All.Count == 12, "Expected 12 registered InteractiveDoors, found " + InteractiveDoor.All.Count);
            foreach (string requiredDoor in new[]
                     {
                         "MainEntrance_North", "MainEntrance_South", "MainHallDouble_North", "MainHallDouble_South",
                         "Ground_Parlour", "Ground_Refectory", "Ground_Kitchen", "Ground_Washroom",
                         "Upper_Infirmary", "Upper_Matron", "Upper_Girls", "Upper_Boys"
                     })
                Check(FindDoor(requiredDoor) != null, "Interactive door not registered at runtime: " + requiredDoor);

            if (doorManager != null)
            {
                // --- Parlour door: prompt, open, blocked close, close ---
                InteractiveDoor parlourDoor = FindDoor("Ground_Parlour");
                Check(parlourDoor != null, "Ground_Parlour door missing at runtime");
                if (parlourDoor != null)
                {
                    yield return TeleportAndSettle(new Vector3(3.01f, 0f, -0.50f), "corridor in front of Parlour door", 180f);
                    yield return WaitForDoorFocus("Ground_Parlour", 1.5f);
                    Check(doorManager.FocusedDoor == parlourDoor, "Focus is not the Parlour door");
                    Check(doorManager.PromptText == "E to open", "Parlour prompt before opening unexpected: '" + doorManager.PromptText + "'");
                    Check(!parlourDoor.IsOpen && parlourDoor.OpenAmount < 0.01f, "Parlour door should start closed");
                    Check(!doorManager.CloseBlocked, "CloseBlocked should be false for a closed door");
                    Quaternion closedRot = parlourDoor.transform.rotation;
                    yield return PressE();
                    Check(parlourDoor.IsOpen, "Parlour door did not react to E (open)");
                    float midOpen = parlourDoor.OpenAmount;
                    yield return WaitUntil(() => !parlourDoor.IsMoving && parlourDoor.OpenAmount > 0.995f, 2.5f, "Parlour door open");
                    yield return WaitGame(0.08f);
                    Check(midOpen > 0.005f && midOpen < 0.95f, "Parlour door snapped open instead of swinging: mid=" + midOpen);
                    float swingAngle = Quaternion.Angle(closedRot, parlourDoor.transform.rotation);
                    Check(swingAngle > 60f, "Parlour door hinge rotated too little: " + swingAngle);
                    Check(doorManager.FocusedDoor == parlourDoor && doorManager.PromptText == "E to close",
                        "Parlour prompt after opening unexpected: '" + doorManager.PromptText + "'");

                    // Stand inside the swept leaf area: closing must be refused with a clear prompt.
                    yield return TeleportAndSettle(new Vector3(3.01f, 0f, -1.26f), "Parlour doorway for blocked close", 180f);
                    yield return WaitForDoorFocus("Ground_Parlour", 1.5f);
                    Check(doorManager.CloseBlocked, "CloseBlocked was not set while standing in the Parlour doorway");
                    Check(doorManager.PromptText == "E to close", "Blocked close prompt unexpected: '" + doorManager.PromptText + "'");
                    yield return PressE();
                    Check(parlourDoor.IsOpen && parlourDoor.OpenAmount > 0.99f, "Parlour door closed while player stood in its sweep");

                    // Step clear and press E again: smooth close back to the authored closed pose.
                    yield return TeleportAndSettle(new Vector3(3.01f, 0f, -0.50f), "corridor clear of Parlour door", 180f);
                    yield return WaitForDoorFocus("Ground_Parlour", 1.5f);
                    Check(!doorManager.CloseBlocked && doorManager.PromptText == "E to close",
                        "Parlour prompt when clear unexpected: '" + doorManager.PromptText + "' blocked=" + doorManager.CloseBlocked);
                    yield return PressE();
                    Check(!parlourDoor.IsOpen, "Parlour door did not react to E (close)");
                    float midClose = parlourDoor.OpenAmount;
                    yield return WaitUntil(() => !parlourDoor.IsMoving && parlourDoor.OpenAmount < 0.005f, 2.5f, "Parlour door close");
                    yield return WaitGame(0.08f);
                    Check(midClose > 0.05f && midClose < 0.995f, "Parlour door snapped closed instead of swinging: mid=" + midClose);
                    Check(doorManager.FocusedDoor == parlourDoor && doorManager.PromptText == "E to open",
                        "Parlour prompt after closing unexpected: '" + doorManager.PromptText + "'");
                    float closedAngle = Quaternion.Angle(closedRot, parlourDoor.transform.rotation);
                    Check(closedAngle < 1f, "Parlour door did not return to its closed rotation: " + closedAngle);
                    Note("doorPromptBlockedClose|swingDeg=" + swingAngle.ToString("F1") + "|midOpen=" + midOpen.ToString("F2") +
                         "|blockedPrompt='" + doorManager.PromptText + "'|midClose=" + midClose.ToString("F2") +
                         "|closedAngle=" + closedAngle.ToString("F2"));
                }

                // --- Double doors between Main Hall and ground corridor (opened with E, kept open for walkthrough) ---
                yield return TeleportAndSettle(new Vector3(-0.6f, 0f, 0f), "hall facing double doors", 90f);
                yield return OpenFocusedDoorByE("MainHallDouble_*", 2.2f);
                Check(FindDoor("MainHallDouble_North").IsOpen && FindDoor("MainHallDouble_South").IsOpen,
                    "Main hall double doors did not both open from one E press");

                // --- Grand main entrance: paired leaves, walk through into the porch and back ---
                yield return TeleportAndSettle(new Vector3(-9.3f, 0f, 0f), "hall facing main entrance", 270f);
                yield return OpenFocusedDoorByE("MainEntrance_*", 3.0f);
                Check(FindDoor("MainEntrance_North").OpenAmount > 0.995f && FindDoor("MainEntrance_South").OpenAmount > 0.995f,
                    "Main entrance leaves did not both finish opening");
                yield return WalkPath("hall_to_entrance_porch", 9f, new Vector3(-12.9f, 0f, 0f));
                Check(player.position.x < -12.4f && Mathf.Abs(player.position.y) < 0.15f && cc.isGrounded,
                    "Did not walk through the open main entrance into the porch: " + player.position + " grounded=" + cc.isGrounded);
                yield return WalkPath("porch_back_to_hall", 9f, new Vector3(-10.6f, 0f, 0f));
                Check(player.position.x > -11.5f && Mathf.Abs(player.position.y) < 0.15f,
                    "Did not walk back from porch into the hall: " + player.position);
                yield return TeleportAndSettle(new Vector3(-9.3f, 0f, 0f), "hall clear of main entrance", 270f);
                yield return CloseFocusedDoorByE("MainEntrance_*", 3.0f);
                Check(FindDoor("MainEntrance_North").OpenAmount < 0.005f && FindDoor("MainEntrance_South").OpenAmount < 0.005f,
                    "Main entrance leaves did not both close");
                Note("mainEntranceWalkthrough|enteredPorch=true|returnedToHall=true|pairedOpenClose=true");
            }

            // 6. Walk from spawn through the Main Hall cased opening into the ground corridor and to its east end.
            yield return TeleportAndSettle(new Vector3(-3.2f, 0f, -1.6f), "hall for corridor approach");
            yield return WalkPath("spawn_to_ground_corridor", 16f,
                new Vector3(-1.2f, 0f, 0f),
                new Vector3(0.9f, 0f, 0f),
                new Vector3(4.2f, 0f, 0f),
                new Vector3(10.6f, 0f, 0f));
            Check(player.position.x > 9.9f && Mathf.Abs(player.position.z) < 0.25f && Mathf.Abs(player.position.y) < 0.1f,
                "Did not reach ground corridor east end: " + player.position);
            Note("groundCorridor|reachedEastEnd|pos=" + player.position.ToString("F2"));

            // 7. Ground floor rooms: E opens each room door from the corridor, walk in and back, E closes it.
            yield return TeleportAndSettle(new Vector3(3.01f, 0f, -0.50f), "corridor at Parlour door", 180f);
            yield return OpenFocusedDoorByE("Ground_Parlour");
            yield return WalkPath("enter_parlour", 7f, new Vector3(3.01f, 0f, -2.5f));
            Check(player.position.z < -2.2f && Mathf.Abs(player.position.y) < 0.1f, "Parlour not entered: " + player.position);
            yield return WalkPath("return_parlour", 7f, new Vector3(3.01f, 0f, 0f));
            Check(Mathf.Abs(player.position.z) < 0.25f, "Could not return to corridor from Parlour: " + player.position);
            yield return TeleportAndSettle(new Vector3(3.01f, 0f, -0.50f), "corridor at Parlour door to close", 180f);
            yield return CloseFocusedDoorByE("Ground_Parlour");

            yield return TeleportAndSettle(new Vector3(9.25f, 0f, -0.50f), "corridor at Refectory door", 180f);
            yield return OpenFocusedDoorByE("Ground_Refectory");
            yield return WalkPath("enter_refectory", 7f, new Vector3(9.25f, 0f, -2.5f));
            Check(player.position.z < -2.2f && Mathf.Abs(player.position.y) < 0.1f, "Refectory not entered: " + player.position);
            yield return WalkPath("return_refectory", 7f, new Vector3(9.25f, 0f, 0f));
            Check(Mathf.Abs(player.position.z) < 0.25f, "Could not return to corridor from Refectory: " + player.position);
            yield return TeleportAndSettle(new Vector3(9.25f, 0f, -0.50f), "corridor at Refectory door to close", 180f);
            yield return CloseFocusedDoorByE("Ground_Refectory");

            yield return TeleportAndSettle(new Vector3(3.01f, 0f, 0.50f), "corridor at Kitchen door", 0f);
            yield return OpenFocusedDoorByE("Ground_Kitchen");
            yield return WalkPath("enter_kitchen", 7f, new Vector3(3.01f, 0f, 2.5f));
            Check(player.position.z > 2.2f && Mathf.Abs(player.position.y) < 0.1f, "Kitchen not entered: " + player.position);
            yield return WalkPath("return_kitchen", 7f, new Vector3(3.01f, 0f, 0f));
            Check(Mathf.Abs(player.position.z) < 0.25f, "Could not return to corridor from Kitchen: " + player.position);
            yield return TeleportAndSettle(new Vector3(3.01f, 0f, 0.50f), "corridor at Kitchen door to close", 0f);
            yield return CloseFocusedDoorByE("Ground_Kitchen");

            yield return TeleportAndSettle(new Vector3(9.25f, 0f, 0.50f), "corridor at Washroom door", 0f);
            yield return OpenFocusedDoorByE("Ground_Washroom");
            yield return WalkPath("enter_washroom", 7f, new Vector3(9.25f, 0f, 2.5f));
            Check(player.position.z > 2.2f && Mathf.Abs(player.position.y) < 0.1f, "Washroom not entered: " + player.position);
            yield return WalkPath("return_washroom", 7f, new Vector3(9.25f, 0f, 0f));
            Check(Mathf.Abs(player.position.z) < 0.25f, "Could not return to corridor from Washroom: " + player.position);
            yield return TeleportAndSettle(new Vector3(9.25f, 0f, 0.50f), "corridor at Washroom door to close", 0f);
            yield return CloseFocusedDoorByE("Ground_Washroom");
            Note("groundRooms|all4EnteredAndExitedByWalking|all4OpenedAndClosedByE");

            // Close the Main Hall double doors again with E and confirm both leaves return closed.
            yield return TeleportAndSettle(new Vector3(-0.6f, 0f, 0f), "hall facing double doors to close", 90f);
            yield return CloseFocusedDoorByE("MainHallDouble_*", 2.2f);
            Check(!FindDoor("MainHallDouble_North").IsOpen && !FindDoor("MainHallDouble_South").IsOpen,
                "Main hall double doors did not both close from one E press");
            Note("mainHallDoubleDoors|pairedOpenCloseByE=true");

            // 8. Stair ascent: walk up the ramp from the Main Hall to the landing, then through the upper opening
            //    into the upper corridor and to its east end.
            yield return TeleportAndSettle(new Vector3(-0.92f, 0f, -6.8f), "stair bottom");
            yield return WalkPath("ascend_stairs_to_landing", 16f,
                new Vector3(-0.92f, 0f, -5.4f),
                new Vector3(-0.92f, 0f, -3.8f),
                new Vector3(-0.92f, 0f, -2.2f),
                new Vector3(-0.92f, 0f, -0.95f),
                new Vector3(-0.92f, 0f, 0.5f),
                new Vector3(0.85f, 0f, 0.5f));
            Check(player.position.x > 0.5f && Mathf.Abs(player.position.y - 3.85f) < 0.12f && cc.isGrounded,
                "Did not reach upper corridor via stairs: " + player.position + " grounded=" + cc.isGrounded);
            float landingY = player.position.y;
            yield return WalkPath("upper_corridor_to_east_end", 14f,
                new Vector3(4.2f, 0f, 0.5f),
                new Vector3(10.6f, 0f, 0.5f));
            Check(player.position.x > 9.9f && Mathf.Abs(player.position.y - 3.85f) < 0.12f,
                "Did not reach upper corridor east end: " + player.position);
            Note("stairsAscent|landingY=" + landingY.ToString("F3") + "|upperEnd=" + player.position.ToString("F2"));

            // 9. Stair guards on the landing (west and north edges) block walking off.
            yield return TeleportAndSettle(new Vector3(-0.8f, 3.85f, 0.5f), "upper landing guard test");
            yield return HoldKeys(1.2f, s: true); // -X toward west guard
            Check(player.position.x > -1.55f && player.position.x < -1.2f && Mathf.Abs(player.position.y - 3.85f) < 0.1f,
                "West landing guard did not stop player: " + player.position);
            float westStopX = player.position.x;
            yield return TeleportAndSettle(new Vector3(-0.8f, 3.85f, 0.5f), "upper landing guard test north");
            yield return HoldKeys(1.2f, a: true); // +Z toward north guard
            Check(player.position.z < 1.15f && player.position.z > 0.85f && Mathf.Abs(player.position.y - 3.85f) < 0.1f,
                "North landing guard did not stop player: " + player.position);
            Note("landingGuards|westStopX=" + westStopX.ToString("F3") + "|northStopZ=" + player.position.z.ToString("F3"));

            // 10. Stair descent: walk from the landing down the ramp back to the ground floor.
            yield return TeleportAndSettle(new Vector3(-0.9f, 3.85f, 0.5f), "landing for descent");
            yield return WalkPath("descend_stairs_to_hall", 16f,
                new Vector3(-0.92f, 0f, -0.55f),
                new Vector3(-0.92f, 0f, -2.2f),
                new Vector3(-0.92f, 0f, -4.0f),
                new Vector3(-0.92f, 0f, -5.8f),
                new Vector3(-0.92f, 0f, -6.7f));
            Check(cc.isGrounded && Mathf.Abs(player.position.y) < 0.1f && player.position.z < -6.4f,
                "Did not descend stairs to ground: " + player.position + " grounded=" + cc.isGrounded);
            Note("stairsDescent|groundY=" + player.position.y.ToString("F3") + "|pos=" + player.position.ToString("F2"));

            // 11. Upper floor rooms: E opens each door from the landing corridor, walk in and back, E closes it.
            yield return TeleportAndSettle(new Vector3(3.01f, 3.85f, 0.50f), "upper corridor at Infirmary door", 180f);
            yield return OpenFocusedDoorByE("Upper_Infirmary");
            yield return WalkPath("enter_infirmary", 7f, new Vector3(3.01f, 3.85f, -2.5f));
            Check(player.position.z < -2.2f && Mathf.Abs(player.position.y - 3.85f) < 0.1f, "Infirmary not entered: " + player.position);
            yield return WalkPath("return_infirmary", 7f, new Vector3(3.01f, 3.85f, 0.50f));
            Check(Mathf.Abs(player.position.z - 0.5f) < 0.25f, "Could not return to upper corridor from Infirmary: " + player.position);
            yield return TeleportAndSettle(new Vector3(3.01f, 3.85f, 0.50f), "upper corridor at Infirmary door to close", 180f);
            yield return CloseFocusedDoorByE("Upper_Infirmary");

            yield return TeleportAndSettle(new Vector3(9.25f, 3.85f, 0.50f), "upper corridor at Matron door", 180f);
            yield return OpenFocusedDoorByE("Upper_Matron");
            yield return WalkPath("enter_matron", 7f, new Vector3(9.25f, 3.85f, -2.5f));
            Check(player.position.z < -2.2f && Mathf.Abs(player.position.y - 3.85f) < 0.1f, "Matron room not entered: " + player.position);
            yield return WalkPath("return_matron", 7f, new Vector3(9.25f, 3.85f, 0.50f));
            Check(Mathf.Abs(player.position.z - 0.5f) < 0.25f, "Could not return to upper corridor from Matron: " + player.position);
            yield return TeleportAndSettle(new Vector3(9.25f, 3.85f, 0.50f), "upper corridor at Matron door to close", 180f);
            yield return CloseFocusedDoorByE("Upper_Matron");

            yield return TeleportAndSettle(new Vector3(3.01f, 3.85f, 0.50f), "upper corridor at Girls Dormitory door", 0f);
            yield return OpenFocusedDoorByE("Upper_Girls");
            yield return WalkPath("enter_girls", 7f, new Vector3(3.01f, 3.85f, 3.0f));
            Check(player.position.z > 2.7f && Mathf.Abs(player.position.y - 3.85f) < 0.1f, "Girls Dormitory not entered: " + player.position);
            yield return WalkPath("return_girls", 7f, new Vector3(3.01f, 3.85f, 0.50f));
            Check(Mathf.Abs(player.position.z - 0.5f) < 0.25f, "Could not return to upper corridor from Girls Dormitory: " + player.position);
            yield return TeleportAndSettle(new Vector3(3.01f, 3.85f, 0.50f), "upper corridor at Girls Dormitory door to close", 0f);
            yield return CloseFocusedDoorByE("Upper_Girls");

            yield return TeleportAndSettle(new Vector3(9.25f, 3.85f, 0.50f), "upper corridor at Boys Dormitory door", 0f);
            yield return OpenFocusedDoorByE("Upper_Boys");
            yield return WalkPath("enter_boys", 7f, new Vector3(9.25f, 3.85f, 3.0f));
            Check(player.position.z > 2.7f && Mathf.Abs(player.position.y - 3.85f) < 0.1f, "Boys Dormitory not entered: " + player.position);
            yield return WalkPath("return_boys", 7f, new Vector3(9.25f, 3.85f, 0.50f));
            Check(Mathf.Abs(player.position.z - 0.5f) < 0.25f, "Could not return to upper corridor from Boys Dormitory: " + player.position);
            yield return TeleportAndSettle(new Vector3(9.25f, 3.85f, 0.50f), "upper corridor at Boys Dormitory door to close", 0f);
            yield return CloseFocusedDoorByE("Upper_Boys");
            Note("upperRooms|all4EnteredAndExitedByWalking|all4OpenedAndClosedByE");

            // 12. Third-person mouse orbit: +90 deg yaw then -90 deg yaw.
            yield return TeleportAndSettle(OrphanageLayout.SpawnPosition, "orbit test");
            // In batch mode the OS refuses to hold a cursor lock, so ThirdPersonCamera's
            // "locked cursor" gate would ignore mouse deltas. Start() already requested the lock
            // (lockCursor == true); temporarily use the controller's own unlocked path so the real
            // mouse-look code is still exercised.
            bool lockWasRequested = tpc.lockCursor;
            tpc.lockCursor = false;
            yield return WaitGame(0.4f);
            Vector3 fwdBefore = cam.forward;
            yield return MouseDelta(600f, 0f); // +90 deg yaw at 0.15 sens
            Vector3 fwdAfter = cam.forward;
            float yawChange = Vector3.SignedAngle(new Vector3(fwdBefore.x, 0, fwdBefore.z), new Vector3(fwdAfter.x, 0, fwdAfter.z), Vector3.up);
            Check(lockWasRequested, "ThirdPersonCamera.lockCursor was not enabled in scene");
            Check(Mathf.Abs(yawChange - 90f) < 8f, "Mouse orbit yaw change unexpected: " + yawChange);
            Check(Vector3.Distance(cam.position, player.position) < tpc.distance + 1f, "Camera flew away after orbit");
            yield return MouseDelta(-600f, 0f);
            Vector3 fwdBack = cam.forward;
            float yawBack = Vector3.SignedAngle(new Vector3(fwdBefore.x, 0, fwdBefore.z), new Vector3(fwdBack.x, 0, fwdBack.z), Vector3.up);
            Check(Mathf.Abs(yawBack) < 8f, "Mouse orbit did not return to original yaw: " + yawBack);
            Note("cameraOrbit|yawChange=" + yawChange.ToString("F1") + "|returnedDelta=" + yawBack.ToString("F1"));

            // 13. Camera collision: face across the Parlour so the desired camera position is behind the south wall.
            yield return MouseDelta(-600f, 0f); // total yaw now 0, camera forward +Z, desired camera south of player
            yield return TeleportAndSettle(new Vector3(3.01f, 0f, -6.78f), "camera collision in Parlour");
            yield return WaitGame(0.8f);
            Vector3 pivot = player.position + Vector3.up * tpc.heightOffset;
            float actualDist = Vector3.Distance(cam.position, pivot);
            Check(cam.position.z > -8.4f, "Camera clipped through south wall: " + cam.position);
            Check(actualDist < tpc.distance - 0.8f, "Camera collision did not pull camera in: dist=" + actualDist);
            Note("cameraCollision|desired=" + tpc.distance.ToString("F2") + "|actual=" + actualDist.ToString("F2") +
                 "|cam=" + cam.position.ToString("F2"));

            // 14. Mouse-wheel zoom: smooth easing, limits, rotation, collision in narrow spaces and on the stairs.
            Check(Mathf.Abs(tpc.distance - 4.2f) < 0.01f, "Default camera distance changed: " + tpc.distance);
            Check(tpc.minDistance >= 1.5f && tpc.maxDistance <= 7f && tpc.maxDistance > tpc.distance,
                "Zoom limits not sensible: min=" + tpc.minDistance + " max=" + tpc.maxDistance);

            // 14a. Large open space (Main Hall): default framing, one notch eases smoothly out.
            yield return TeleportAndSettle(new Vector3(-6.0f, 0f, 0f), "Main Hall zoom test");
            yield return FaceCameraYaw(0f, "hall zoom baseline");
            yield return WaitGame(0.9f);
            float baseDist = ZoomDistance();
            Check(Mathf.Abs(baseDist - tpc.distance) < 0.08f, "Default zoom distance in open hall unexpected: " + baseDist);
            float beforeNotch = ZoomDistance();
            float tNotch = -1f;
            yield return Wheel(-1f);
            tNotch = Time.time;
            int notchGuard = 0;
            while (Time.time - tNotch < 0.045f && notchGuard++ < 200000) yield return null;
            float midDist = ZoomDistance();
            Check(midDist > beforeNotch + 0.015f, "Zoom did not begin moving after wheel notch: " + midDist + " vs " + beforeNotch);
            Check(midDist < beforeNotch + tpc.zoomStep * 0.85f, "Zoom jumped instantly instead of easing: " + midDist + " from " + beforeNotch);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - (baseDist + tpc.zoomStep)) < 0.035f, 3f, "zoom out one notch settle");
            float afterOne = ZoomDistance();
            Check(Mathf.Abs(afterOne - (baseDist + tpc.zoomStep)) < 0.05f,
                "One wheel notch did not move camera by zoomStep: " + afterOne + " expected=" + (baseDist + tpc.zoomStep));
            Note("zoomStep|before=" + beforeNotch.ToString("F2") + "|mid=" + midDist.ToString("F2") + "|after=" + afterOne.ToString("F2") +
                 "|step=" + tpc.zoomStep);

            // 14b. Max zoom-out clamp.
            yield return Wheel(-8f);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - tpc.maxDistance) < 0.04f, 4f, "zoom out to max");
            float maxDist = ZoomDistance();
            Check(maxDist <= tpc.maxDistance + 0.05f, "Zoomed past maxDistance: " + maxDist);
            yield return Wheel(-3f);
            yield return WaitGame(0.7f);
            float maxDist2 = ZoomDistance();
            Check(Mathf.Abs(maxDist2 - maxDist) < 0.04f, "Zoom not clamped at maxDistance: " + maxDist2 + " vs " + maxDist);
            Note("zoomOutMax|max=" + maxDist.ToString("F2") + "|afterExtra=" + maxDist2.ToString("F2") + "|limit=" + tpc.maxDistance);

            // 14c. Min zoom-in clamp, no clipping into Alice, still nicely framed.
            yield return Wheel(14f);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - tpc.minDistance) < 0.04f, 4f, "zoom in to min");
            float minDist = ZoomDistance();
            Check(minDist >= tpc.minDistance - 0.04f, "Zoomed closer than minDistance: " + minDist);
            yield return Wheel(4f);
            yield return WaitGame(0.7f);
            float minDist2 = ZoomDistance();
            Check(minDist2 >= tpc.minDistance - 0.03f && Mathf.Abs(minDist2 - minDist) < 0.04f,
                "Zoom not clamped at minDistance: " + minDist2 + " vs " + minDist);
            bool insideAlice = IsInsideAlice(cam.position);
            float horizGap = new Vector2(cam.position.x - player.position.x, cam.position.z - player.position.z).magnitude;
            Vector3 vp = Camera.main.WorldToViewportPoint(player.position + Vector3.up * 1.0f);
            Check(!insideAlice, "Camera clipped inside Alice at min zoom: cam=" + cam.position);
            Check(horizGap > 1.3f, "Camera too close to Alice at min zoom: horizGap=" + horizGap);
            Check(vp.z > 0f && vp.x > 0.2f && vp.x < 0.8f && vp.y > 0.02f && vp.y < 0.98f,
                "Alice not comfortably framed at min zoom: vp=" + vp);
            Note("zoomInMin|dist=" + minDist.ToString("F2") + "|extra=" + minDist2.ToString("F2") + "|horizGap=" + horizGap.ToString("F2") +
                 "|insideAlice=" + insideAlice + "|camY=" + cam.position.y.ToString("F2") + "|vp=" + vp.ToString("F2"));

            // 14d. Rotation keeps working while zoomed in; zoom persists through the turn.
            yield return FaceCameraYaw(90f, "rotate at min zoom");
            Check(Mathf.Abs(Mathf.DeltaAngle(CameraYaw(), 90f)) < 3f, "Mouse rotation broken while zoomed in: yaw=" + CameraYaw());
            yield return WaitGame(0.35f);
            float minAfterRot = ZoomDistance();
            Check(Mathf.Abs(minAfterRot - tpc.minDistance) < 0.06f, "Zoom distance changed after rotating at min zoom: " + minAfterRot);
            yield return Wheel(-1f);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - (tpc.minDistance + tpc.zoomStep)) < 0.035f, 3f, "zoom out after rotate");
            Note("zoomRotate|yaw=" + CameraYaw().ToString("F1") + "|distBefore=" + minAfterRot.ToString("F2") +
                 "|distAfter=" + ZoomDistance().ToString("F2"));

            // 14e. Narrow ground corridor (3.00 m clear): camera collision while zooming in and out.
            yield return TeleportAndSettle(new Vector3(4.2f, 0f, 0f), "ground corridor zoom test");
            yield return FaceCameraYaw(180f, "ground corridor wall");
            yield return Wheel(10f);
            yield return WaitGame(1.0f);
            float corridorWantedIn = tpc.minDistance;
            float corridorActualIn = ZoomDistance();
            Check(cam.position.z < 1.70f, "Camera passed through ground corridor wall: z=" + cam.position.z);
            Check(corridorActualIn < corridorWantedIn - 0.4f, "Camera collision not active in narrow corridor: actual=" + corridorActualIn + " desired=" + corridorWantedIn);
            Check(corridorActualIn > 0.9f && corridorActualIn < 1.6f, "Corridor collision distance out of range: " + corridorActualIn);
            yield return Wheel(-3f);
            yield return WaitGame(1.1f);
            float corridorActualOut = ZoomDistance();
            Check(cam.position.z < 1.70f && cam.position.z > 0.55f, "Camera clipped corridor wall while zooming out: z=" + cam.position.z);
            Check(corridorActualOut < 1.6f, "Collision released inside narrow corridor while zoomed out: " + corridorActualOut);
            Note("zoomCorridorWall|desiredIn=" + corridorWantedIn.ToString("F2") + "|actualIn=" + corridorActualIn.ToString("F2") +
                 "|actualOut=" + corridorActualOut.ToString("F2") + "|camZ=" + cam.position.z.ToString("F2") + "|camX=" + cam.position.x.ToString("F2"));
            yield return FaceCameraYaw(90f, "ground corridor open");
            // Zoom out 3 notches total from minimum, staying short of the hall opening lintel/casing.
            float corridorTarget = tpc.minDistance + 3f * tpc.zoomStep;
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - corridorTarget) < 0.07f, 4f, "zoom extends along corridor after clearing wall");
            float corridorOpen = ZoomDistance();
            Check(Mathf.Abs(corridorOpen - corridorTarget) < 0.1f, "Zoom did not recover after rotating into open corridor: " + corridorOpen + " expected=" + corridorTarget);
            Check(cam.position.z > -1.70f && cam.position.z < 1.70f, "Corridor open-zoom camera left corridor walls: z=" + cam.position.z);
            Note("zoomCorridorOpen|dist=" + corridorOpen.ToString("F2") + "|expected=" + corridorTarget.ToString("F2") + "|yaw=" + CameraYaw().ToString("F1"));

            // 14f. Narrow upper corridor (3.20 m clear).
            yield return TeleportAndSettle(new Vector3(8.0f, 3.85f, 0.5f), "upper corridor zoom test");
            yield return FaceCameraYaw(0f, "upper corridor wall");
            yield return WaitGame(1.0f);
            float upperWall = ZoomDistance();
            Check(cam.position.z > -1.30f && cam.position.z < 0.5f, "Upper corridor camera went through wall: z=" + cam.position.z);
            Check(upperWall > 1.0f && upperWall < 1.7f, "Upper corridor collision distance unexpected: " + upperWall);
            // Zoom in one notch from max, then out 4 notches while at the wall, then rotate along the corridor
            // and verify the zoom target from before the rotation is reached once clear.
            yield return FaceCameraYaw(0f, "upper corridor wall before zoom");
            yield return Wheel(10f);
            yield return WaitGame(1.0f);
            float upperWallTarget = tpc.minDistance;
            Check(ZoomDistance() < upperWallTarget - 0.4f, "Upper corridor camera not collision-limited at min zoom: " + ZoomDistance());
            yield return Wheel(-6f);
            yield return WaitGame(1.1f);
            float upperOut = ZoomDistance();
            Check(Mathf.Abs(upperOut - upperWall) < 0.08f, "Zooming out moved camera through upper corridor wall: " + upperOut + " vs " + upperWall);
            Check(cam.position.z > -0.95f, "Upper corridor camera clipped wall while zoomed out: z=" + cam.position.z);
            yield return FaceCameraYaw(90f, "upper corridor open");
            float upperTarget = Mathf.Min(tpc.maxDistance, tpc.minDistance + 6f * tpc.zoomStep);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - upperTarget) < 0.07f, 5f, "upper corridor zoom to max");
            float upperOpen = ZoomDistance();
            Check(Mathf.Abs(upperOpen - upperTarget) < 0.1f, "Zoom in upper corridor did not extend to requested distance: " + upperOpen + " expected=" + upperTarget);
            Check(cam.position.y > 4.5f && cam.position.y < 6.9f, "Camera left upper corridor vertical bounds: y=" + cam.position.y);
            Note("zoomUpperCorridor|wallDist=" + upperWall.ToString("F2") + "|afterZoomOutAtWall=" + upperOut.ToString("F2") +
                 "|open=" + upperOpen.ToString("F2") + "|expected=" + upperTarget.ToString("F2") + "|cam=" + cam.position.ToString("F2"));

            // 14g. Staircase: zoom on the flight, wall collision against the east wall, rotation and clearance.
            yield return TeleportAndSettle(new Vector3(-0.92f, 2.12f, -3.0f), "staircase zoom test");
            Check(cc.isGrounded && player.position.y > 1.7f && player.position.y < 2.4f, "Player not standing on staircase ramp: " + player.position);
            float stairY = player.position.y;
            yield return FaceCameraYaw(90f, "stairs open hall side");
            yield return Wheel(10f);   // reset zoom to the closest setting
            yield return Wheel(-14f);  // then zoom all the way out to the maximum
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - tpc.maxDistance) < 0.08f, 5f, "stair zoom to max open side");
            float stairOpenMax = ZoomDistance();
            Check(stairOpenMax > tpc.maxDistance - 0.12f && stairOpenMax <= tpc.maxDistance + 0.08f, "Zoomed out distance on staircase unexpected: " + stairOpenMax);
            Check(cam.position.y > 1.5f && cam.position.y < 7.2f && cam.position.x < -0.12f && cam.position.x > -11.6f,
                "Stair camera out of hall bounds: " + cam.position);
            yield return FaceCameraYaw(270f, "stairs against east wall");
            yield return WaitGame(1.0f);
            float stairWallDist = ZoomDistance();
            Check(cam.position.x < 0.0f, "Stair camera clipped into east wing wall: x=" + cam.position.x);
            Check(stairWallDist > 0.4f && stairWallDist < 1.1f, "Stair wall collision distance unexpected: " + stairWallDist);
            float stairGapHoriz = new Vector2(cam.position.x - player.position.x, cam.position.z - player.position.z).magnitude;
            Check(stairGapHoriz > 0.35f && !IsInsideAlice(cam.position), "Stair camera clipped into Alice: gap=" + stairGapHoriz);
            yield return Wheel(10f);
            yield return WaitGame(1.0f);
            float stairAfterIn = ZoomDistance();
            Check(stairAfterIn >= 0.4f && stairAfterIn < 1.1f && cam.position.x < 0.0f,
                "Stair collision/zoom state invalid after zoom-in: dist=" + stairAfterIn + " x=" + cam.position.x);
            yield return FaceCameraYaw(90f, "stairs rotate back");
            yield return Wheel(-4f);
            float stairTarget = Mathf.Min(tpc.maxDistance, tpc.minDistance + 4f * tpc.zoomStep);
            yield return WaitUntil(() => Mathf.Abs(ZoomDistance() - stairTarget) < 0.07f, 4f, "stair zoom out after clearing wall");
            float stairFinal = ZoomDistance();
            Check(Mathf.Abs(stairFinal - stairTarget) < 0.1f, "Stair zoom did not extend after rotating away from wall: " + stairFinal + " expected=" + stairTarget);
            Note("zoomStairs|playerY=" + stairY.ToString("F2") + "|openMax=" + stairOpenMax.ToString("F2") + "|wallDist=" + stairWallDist.ToString("F2") +
                 "|afterIn=" + stairAfterIn.ToString("F2") + "|afterClear=" + stairFinal.ToString("F2") + "|expected=" + stairTarget.ToString("F2") + "|cam=" + cam.position.ToString("F2"));

            yield return WaitGame(0.2f);
        }
    }
}

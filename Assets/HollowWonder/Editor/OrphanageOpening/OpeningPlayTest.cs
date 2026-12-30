using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Play-mode test of Orphanage.unity through simulated keyboard and mouse. Run without -quit.
    /// HW_SUITE picks the part to run (alice, interact, rooms); HW_OUT receives images.
    /// </summary>
    [InitializeOnLoad]
    public static partial class OpeningPlayTest
    {
        const string Key = "HW_OpeningPlayTest_Active";
        static int failures; static bool started; static string outDir;
        static PlayerController pc; static CharacterController cc; static ThirdPersonCamera tpc; static Animator an; static Camera cam, side;
        static Transform P => pc.transform;

        static OpeningPlayTest()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || (t == LogType.Error && !m.StartsWith("OPT_"))) { failures++; Console.WriteLine("OPT_FAIL|console " + t + ": " + m); } };
        }

        public static void Run()
        {
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene(OpeningBuilder.ScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || started) return;
            started = true;
            outDir = Environment.GetEnvironmentVariable("HW_OUT");
            Time.captureDeltaTime = 1f / 60f;
            var host = new GameObject("TestHost").AddComponent<OrphanagePlayProbe>();
            OrphanagePlayProbe.TestKeyboard = InputSystem.AddDevice<Keyboard>("OPT_Keyboard");
            OrphanagePlayProbe.TestMouse = InputSystem.AddDevice<Mouse>("OPT_Mouse");
            OrphanagePlayProbe.TestKeyboard.MakeCurrent(); OrphanagePlayProbe.TestMouse.MakeCurrent();
            host.StartCoroutine(Guard(Main()));
        }

        static IEnumerator Guard(IEnumerator body)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(body);
            while (stack.Count > 0)
            {
                bool more = false;
                try { more = stack.Peek().MoveNext(); } catch (Exception e) { Check(false, "test exception " + e); stack.Clear(); break; }
                if (!more) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator n) stack.Push(n); else yield return stack.Peek().Current;
            }
            Debug.Log("OPT_RESULT|" + (failures == 0 ? "PASS" : "FAIL") + "|failures=" + failures);
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static void Check(bool ok, string what) { if (!ok) failures++; Debug.Log((ok ? "OPT_PASS|" : "OPT_FAIL|") + what); }
        static void Note(string s) => Debug.Log("OPT_NOTE|" + s);
        static IEnumerator Wait(float s) { float t = Time.time + s; while (Time.time < t) yield return null; }
        static void Keys(bool w = false, bool a = false, bool s = false, bool d = false, bool shift = false, bool space = false, bool e = false)
        {
            OrphanagePlayProbe.KeyW = w; OrphanagePlayProbe.KeyA = a; OrphanagePlayProbe.KeyS = s; OrphanagePlayProbe.KeyD = d;
            OrphanagePlayProbe.KeyShift = shift; OrphanagePlayProbe.KeySpace = space; OrphanagePlayProbe.KeyE = e;
        }
        static void Warp(Vector3 p, float yaw)
        {
            Keys(); cc.enabled = false; P.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); cc.enabled = true; Physics.SyncTransforms();
        }

        /// <summary>Turns the real camera with mouse movement until it looks along the given yaw.</summary>
        static IEnumerator Look(float yaw)
        {
            for (int i = 0; i < 6; i++)
            {
                float d = Mathf.DeltaAngle(cam.transform.eulerAngles.y, yaw);
                if (Mathf.Abs(d) < 0.5f) break;
                OrphanagePlayProbe.PendingMouseDelta = new Vector2(d / tpc.mouseSensitivity, 0);
                yield return null; yield return null;
            }
        }

        static IEnumerator WalkTo(Vector3 t, bool run = false, float timeout = 14)
        {
            float end = Time.time + timeout, stuck = Time.time; Vector3 last = P.position;
            while (true)
            {
                Vector3 f = t - P.position; f.y = 0;
                if (f.magnitude < 0.18f) break;
                yield return Look(Quaternion.LookRotation(f).eulerAngles.y);
                Keys(w: true, shift: run);
                yield return null;
                if ((P.position - last).magnitude > 0.15f) { last = P.position; stuck = Time.time; }
                if (Time.time > end || Time.time - stuck > 1.2f) { Check(false, "walk to " + t.ToString("F1") + " blocked at " + P.position.ToString("F2")); break; }
            }
            Keys(); yield return Wait(0.35f);
        }

        static void Save(Texture2D t, string n) => File.WriteAllBytes(Path.Combine(outDir, n + ".png"), t.EncodeToPNG());

        static IEnumerator Main()
        {
            pc = UnityEngine.Object.FindObjectOfType<PlayerController>(); cc = pc.GetComponent<CharacterController>();
            tpc = UnityEngine.Object.FindObjectOfType<ThirdPersonCamera>(); cam = tpc.GetComponent<Camera>(); an = pc.animator;
            Check(tpc.lockCursor, "camera captures the mouse in the scene");
            tpc.lockCursor = false; // batch mode has no window to lock the cursor to; this uses the camera's own unlocked path
            side = new GameObject("side").AddComponent<Camera>(); side.CopyFrom(cam); side.enabled = false; side.fieldOfView = 40;
            yield return Wait(0.6f);
            string suite = Environment.GetEnvironmentVariable("HW_SUITE") ?? "alice";
            Note("suite " + suite);
            if (suite == "alice") yield return Alice();
            else yield return Other(suite);
        }

        static IEnumerator None() { yield break; }
        static IEnumerator Other(string s) { IEnumerator r = null; OtherSuite(s, ref r); return r ?? None(); }
        static partial void OtherSuite(string s, ref IEnumerator r);

        static string Clips()
        {
            string s = ""; foreach (var c in an.GetCurrentAnimatorClipInfo(0)) s += c.clip.name + ":" + c.weight.ToString("F2") + " "; return s;
        }

        class Track { public Vector3 chestMin = Vector3.one * 9, chestMax = -Vector3.one * 9, footMin = Vector3.one * 9, footMax = -Vector3.one * 9; public float minFoot = 9, maxLow = -9, slide, slideMax; public int n, planted; public float faceErr; public List<float> hipSpeed = new List<float>(); }

        /// <summary>Follows one action for a while, measuring the feet and filming her from the side.</summary>
        static IEnumerator Film(string name, float seconds, int frames, Track k, Vector3 sideDir)
        {
            var strip = new Texture2D(170 * frames, 300, TextureFormat.RGB24, false);
            Transform[] foot = { an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
            Vector3[] prev = { foot[0].position, foot[1].position }; Vector3 pp = P.position;
            float start = Time.time; int shot = 0;
            while (Time.time - start < seconds)
            {
                yield return null;
                int low = foot[0].position.y < foot[1].position.y ? 0 : 1;
                float y = foot[low].position.y - P.position.y;
                Vector3 ch = an.GetBoneTransform(HumanBodyBones.LeftUpperArm).position - P.position, ft = foot[0].position - P.position;
                k.chestMin = Vector3.Min(k.chestMin, ch); k.chestMax = Vector3.Max(k.chestMax, ch); k.footMin = Vector3.Min(k.footMin, ft); k.footMax = Vector3.Max(k.footMax, ft);
                k.minFoot = Mathf.Min(k.minFoot, y); k.maxLow = Mathf.Max(k.maxLow, y);
                Vector3 v = (foot[low].position - prev[low]) / Time.deltaTime; v.y = 0;
                k.slide += v.magnitude; k.slideMax = Mathf.Max(k.slideMax, v.magnitude); k.n++;
                Vector3 mv = P.position - pp; mv.y = 0;
                if (mv.magnitude > 0.005f) k.faceErr = Vector3.Angle(mv, P.forward);
                prev[0] = foot[0].position; prev[1] = foot[1].position; pp = P.position;
                if (shot < frames && Time.time - start >= shot * seconds / frames)
                {
                    side.transform.position = P.position + Vector3.up * 0.95f + sideDir * 2.1f; side.transform.LookAt(P.position + Vector3.up * 0.9f);
                    side.fieldOfView = 52;
                    Texture2D t = OpeningShots.Shoot(side, 170, 300); strip.SetPixels(170 * shot, 0, 170, 300, t.GetPixels()); UnityEngine.Object.Destroy(t); shot++;
                }
            }
            strip.Apply(); Save(strip, name);
            Note($"{name}|clips={Clips()}|speed={pc.CurrentSpeed:F2}|param={an.GetFloat("Speed"):F2}|lowestToe min={k.minFoot:F3} max={k.maxLow:F3}|lower-foot slide avg={k.slide / k.n:F2} m/s|faceErr={k.faceErr:F1}");
        }
        static IEnumerator Alice()
        {
            Check(an.avatar != null && an.avatar.isValid && an.isHuman, "humanoid avatar valid: " + an.avatar.name);
            Check(!an.applyRootMotion, "root motion off");
            foreach (string p in new[] { "Speed", "Running", "Grounded", "Jump" }) Check(Array.Exists(an.parameters, q => q.name == p), "animator parameter " + p);
            var k = new Track(); Vector3 south = Vector3.back;

            Warp(new Vector3(3.0f, 0.02f, 7f), 90); yield return Wait(0.6f);
            Check(pc.IsGrounded, "grounded at rest, y=" + P.position.y.ToString("F3"));
            yield return Film("1_idle", 4.6f, 8, k, Vector3.right);
Vector3 sh = (k.chestMax - k.chestMin) * 1000, fo = (k.footMax - k.footMin) * 1000;
            Note("breathing: shoulder moves " + sh.ToString("F1") + " mm, foot moves " + fo.ToString("F1") + " mm");
            Check(sh.magnitude > 1.5f && sh.magnitude < 15, "breathing is visible but subtle"); Check(fo.magnitude < 1f, "feet stay still while she breathes");
            Check(pc.CurrentSpeed < 0.05f && an.GetFloat("Speed") < 0.02f, "idle when standing");

            Warp(new Vector3(5.25f, 0.02f, 3f), 0); yield return Look(0); yield return Wait(0.3f);
            Keys(w: true); yield return Wait(0.35f); k = new Track();
            yield return Film("2_walk", 3.74f, 11, k, Vector3.right);
            Check(Mathf.Abs(pc.CurrentSpeed - pc.walkSpeed) < 0.15f, "walk speed " + pc.walkSpeed); Check(Clips().Contains("Walk"), "walk clip plays"); Check(k.faceErr < 5, "faces travel while walking");
            Keys(); yield return Wait(0.5f); Check(an.GetFloat("Speed") < 0.05f, "returns to idle after walking");

            Warp(new Vector3(5.25f, 0.02f, 3f), 0); yield return Look(0); yield return Wait(0.3f);
            Keys(w: true, shift: true); yield return Wait(0.35f); k = new Track();
            yield return Film("3_run", 1.8f, 11, k, Vector3.right);
            Check(Mathf.Abs(pc.CurrentSpeed - pc.runSpeed) < 0.3f, "run speed " + pc.runSpeed); Check(Clips().Contains("Run"), "run clip plays"); Check(k.faceErr < 5, "faces travel while running");
            Keys(); yield return Wait(0.6f);

            Warp(new Vector3(3.5f, 0.02f, 7f), 90); yield return Wait(0.4f);
            Keys(space: true); k = new Track(); bool sawJump = false; float peak = 0;
            var film = Film("4_jump", 0.95f, 11, k, south); int f = 0;
            while (film.MoveNext()) { if (++f == 4) Keys(); peak = Mathf.Max(peak, P.position.y); sawJump |= an.GetCurrentAnimatorStateInfo(0).IsName("Jump") || an.GetNextAnimatorStateInfo(0).IsName("Jump"); yield return null; }
            Keys(); yield return Wait(0.5f);
            Check(sawJump, "jump state entered"); Check(peak > 0.8f, "jump height " + peak.ToString("F2")); Check(pc.IsGrounded && an.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"), "lands back in locomotion");

            foreach (var d in new[] { (0f, "W", 0f), (0f, "S", 180f), (0f, "A", -90f), (0f, "D", 90f) })
            {
                Warp(new Vector3(3.5f, 0.02f, 7f), 0); yield return Look(0); yield return Wait(0.2f);
                Keys(d.Item2 == "W", d.Item2 == "A", d.Item2 == "S", d.Item2 == "D"); yield return Wait(0.6f);
                Check(Mathf.Abs(Mathf.DeltaAngle(P.eulerAngles.y, d.Item3)) < 6, d.Item2 + " turns and moves her camera-relative, yaw " + P.eulerAngles.y.ToString("F0"));
                Keys(); yield return Wait(0.2f);
            }

            // Camera, in her bedroom.
            Warp(new Vector3(3.0f, 5.42f, 10f), 0); yield return Wait(0.6f);
            float y0 = cam.transform.eulerAngles.y; OrphanagePlayProbe.PendingMouseDelta = new Vector2(400, 0); yield return Wait(0.1f);
            Check(Mathf.Abs(Mathf.DeltaAngle(y0, cam.transform.eulerAngles.y) - 60) < 2, "mouse orbits the camera");
            OrphanagePlayProbe.PendingMouseDelta = new Vector2(0, -150); yield return Wait(0.1f); Note("pitch " + cam.transform.eulerAngles.x.ToString("F1"));
            OrphanagePlayProbe.PendingMouseDelta = new Vector2(0, 150); yield return Wait(0.1f);
            Warp(new Vector3(4.5f, 0.02f, 6f), 0); yield return Look(0); yield return Wait(0.5f);
            float d0 = Dist(); OrphanagePlayProbe.PendingScroll = -240; yield return Wait(0.8f); float d1 = Dist();
            Check(d1 > d0 + 0.7f, $"wheel zooms out {d0:F2} -> {d1:F2}"); OrphanagePlayProbe.PendingScroll = 240; yield return Wait(0.8f);
            Warp(new Vector3(5.8f, 5.42f, 10f), 0); bool clear = true;
            for (int yaw = 0; yaw < 360; yaw += 30)
            {
                yield return Look(yaw); yield return Wait(0.1f);
                Vector3 c = cam.transform.position; clear &= c.x > 0 && c.x < 6.4f && c.z > 3.65f && c.z < 14.8f && c.y > 5.4f && c.y < 8.7f;
            }
            Check(clear, "camera stays inside the bedroom through a full orbit near a wall");
            Warp(new Vector3(4.5f, 5.42f, 8.5f), 0); yield return Look(180); Keys(w: true, shift: true); yield return Wait(1.2f); Keys();
            Check(P.position.z > 6.75f, "wall stops her running, z=" + P.position.z.ToString("F2"));
        }
        static float Dist() => (cam.transform.position - (P.position + Vector3.up * tpc.heightOffset)).magnitude;
    }
}

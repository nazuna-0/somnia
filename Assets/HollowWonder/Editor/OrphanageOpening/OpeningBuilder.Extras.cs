using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HollowWonder.OrphanageOpening
{
    public static partial class OpeningBuilder
    {
        const string AnimDir = "Assets/HollowWonder/Animations/OrphanageOpening";
        const string BaseController = "Assets/HollowWonder/Orphanage/Animations/AC_AliceLondon.controller";

        static partial void Extras()
        {
            Teddy();
            PlayerController pc = Object.FindObjectOfType<PlayerController>();
            var pi = pc.gameObject.AddComponent<PlayerInteractor>();
            pi.playerCamera = Object.FindObjectOfType<ThirdPersonCamera>();
            pi.ui = InterfaceCanvas();

            foreach (InteractiveDoor d in Object.FindObjectsOfType<InteractiveDoor>())
            {
                var i = d.gameObject.AddComponent<DoorInteractable>(); i.range = 1.35f;
            }
            var exit = new GameObject("Interact_FrontDoor").AddComponent<SceneExitInteractable>();
            exit.transform.SetParent(hall, false); exit.transform.position = new Vector3(0.75f, 1.2f, 7.8f); exit.range = 1.3f;

            BakeMirror(pc.gameObject);
        }

        // ---------------------------------------------------------------- teddy
        static void Teddy()
        {
            var root = new GameObject("TeddyBear").transform;
            root.SetParent(bedroom, false);
            Vector3 at = new Vector3(4.56f, Upper, 13.72f);
            root.position = new Vector3(at.x, SurfaceHeight("iron_bed", at) - 0.006f, at.z);
            root.rotation = Quaternion.Euler(0, 142, 0);
            Transform mesh = OpeningTeddy.Make(root).transform;
            mesh.localScale = Vector3.one * 1.12f; mesh.localRotation = Quaternion.Euler(-5, 0, 0);
            var d = root.gameObject.AddComponent<DialogueInteractable>();
            d.lines = new[] { "I wonder if anyone has missed you as much as I have." };
            d.focusOffset = new Vector3(0, 0.22f, 0.02f); d.range = 1.35f;
            Lamp("Teddy_Glow", root.position + new Vector3(0.45f, 0.75f, -0.45f), new Color(1f, 0.86f, 0.70f), 0.5f, 1.5f, false);
        }

        /// <summary>Height of a prop's visible top surface below a point, measured on its real mesh.</summary>
        static float SurfaceHeight(string prop, Vector3 at)
        {
            float best = at.y;
            foreach (MeshFilter mf in bedroom.Find(prop).GetComponentsInChildren<MeshFilter>())
            {
                var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh;
                if (c.Raycast(new Ray(new Vector3(at.x, at.y + 2, at.z), Vector3.down), out RaycastHit h, 3)) best = Mathf.Max(best, h.point.y);
                Object.DestroyImmediate(c);
            }
            return best;
        }

        // ------------------------------------------------------------ furniture
        static void Stool(Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject("Stool_Upholstered").transform; root.SetParent(parent, false); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            Vector2[] seat = { P(0, .47f), P(.10f, .468f), P(.155f, .458f), P(.185f, .438f), P(.192f, .415f), P(.186f, .395f), P(0, .395f) };
            Vector2[] apron = { P(.0f, .40f), P(.176f, .40f), P(.180f, .392f), P(.172f, .384f), P(.172f, .345f), P(.177f, .338f), P(.170f, .330f), P(0, .330f) };
            Vector2[] leg = { P(.021f, .345f), P(.021f, .300f), P(.012f, .290f), P(.019f, .278f), P(.014f, .262f), P(.022f, .215f), P(.017f, .130f), P(.010f, .085f), P(.018f, .072f), P(.011f, .058f), P(.013f, .030f), P(.017f, .016f), P(.012f, 0f), P(0, 0f) };
            Lathe(root, "Seat", seat, Vector3.zero, Surface("OS_Velvet_Wine", null, null, Vector2.one, new Color(0.115f, 0.085f, 0.088f), 0.12f, 0.4f, 1, 1, 9f, 0));
            Lathe(root, "Apron", apron, Vector3.zero, mWood);
            for (int i = 0; i < 4; i++) { float a = (45 + 90 * i) * Mathf.Deg2Rad; Lathe(root, "Leg", leg, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.145f, mWood); }
            var c = root.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, .235f, 0); c.size = new Vector3(.36f, .47f, .36f);
        }

        static void Lathe(Transform parent, string name, Vector2[] profile, Vector3 at, Material m)
        {
            const int N = 24; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); float run = 0;
            for (int j = 0; j < profile.Length; j++)
            {
                if (j > 0) run += (profile[j] - profile[j - 1]).magnitude;
                for (int i = 0; i <= N; i++) { float a = 2 * Mathf.PI * i / N; v.Add(new Vector3(Mathf.Cos(a) * profile[j].x, profile[j].y, Mathf.Sin(a) * profile[j].x)); uv.Add(new Vector2(run, a * 0.1f)); }
            }
            for (int j = 0; j < profile.Length - 1; j++) for (int i = 0; i < N; i++) { int k = j * (N + 1) + i; t.AddRange(new[] { k, k + 1, k + N + 1, k + 1, k + N + 2, k + N + 1 }); }
            var mesh = new Mesh { name = "Lathe_" + name }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(Enumerable.Repeat(Color.white, v.Count).ToList()); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); OpeningRoom.SaveMesh(mesh);
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Fills a bookcase: finds its boards by measuring the mesh, then stands books along each.</summary>
        static void Books(Transform shelf, float halfWidth, float depth)
        {
            var cols = shelf.GetComponentsInChildren<MeshFilter>().Select(f => { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c; }).ToList();
            var boards = new List<float>(); Vector3 f0 = shelf.position + shelf.forward * depth;
            for (float y = f0.y + 2.2f; y > f0.y + 0.05f; y -= 0.02f)
                foreach (MeshCollider c in cols)
                    if (c.Raycast(new Ray(new Vector3(f0.x, y, f0.z), Vector3.down), out RaycastHit h, 0.021f) && h.normal.y > 0.8f && !boards.Any(b => Mathf.Abs(b - h.point.y) < 0.08f)) boards.Add(h.point.y);
            foreach (MeshCollider c in cols) Object.DestroyImmediate(c);
            boards.Sort(); Debug.Log("BOOKS|boards " + string.Join(" ", boards.Select(b => b.ToString("F2"))));
            var rnd = new System.Random(11); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int k = 0; k < boards.Count; k++)
            {
                float room = (k + 1 < boards.Count ? boards[k + 1] : boards[k] + 0.4f) - boards[k] - 0.06f;
                if (room < 0.12f) continue;
                float x = -halfWidth + 0.03f, end = halfWidth * (k == 1 ? 0.35f : k == 2 ? 0.8f : 0.6f);
                while (x < end)
                {
                    string path = Z + "book_" + (1 + rnd.Next(9)) + ".prefab"; float s = R(0.52f, 0.68f);
                    Transform b = Place(path, shelf.parent, Vector3.zero, 0, Vector3.one, false);
                    Bounds bb = OpeningArt.BoundsOf(b.gameObject); Vector3 z = bb.size;
                    // Turn the thinnest side along the shelf and the longest side up.
                    Quaternion q = z.y <= z.x && z.y <= z.z ? Quaternion.Euler(0, 0, 90) : z.z <= z.x ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
                    if (Mathf.Max(z.x, z.y, z.z) * s > room) s = room / Mathf.Max(z.x, z.y, z.z);
                    b.localScale = Vector3.one * s; b.rotation = shelf.rotation * q;
                    bb = OpeningArt.BoundsOf(b.gameObject);
                    float th = Mathf.Abs(Vector3.Dot(bb.size, new Vector3(Mathf.Abs(shelf.right.x), 0, Mathf.Abs(shelf.right.z))));
                    if (th > 0.25f || x + th > halfWidth) { Object.DestroyImmediate(b.gameObject); x += 0.02f; continue; }
                    Vector3 want = shelf.position + shelf.right * (x + th / 2) + shelf.forward * (depth + R(-0.02f, 0.015f)); want.y = boards[k] + bb.extents.y;
                    b.position += want - bb.center; x += th + R(0.001f, 0.006f) + (rnd.Next(8) == 0 ? 0.05f : 0);
                }
            }
        }

        // -------------------------------------------------------------- mirror
        /// <summary>Renders what the glass would show to someone at the dressing table, then ages it. A still picture, not a live reflection.</summary>
        static void BakeMirror(GameObject hide)
        {
            Transform glass = mirrorRoot.Find("Glass"); const float w = 0.62f, h = 0.92f, back = 1.7f; const int W = 512, H = 760;
            hide.SetActive(false); mirrorRoot.gameObject.SetActive(false);
            var cam = new GameObject("bake").AddComponent<Camera>(); cam.CopyFrom(Camera.main ? Camera.main : cam);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.transform.position = glass.position - mirrorRoot.forward * back + Vector3.up * 0.1f; cam.transform.rotation = mirrorRoot.rotation;
            float n = back + 0.03f, k = n / back; cam.nearClipPlane = n; cam.farClipPlane = 30;
            cam.projectionMatrix = Matrix4x4.Frustum(-w / 2 * k, w / 2 * k, (-h / 2 - 0.1f) * k, (h / 2 - 0.1f) * k, n, 30);
            Texture2D t = OpeningShots.Shoot(cam, W, H);
            Object.DestroyImmediate(cam.gameObject); hide.SetActive(true); mirrorRoot.gameObject.SetActive(true);
            Color[] c = t.GetPixels();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H, e = Mathf.Min(Mathf.Min(u, 1 - u) * w, Mathf.Min(v, 1 - v) * h);
                    float blot = Mathf.PerlinNoise(u * 9 + 2, v * 13 + 5) * 0.6f + Mathf.PerlinNoise(u * 31, v * 45) * 0.4f, fine = Mathf.PerlinNoise(u * 120, v * 170);
                    float loss = Mathf.Clamp01((blot + fine * 0.18f - 0.42f - e * 4.2f) * 4f);
                    float mist = 0.03f + 0.05f * Mathf.PerlinNoise(u * 4 + 9, v * 5);
                    Color s = Color.Lerp(c[y * W + x], new Color(0.45f, 0.43f, 0.38f), mist) * new Color(0.86f, 0.88f, 0.82f);
                    c[y * W + x] = Color.Lerp(s, new Color(0.055f, 0.042f, 0.032f) * (0.6f + fine), loss * 0.92f);
                }
            t.SetPixels(c); t.Apply();
            string path = OpeningArt.TexDir + "/T_MirrorReflection.png"; File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
            mMirror.color = new Color(0.012f, 0.012f, 0.012f); mMirror.SetFloat("_Glossiness", 0.8f); mMirror.SetFloat("_Metallic", 0);
            mMirror.SetFloat("_SpecularHighlights", 0); mMirror.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mMirror.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path)); OpeningArt.MakeEmissive(mMirror, Color.white);
            Mesh m = glass.GetComponent<MeshFilter>().sharedMesh; m.uv = m.vertices.Select(p => new Vector2(p.x / w + 0.5f, p.y / h + 0.5f)).ToArray();
        }

        // ----------------------------------------------------------- breathing
        /// <summary>
        /// A slow breath laid over the existing idle pose, in a new clip, swapped in through an override asset.
        /// AC_AliceLondon and Alice_Idle_Pose are only read. Assign AC_AliceLondon back to undo it.
        /// </summary>
        static RuntimeAnimatorController AnimatorFor()
        {
            var ctrl = OpeningArt.Load<RuntimeAnimatorController>(BaseController);
            if (System.Environment.GetEnvironmentVariable("HW_NO_BREATH") == "1") return ctrl;
            AnimationClip idle = ctrl.animationClips.First(x => x.name == "Alice_Idle_Pose");
            OpeningArt.EnsureFolder(AnimDir);
            const float len = 4.4f;
            string cp = AnimDir + "/Alice_Idle_Breathing.anim", op = AnimDir + "/AOC_AliceLondon_Breathing.overrideController";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, cp); }
            clip.ClearCurves(); clip.frameRate = 30;
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(idle))
            {
                float v = AnimationUtility.GetEditorCurve(idle, b).Evaluate(0);
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(new Keyframe(0, v, 0, 0), new Keyframe(len, v, 0, 0)));
            }
            BreathCurves(idle, clip, len);
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(idle); s.stopTime = len; s.loopTime = true;
            s.loopBlendOrientation = s.loopBlendPositionXZ = s.loopBlendPositionY = true; // bake into pose: root motion is off, so an unbaked shift would be discarded and slide her feet
            AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip);
            var o = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(op);
            if (o == null) { o = new AnimatorOverrideController(ctrl); AssetDatabase.CreateAsset(o, op); }
            o.runtimeAnimatorController = ctrl; o[idle] = clip; OpeningWalk.Assign(o); EditorUtility.SetDirty(o); AssetDatabase.SaveAssets();
            return o;
        }
        /// <summary>
        /// Poses the real skeleton (ribs open, collarbones lift, head and arms stay put, hips and legs untouched) and
        /// reads the result back as humanoid values. Editing muscle values directly would shift her centre of mass and slide her feet.
        /// </summary>
        static void BreathCurves(AnimationClip idle, AnimationClip clip, float len)
        {
            var go = Object.Instantiate(OpeningArt.Load<GameObject>("Assets/Scene 1/assets/Alice London/Alice.DAE"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animator an = go.GetComponent<Animator>(); idle.SampleAnimation(go, 0);
            Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
            Transform chest = B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine), upper = B(HumanBodyBones.UpperChest), neck = B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head);
            var bones = go.GetComponentsInChildren<Transform>(); var rest = bones.Select(t => t.localRotation).ToArray();
            var handler = new HumanPoseHandler(an.avatar, go.transform); HumanPose p0 = new HumanPose(), p = new HumanPose(); handler.GetHumanPose(ref p0);
            const int N = 22; var times = new float[N + 1]; var muscles = new float[N + 1][]; var pos = new Vector3[N + 1]; var rot = new Quaternion[N + 1];
            for (int i = 0; i <= N; i++)
            {
                for (int k = 0; k < bones.Length; k++) bones[k].localRotation = rest[k];
                float br = Breath(i / (float)N); Quaternion head = neck.rotation;
                chest.rotation = Quaternion.AngleAxis(-1.3f * br, Vector3.right) * chest.rotation;
                if (upper != null) upper.rotation = Quaternion.AngleAxis(-0.7f * br, Vector3.right) * upper.rotation;
                foreach (int s in new[] { -1, 1 })
                {
                    Transform clav = B(s < 0 ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder), arm = B(s < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                    if (clav == null) continue; Quaternion hang = arm.rotation;
                    clav.rotation = Quaternion.AngleAxis(s * 2.4f * br, Vector3.forward) * clav.rotation; arm.rotation = hang;
                }
                neck.rotation = head;
                handler.GetHumanPose(ref p); times[i] = len * i / N; muscles[i] = (float[])p.muscles.Clone(); pos[i] = p.bodyPosition; rot[i] = p.bodyRotation;
            }
            var bindings = AnimationUtility.GetCurveBindings(idle);
            void Put(string name, System.Func<int, float> f)
            {
                foreach (EditorCurveBinding b in bindings.Where(q => q.propertyName == name))
                {
                    var c = new AnimationCurve(Enumerable.Range(0, N + 1).Select(i => new Keyframe(times[i], f(i))).ToArray());
                    for (int i = 0; i <= N; i++) c.SmoothTangents(i, 0);
                    AnimationUtility.SetEditorCurve(clip, b, c);
                }
            }
            float Rest(string name) => AnimationUtility.GetEditorCurve(idle, bindings.First(q => q.propertyName == name)).Evaluate(0);
            for (int m = 0; m < HumanTrait.MuscleCount; m++)
            {
                int mm = m; if (Enumerable.Range(0, N + 1).All(i => Mathf.Abs(muscles[i][mm] - p0.muscles[mm]) < 1e-4f)) continue;
                string n = HumanTrait.MuscleName[m]; if (bindings.All(q => q.propertyName != n)) continue;
                float r = Rest(n); Put(n, i => r + muscles[i][mm] - p0.muscles[mm]);
            }
            Vector3 t0 = new Vector3(Rest("RootT.x"), Rest("RootT.y"), Rest("RootT.z")); Quaternion q0 = new Quaternion(Rest("RootQ.x"), Rest("RootQ.y"), Rest("RootQ.z"), Rest("RootQ.w"));
            var q1 = rot.Select(q => q * Quaternion.Inverse(p0.bodyRotation) * q0).ToArray();
            // Play the finished clip back and cancel whatever drift is left at the feet.
            var fix = new Vector3[N + 1]; Transform lf = B(HumanBodyBones.LeftFoot), rf = B(HumanBodyBones.RightFoot);
            void Root()
            {
                Put("RootT.x", i => t0.x + pos[i].x - p0.bodyPosition.x - fix[i].x); Put("RootT.y", i => t0.y + pos[i].y - p0.bodyPosition.y - fix[i].y); Put("RootT.z", i => t0.z + pos[i].z - p0.bodyPosition.z - fix[i].z);
            }
            Put("RootQ.x", i => q1[i].x); Put("RootQ.y", i => q1[i].y); Put("RootQ.z", i => q1[i].z); Put("RootQ.w", i => q1[i].w);
            Root();
            for (int pass = 0; pass < 3; pass++)
            {
                clip.SampleAnimation(go, 0); Vector3 at0 = (lf.position + rf.position) / 2; float worst = 0;
                for (int i = 0; i <= N; i++) { clip.SampleAnimation(go, times[i]); Vector3 d = (lf.position + rf.position) / 2 - at0; worst = Mathf.Max(worst, d.magnitude / an.humanScale); fix[i] += d / an.humanScale; }
                Debug.Log("BREATH|pass " + pass + "|foot drift " + (worst * 1000).ToString("F2") + " mm");
                Root();
            }
            Object.DestroyImmediate(go);
        }

        // In over 40 % of the cycle, out over 45 %, then a rest.
        static float Breath(float u) => u < 0.4f ? 0.5f - 0.5f * Mathf.Cos(Mathf.PI * u / 0.4f) : u < 0.85f ? 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (u - 0.4f) / 0.45f) : 0;
        // ------------------------------------------------------------------ UI
        static readonly Color Ivory = new Color(0.86f, 0.83f, 0.76f), Muted = new Color(0.64f, 0.62f, 0.57f);

        static RectTransform Rect(string n, Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.gameObject.layer = 5;
            r.SetParent(p, false); r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        static Image Pic(string n, Transform p, Vector2 a, Vector2 pos, Vector2 size, string file, int border = 0)
        {
            string path = OpeningArt.Root + "/UI/" + file + ".png"; OpeningArt.SetImport(path, TextureImporterType.Sprite, border);
            var i = Rect(n, p, a, new Vector2(.5f, .5f), pos, size).gameObject.AddComponent<Image>(); i.raycastTarget = false;
            i.sprite = OpeningArt.Load<Sprite>(path); if (border > 0) i.type = Image.Type.Sliced; return i;
        }
        static Text Words(string n, Transform p, Vector2 a, Vector2 pivot, Vector2 pos, Vector2 size, int px, Color c, TextAnchor al, string s, FontStyle st = FontStyle.Normal)
        {
            var t = Rect(n, p, a, pivot, pos, size).gameObject.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = px; t.color = c; t.alignment = al; t.text = s; t.fontStyle = st; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.1f;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(1.5f, -2f); return t;
        }
        static CanvasGroup Fade(Component c) { var g = c.gameObject.AddComponent<CanvasGroup>(); g.interactable = g.blocksRaycasts = false; return g; }

        static DialogueUI InterfaceCanvas()
        {
            var go = new GameObject("UI_Interaction", typeof(Canvas), typeof(CanvasScaler)) { layer = 5 };
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; go.GetComponent<Canvas>().sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var ui = go.AddComponent<DialogueUI>(); Vector2 mid = new Vector2(.5f, .5f), low = new Vector2(.5f, 0);

            Image shade = Pic("Prompt", go.transform, low, new Vector2(0, 130), new Vector2(470, 110), "UI_PromptShade");
            ui.promptGroup = Fade(shade);
            Pic("Icon_MagnifyingGlass", shade.transform, mid, new Vector2(-128, 0), new Vector2(58, 58), "UI_MagnifyingGlass");
            Image key = Pic("Key", shade.transform, mid, new Vector2(-62, 0), new Vector2(52, 52), "UI_KeyCap");
            Words("E", key.transform, mid, mid, Vector2.zero, new Vector2(52, 52), 30, Ivory, TextAnchor.MiddleCenter, "E");
            ui.promptText = Words("Label", shade.transform, mid, new Vector2(0, .5f), new Vector2(-20, 0), new Vector2(230, 60), 30, Ivory, TextAnchor.MiddleLeft, "Interact");

            // Plain dark panel; one faded hairline is its only ornament.
            Image panel = Rect("DialoguePanel", go.transform, low, mid, new Vector2(0, 130), new Vector2(860, 132)).gameObject.AddComponent<Image>();
            panel.color = new Color(0.030f, 0.032f, 0.035f, 0.80f); panel.raycastTarget = false;
            ui.panelGroup = Fade(panel); ui.panelGroup.alpha = 0; ui.promptGroup.alpha = 0;
            Image hair = Pic("Hairline", panel.transform, new Vector2(.5f, 1), new Vector2(0, -1), new Vector2(780, 3), "UI_Hairline"); hair.color = new Color(0.72f, 0.70f, 0.64f, 0.55f);
            ui.lineText = Words("Line", panel.transform, mid, mid, new Vector2(0, 8), new Vector2(780, 90), 32, Ivory, TextAnchor.MiddleCenter, "");
            ui.lineGroup = Fade(ui.lineText);
            RectTransform hint = Rect("Hint", panel.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 12), new Vector2(104, 26));
            ui.hintGroup = Fade(hint);
            Words("E", hint, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(20, 26), 20, Ivory, TextAnchor.MiddleCenter, "E", FontStyle.Bold);
            ui.hintText = Words("Label", hint, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(26, 0), new Vector2(80, 26), 20, Muted, TextAnchor.MiddleLeft, "Close");
            return ui;
        }
    }
}

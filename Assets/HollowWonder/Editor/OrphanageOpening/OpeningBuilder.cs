using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Builds Assets/Scenes/Orphanage.unity and nothing else. Each area is its own root object and
    /// every unfinished doorway carries a Connector_* marker for later rooms.
    /// </summary>
    public static partial class OpeningBuilder
    {
        public const string ScenePath = "Assets/Scenes/Orphanage.unity";
        const string A = "Assets/Abandoned_Asylum/Prefabs/", Z = "Assets/Scene 1/assets/ZNS3D/Prefabs/", X = "Assets/Scene 1/assets/mixed/";
        const string WP = "Assets/VintageVictorianWallpapersFree/Textures/", HW = "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/";

        static Transform bedroom, hall, lights;
        static Material mWood, mWoodHall, mPane, mDoor, mFrame, mIron, mWindowFrame, mDarkVoid;

        [MenuItem("Hollow Wonder/Orphanage Opening/Rebuild Orphanage Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorUtility.DisplayDialog("Rebuild Orphanage", "This regenerates Assets/Scenes/Orphanage.unity. Hand edits made in that scene will be lost.", "Rebuild", "Cancel")) Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            OpeningRoom.ResetMeshes();
            Materials();
            lights = Group("Lighting");
            Shell();
            Furnish();
            Lighting();
            foreach (Transform t in new[] { ground, upstairs }) Weather(t);
            PlayerAndCamera();
            Extras();
            EditorSceneManager.SaveScene(scene, ScenePath);
            // Rooms behind closed walls are not drawn. Glass must not hide what is behind it, and small clutter casts no shadow.
            foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
            {
                if (r.name == "Glass" || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || r.name == "Overcast_Pane") GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) & ~StaticEditorFlags.OccluderStatic);
                if (r.bounds.size.magnitude < 0.6f && r.gameObject.isStatic) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            StaticOcclusionCulling.smallestOccluder = 0.6f; StaticOcclusionCulling.smallestHole = 0.1f; StaticOcclusionCulling.backfaceThreshold = 100;
            Debug.Log("OCCLUSION|" + StaticOcclusionCulling.Compute() + "|" + StaticOcclusionCulling.umbraDataSize + " bytes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("OPENING_BUILT|" + ScenePath);
        }

        static Transform Group(string n) => new GameObject(n).transform;

        static Material Surface(string name, string tex, string normal, Vector2 tiling, Color tint, float gloss, float grime, float bump = 1f, float sat = 1f, float ceil = 3.1f, float edge = 0.5f)
        {
            Material m = OpeningArt.Mat(name, tint, gloss, 0, tex == null ? null : OpeningArt.Load<Texture2D>(tex), normal == null ? null : OpeningArt.Load<Texture2D>(normal), bump, tiling);
            m.shader = OpeningArt.Load<Shader>(OpeningArt.Root + "/Shaders/OpeningSurface.shader");
            m.SetTextureScale("_MainTex", tiling);
            m.SetFloat("_Grime", grime); m.SetFloat("_CeilY", ceil); m.SetFloat("_EdgeGrime", edge); m.SetFloat("_Saturation", sat); m.SetFloat("_Glossiness", gloss);
            m.SetColor("_GrimeColor", new Color(0.125f, 0.125f, 0.12f)); m.SetFloat("_Stain", 0); m.SetFloat("_Peel", 0); m.SetFloat("_PathWear", 0);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Neglect: water streaks, patches of bare plaster or chipped paint, and a walked-in route on floors.</summary>
        static Material Aged(Material m, float stain, float peel, float peelScale, Color bare, float path = 0)
        {
            m.SetFloat("_Stain", stain); m.SetFloat("_Peel", peel); m.SetFloat("_PeelScale", peelScale); m.SetColor("_PeelColor", bare);
            m.SetFloat("_PathX", 1.55f); m.SetFloat("_PathWear", path); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>
        /// Drains the warmth out of placed props. Every prop material is swapped for a greyed copy owned by this scene;
        /// the pack's own material is only read. Room surfaces, window panes and glass are handled elsewhere.
        /// </summary>
        static void Weather(Transform root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                Material[] ms = r.sharedMaterials; bool rug = r.transform.parent != null && r.GetComponentsInParent<Transform>().Any(t => t.name.StartsWith("carpet"));
                for (int i = 0; i < ms.Length; i++) ms[i] = Greyed(ms[i], rug);
                r.sharedMaterials = ms;
            }
        }

        static Material Greyed(Material src, bool rug)
        {
            if (src == null || src.shader.name != "Standard" && src.shader.name != "Standard (Specular setup)" && !src.shader.name.StartsWith("Autodesk")) return src;
            if (src == mPane || src == mDarkVoid || src == mMirror || src.name.StartsWith("OG_") || src.GetFloat("_Mode") > 0.5f) return src;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));
            string name = "OG_" + (rug ? "Rug_" : "") + src.name.Replace(' ', '_').Replace('#', 'n') + "_" + (guid.Length > 4 ? guid.Substring(0, 4) : "0");
            Color c = src.color; Texture tex = src.mainTexture, bump = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
            if (src.IsKeywordEnabled("_EMISSION") && src.GetColor("_EmissionColor").maxColorComponent > 0.05f)
            {
                // Candles: the flame map keeps glowing, paler and weaker.
                Material f = OpeningArt.Mat(name, c * new Color(0.55f, 0.55f, 0.56f), 0.3f, 0.3f, tex, bump);
                f.SetTexture("_EmissionMap", src.GetTexture("_EmissionMap")); OpeningArt.MakeEmissive(f, new Color(0.80f, 0.78f, 0.82f)); return f;
            }
            float metal = src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0; float grey = c.grayscale;
            if (tex == null) { Color g = Color.Lerp(new Color(grey, grey, grey), c, 0.35f) * 0.85f; g.a = 1; return OpeningArt.Mat(name, g, src.GetFloat("_Glossiness") * 0.8f, metal * 0.8f, null, bump); }
            bool door = src.name.Contains("MainDoor"), dark = src.name.Contains("Cupboard") || src.name.Contains("Table_Bed");
            Color tint = c * (door ? 0.80f : dark ? 1.05f : rug ? 0.78f : src.name.Contains("Door") ? 1.15f : 0.88f); tint.a = 1;
            Material m = OpeningArt.Mat(name, tint, 0.18f, 0, tex, bump, 1, src.mainTextureScale);
            m.shader = OpeningArt.Load<Shader>(OpeningArt.Root + "/Shaders/OpeningSurface.shader");
            m.SetTextureScale("_MainTex", src.mainTextureScale); m.SetFloat("_Glossiness", 0.18f);
            m.SetFloat("_Saturation", rug ? 0.55f : door ? 0.32f : 0.36f); m.SetFloat("_Grime", rug ? 0.35f : 0.45f); m.SetFloat("_GrimeScale", 1.6f); m.SetFloat("_EdgeGrime", 0);
            m.SetColor("_GrimeColor", new Color(0.125f, 0.125f, 0.12f)); EditorUtility.SetDirty(m); return m;
        }

        static void Materials()
        {
            const string wood = "Assets/Scene 1/textures/wooden-gray-texture.jpg";
            mWood = Surface("OS_Wood_Bedroom", wood, null, new Vector2(0.9f, 0.45f), new Color(0.205f, 0.168f, 0.136f), 0.26f, 0.5f, 1, 0.85f);
            mWoodHall = Surface("OS_Wood_Hall", wood, null, new Vector2(0.9f, 0.45f), new Color(0.195f, 0.162f, 0.133f), 0.28f, 0.5f, 1, 0.85f, 3.5f);
            mPane = OpeningArt.Mat("OP_Window_Overcast", Color.black, 0f);
            Texture2D sky = OvercastTexture();
            mPane.SetTexture("_EmissionMap", sky);
            OpeningArt.MakeEmissive(mPane, new Color(0.74f, 0.79f, 0.83f) * 0.95f);
            string d = X + "door-wooden-old-9mb/textures/Door_-Wooden_-Old_-_8MB_";
            mDoor = OpeningArt.Mat("OP_Door_Old", new Color(0.62f, 0.52f, 0.45f), 0.28f, 0, OpeningArt.Load<Texture2D>(d + "door_BaseColor.png"), OpeningArt.Load<Texture2D>(d + "door_Normal.png"));
            mFrame = OpeningArt.Mat("OP_Door_Old_Frame", new Color(0.62f, 0.52f, 0.45f), 0.28f, 0, OpeningArt.Load<Texture2D>(d + "f_BaseColor.png"), OpeningArt.Load<Texture2D>(d + "f_Normal.png"));
            mIron = OpeningArt.Mat("OP_Iron_Black", new Color(0.075f, 0.07f, 0.07f), 0.45f, 0.6f);
            const string w = "Assets/Scene 1/assets/ASSET/textures/sm_churchWindowFrame_churchWindowFrame_";
            mWindowFrame = OpeningArt.Mat("OP_WindowFrame", new Color(0.42f, 0.36f, 0.30f), 0.2f, 0, OpeningArt.Load<Texture2D>(w + "Bas.png"));
            mDarkVoid = OpeningArt.Mat("OP_DarkVoid", new Color(0.02f, 0.02f, 0.025f), 0);
        }

        static Texture2D OvercastTexture()
        {
            OpeningArt.EnsureFolder(OpeningArt.TexDir);
            string path = OpeningArt.TexDir + "/T_Overcast.png";
            var t = new Texture2D(128, 256, TextureFormat.RGB24, false);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 128; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.02f + 3, y * 0.03f) * 0.6f + Mathf.PerlinNoise(x * 0.06f, y * 0.09f + 9) * 0.3f;
                    float v = Mathf.Lerp(0.42f, 0.95f, Mathf.SmoothStep(0, 1, y / 200f)) * (0.75f + 0.4f * n);
                    t.SetPixel(x, y, new Color(v * 0.94f, v * 0.98f, v));
                }
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Vector2 P(float x, float z) => new Vector2(x, z);

        static void Mask(Transform root, Vector3 c, Vector3 size) =>
            OpeningRoom.MakeBox(root, "LightMask", c, size, mDarkVoid).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

        static void Door(Transform parent, string name, Vector3 pos, float yaw, float angle, bool isStatic, bool interactive)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false); root.position = pos; root.rotation = Quaternion.Euler(0, yaw, 0);
            var src = (GameObject)PrefabUtility.InstantiatePrefab(OpeningArt.Load<GameObject>(X + "door-wooden-old-9mb/source/Door_-Wooden_-Old_-_8MB.fbx"));
            PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            src.transform.localScale *= 0.01f;
            src.transform.position = new Vector3(-0.024f, 0, 0);
            var hinge = new GameObject("Hinge").transform;
            hinge.position = new Vector3(-0.508f, 0, 0);
            foreach (Renderer r in src.GetComponentsInChildren<Renderer>())
            {
                bool frame = r.name == "F", leaf = r.name == "door" || r.name == "handel";
                if (!frame && !leaf) continue;
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = r.name == "handel" ? OpeningArt.Mat("OP_Brass_Dull", new Color(0.34f, 0.25f, 0.13f), 0.5f, 0.75f) : frame ? mFrame : mDoor;
                r.sharedMaterials = ms;
                r.transform.SetParent(frame ? root : hinge, true);
                if (frame) { Vector3 p = r.transform.position, s = r.transform.lossyScale; Quaternion q = r.transform.rotation; r.transform.localPosition = p; r.transform.localRotation = q; r.transform.localScale = s; }
            }
            Object.DestroyImmediate(src);
            hinge.SetParent(root, false);
            var col = new GameObject("LeafCollider").transform;
            col.SetParent(hinge, false); col.localPosition = new Vector3(0.508f, 1.17f, 0);
            col.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.014f, 2.3f, 0.06f);
            foreach (int s in new[] { -1, 1 })
            {
                var post = new GameObject("PostCollider"); post.transform.SetParent(root, false);
                post.transform.localPosition = new Vector3(s * 0.572f, 1.2f, 0);
                post.AddComponent<BoxCollider>().size = new Vector3(0.12f, 2.4f, 0.3f);
            }
            if (interactive)
            {
                // InteractiveDoor reads the hinge's local rotation as its world one, so the hinge must sit under an unrotated parent.
                hinge.SetParent(parent, true); hinge.name = name + "_Leaf";
                var d = hinge.gameObject.AddComponent<InteractiveDoor>();
                d.openAngle = angle; d.doorName = name;
            }
            else hinge.localRotation = Quaternion.Euler(0, angle, 0);
        }

        /// <summary>
        /// Places a prop by its measured bounds: pos is the centre of its underside (or, with back = true, the
        /// underside of its rear face, for things standing against a wall). Yaw is the direction its front faces;
        /// pre turns the source model so its front is +Z. One box collider replaces the prop's own.
        /// </summary>
        static Transform Place(string path, Transform parent, Vector3 pos, float yaw, Vector3 scale, bool collider = true, float pre = 0, bool back = false, Material all = null)
        {
            var asset = OpeningArt.Load<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            var holder = new GameObject(asset.name).transform;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0, pre, 0) * go.transform.rotation;
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (Light l in go.GetComponentsInChildren<Light>()) Object.DestroyImmediate(l);
            OpeningArt.FixMaterials(go);
            if (all != null) foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = all; r.sharedMaterials = ms; }
            Bounds b = OpeningArt.BoundsOf(go);
            go.transform.position = new Vector3(-b.center.x, -b.min.y, back ? -b.min.z : -b.center.z);
            go.transform.SetParent(holder, true);
            if (collider)
            {
                var c = holder.gameObject.AddComponent<BoxCollider>();
                c.size = b.size; c.center = new Vector3(0, b.size.y / 2, back ? b.size.z / 2 : 0);
            }
            holder.localScale = scale;
            holder.SetParent(parent, false);
            holder.position = pos; holder.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (Transform t in holder.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return holder;
        }
        static Transform Place(string path, Transform parent, float x, float y, float z, float yaw, float scale = 1, bool collider = true, float pre = 0, bool back = false) =>
            Place(path, parent, new Vector3(x, y, z), yaw, Vector3.one * scale, collider, pre, back);

        static Light Lamp(string name, Vector3 p, Color c, float intensity, float range, bool shadows, bool important = true)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(lights, false); l.transform.position = p;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowBias = 0.04f; l.shadowNormalBias = 0.3f; l.shadowStrength = 0.9f;
            l.renderMode = important ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            return l;
        }

        static void WindowLight(string name, Vector3 from, Vector3 at, float intensity, float range, float angle, bool shadows = true)
        {
            Light l = Lamp(name, from, new Color(0.84f, 0.90f, 0.94f), intensity, range, shadows);
            l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.6f; l.shadowBias = 0.012f; l.shadowNormalBias = 0.05f; l.shadowStrength = 1f; // nothing passes the walls
            l.transform.LookAt(at);
        }

        static readonly Color Flame = new Color(1f, 0.79f, 0.56f);

        static void PlayerAndCamera()
        {
            // Values copied from the playable Player in Scene1_Orphanage.unity; only spawn, facing, camera distance and indoor pace differ (there: walk 2.1, run 5).
            var player = new GameObject("Player") { tag = "Player" };
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.65f; cc.radius = 0.29f; cc.center = new Vector3(0, 0.825f, 0);
            cc.slopeLimit = 46; cc.stepOffset = 0.32f; cc.skinWidth = 0.04f; cc.minMoveDistance = 0;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(OpeningArt.Load<GameObject>("Assets/Scene 1/assets/Alice London/Alice.DAE"), player.transform);
            visual.name = "AliceVisual";
            visual.transform.localPosition = new Vector3(0, 0.0014178402f, 0);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.009864598f;
            Animator an = visual.GetComponent<Animator>();
            an.runtimeAnimatorController = AnimatorFor();
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var pc = player.AddComponent<PlayerController>();
            pc.speed = 5; pc.turnSpeed = 12; pc.jumpHeight = 1.1f; pc.gravity = -20; pc.walkByDefault = true; pc.walkSpeed = 1.45f; pc.runSpeed = 3.45f; // indoor pace; walk stays 42 % of run, as the controller's blend expects
            pc.coyoteTime = 0.1f; pc.jumpBufferTime = 0.12f; pc.groundedStickVelocity = -3; pc.animator = an;
            player.transform.SetPositionAndRotation(new Vector3(4.6f, Upper, 9.0f), Quaternion.Euler(0, -40, 0));

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60; cam.nearClipPlane = 0.08f; cam.farClipPlane = 150; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.028f, 0.035f);
            camGo.AddComponent<AudioListener>();
            var t = camGo.AddComponent<ThirdPersonCamera>();
            t.target = player.transform; t.heightOffset = 1.45f; t.mouseSensitivity = 0.15f; t.minPitch = -30; t.maxPitch = 70; t.startPitch = 12;
            t.maxDistance = 6; t.zoomStep = 0.5f; t.zoomSmoothSpeed = 10; t.followSmooth = 14; t.collisionRadius = 0.25f; t.lockCursor = true;
            t.distance = 2.4f; t.minDistance = 1.3f; // room-sized framing
            Quaternion q = Quaternion.Euler(12, -40, 0);
            camGo.transform.SetPositionAndRotation(player.transform.position + Vector3.up * 1.45f - q * Vector3.forward * 1.6f, q);
        }

        static partial void Extras();
    }
}

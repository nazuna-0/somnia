using System.Linq;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    public static partial class OpeningBuilder
    {
        static void Recolor(Transform t, System.Func<string, Material> pick)
        {
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = pick(r.name + "|" + (ms[i] ? ms[i].name : "")) ?? ms[i]; r.sharedMaterials = ms; }
        }

        static Material Plain(string n, float r, float g, float b, float gloss = 0.2f, float metal = 0) => OpeningArt.Mat(n, new Color(r, g, b), gloss, metal);

        static Transform Drawers(Transform room, Vector3 at, float yaw)
        {
            // Apothecary-style chest from the pack; its printed herb labels and loose roots are removed on this instance.
            var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(OpeningArt.Load<GameObject>(X + "model.fbx"));
            UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("root") || r.name.StartsWith("Plane")) Object.DestroyImmediate(r.gameObject);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mChest; r.sharedMaterials = ms; }
            Bounds b = OpeningArt.BoundsOf(go);
            var h = new GameObject("Dresser_Drawers").transform;
            go.transform.position = new Vector3(-b.center.x, -b.min.y, -b.min.z);
            go.transform.SetParent(h, true);
            var c = h.gameObject.AddComponent<BoxCollider>(); c.size = b.size; c.center = new Vector3(0, b.size.y / 2, b.size.z / 2);
            h.localScale = Vector3.one * 0.0705f;
            h.SetParent(room, false); h.position = at; h.rotation = Quaternion.Euler(0, yaw, 0);
            return h;
        }

        static Material DollPaint(string n)
        {
            int k = Mathf.Abs(n.Substring(n.IndexOf('|') + 1).GetHashCode()) % 5;
            switch (k)
            {
                case 0: return Plain("OP_Doll_Cream", 0.50f, 0.45f, 0.36f);
                case 1: return Plain("OP_Doll_Rose", 0.36f, 0.20f, 0.18f);
                case 2: return Plain("OP_Doll_Slate", 0.16f, 0.18f, 0.21f);
                case 3: return Plain("OP_Doll_Sage", 0.27f, 0.32f, 0.26f);
                default: return Plain("OP_Doll_Wood", 0.24f, 0.15f, 0.09f);
            }
        }

        static void Mirror(Vector3 p, float yaw)
        {
            var root = new GameObject("Mirror").transform;
            root.SetParent(bedroom, false); root.position = p; root.rotation = Quaternion.Euler(0, yaw, 0);
            Material gilt = Plain("OP_Gilt_Tarnished", 0.36f, 0.25f, 0.11f, 0.45f, 0.6f);
            const float w = 0.62f, h = 0.92f, f = 0.07f;
            mMirror = OpeningArt.Mat("OP_Mirror_Aged", new Color(0.05f, 0.055f, 0.06f), 0.85f, 0.1f);
            OpeningRoom.MakeBox(root, "Glass", new Vector3(0, h / 2, 0.02f), new Vector3(w, h, 0.01f), mMirror);
            foreach (int s in new[] { -1, 1 })
            {
                OpeningRoom.MakeBox(root, "Frame_Side", new Vector3(s * (w / 2 + f / 2 - 0.005f), h / 2, 0.025f), new Vector3(f, h + 0.02f, 0.05f), gilt);
                OpeningRoom.MakeBox(root, "Frame_Bead", new Vector3(s * (w / 2 + 0.008f), h / 2, 0.035f), new Vector3(0.018f, h, 0.045f), gilt);
            }
            OpeningRoom.MakeBox(root, "Frame_Top", new Vector3(0, h + f / 2, 0.028f), new Vector3(w + 2 * f + 0.02f, f, 0.056f), gilt);
            OpeningRoom.MakeBox(root, "Frame_Crown", new Vector3(0, h + f + 0.025f, 0.028f), new Vector3(w * 0.55f, 0.05f, 0.05f), gilt);
            OpeningRoom.MakeBox(root, "Frame_Bottom", new Vector3(0, -f / 2, 0.028f), new Vector3(w + 2 * f + 0.02f, f, 0.056f), gilt);
            mirrorRoot = root;
        }
        static Material mMirror; static Transform mirrorRoot;

        static void Sconce(Transform parent, float x, float y, float z, float yaw, float intensity = 0.55f)
        {
            Transform t = Place(A + "LampWall.prefab", parent, x, y, z, yaw, 1f, false, 180, true);
            Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Lamp("Sconce", new Vector3(x, y + 0.42f, z) + f * 0.26f, Flame, intensity, 3.4f, false);
        }

        /// <summary>Cold stone fireplace standing against a north wall.</summary>
        static void Fireplace(Vector3 at, float scale)
        {
            stone = Aged(Surface("OS_Stone_Fireplace", HW + "Plaster_BC.jpg", HW + "Plaster_N.jpg", Vector2.one * 0.8f, new Color(0.40f, 0.41f, 0.405f), 0.15f, 0.75f, 1, 0.1f, 2.2f, 0.7f), 0.4f, 0.3f, 4f, new Color(0.13f, 0.13f, 0.128f));
            Material soot = Plain("OP_Soot", 0.018f, 0.018f, 0.018f, 0.05f);
            void B(Transform t, string n, float x, float y, float z, float w, float h, float d, Material m, bool col = false) => OpeningRoom.MakeBox(t, n, new Vector3(x, y, z), new Vector3(w, h, d), m, 0, col);
            Transform f = new GameObject("Fireplace_Cold").transform; f.SetParent(hall, false); f.position = at; f.rotation = Quaternion.Euler(0, 180, 0);
            B(f, "Firebox", 0, 0.55f, 0.055f, 1.0f, 1.1f, 0.03f, soot);
            foreach (int s in new[] { -1, 1 })
            {
                B(f, "Soot_Side", s * 0.395f, 0.52f, 0.17f, 0.02f, 1.0f, 0.24f, soot);
                B(f, "Jamb_Plinth", s * 0.515f, 0.10f, 0.185f, 0.27f, 0.20f, 0.37f, stone); B(f, "Jamb", s * 0.515f, 0.62f, 0.165f, 0.22f, 0.86f, 0.33f, stone);
                B(f, "Jamb_Panel", s * 0.515f, 0.60f, 0.335f, 0.11f, 0.60f, 0.012f, stone); B(f, "Corbel", s * 0.515f, 1.12f, 0.185f, 0.25f, 0.14f, 0.37f, stone);
            }
            B(f, "Lintel", 0, 1.10f, 0.16f, 0.85f, 0.20f, 0.32f, stone); B(f, "Lintel_Tablet", 0, 1.10f, 0.325f, 0.34f, 0.11f, 0.014f, stone);
            B(f, "Shelf_Bed", 0, 1.215f, 0.195f, 1.34f, 0.05f, 0.39f, stone); B(f, "Shelf", 0, 1.262f, 0.21f, 1.42f, 0.045f, 0.43f, stone);
            B(f, "Hearth", 0, 0.02f, 0.46f, 1.40f, 0.04f, 0.56f, stone);
            for (int i = 0; i < 7; i++) B(f, "Grate_Bar", -0.24f + i * 0.08f, 0.23f, 0.29f, 0.014f, 0.20f, 0.014f, mIron);
            B(f, "Grate_Rail", 0, 0.33f, 0.29f, 0.54f, 0.018f, 0.018f, mIron); B(f, "Grate_Rail", 0, 0.13f, 0.29f, 0.54f, 0.018f, 0.018f, mIron);
            B(f, "Ash", 0, 0.06f, 0.18f, 0.52f, 0.05f, 0.18f, Plain("OP_Ash", 0.10f, 0.10f, 0.098f, 0.02f));
            var c = f.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0.64f, 0.2f); c.size = new Vector3(1.30f, 1.28f, 0.38f);
            f.localScale = Vector3.one * scale;
        }

    }
}

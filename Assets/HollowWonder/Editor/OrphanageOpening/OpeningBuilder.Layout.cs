using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// The building's floor plans as data. Measured from the two reference drawings: x runs west to east from the
    /// street front, z runs south to north, both in metres. Move a wall, door or window here and rebuild.
    /// </summary>
    public static partial class OpeningBuilder
    {
        public const float Upper = 5.4f, CommonTop = 5.2f, GroundTop = 3.6f, UpperRoom = 3.3f, Roof = Upper + UpperRoom;

        public class DoorSpec
        {
            public string Name, A, B; public float X, Y, Z; public char Swing; public bool Locked;
            public DoorSpec(string name, string a, string b, float x, float z, float y, char swing, bool locked = false) { Name = "Door_" + name; A = a; B = b; X = x; Z = z; Y = y; Swing = swing; Locked = locked; }
            /// <summary>Direction the leaf opens towards, and from hinge to latch when closed.</summary>
            public Vector3 Opens => Swing == 'N' ? Vector3.forward : Swing == 'S' ? Vector3.back : Swing == 'E' ? Vector3.right : Vector3.left;
            public float Yaw => Swing == 'N' ? 180 : Swing == 'S' ? 0 : Swing == 'E' ? -90 : 90;
            public Vector3 Latch => Quaternion.Euler(0, Yaw, 0) * Vector3.right;
            public Vector3 At => new Vector3(X, Y, Z);
        }

        public static readonly DoorSpec[] Doors =
        {
            new DoorSpec("CommonRoom_North", "CommonRoom", "CentralHallway", 7.075f, 8.8f, 0, 'W'),
            new DoorSpec("CommonRoom_South", "CommonRoom", "CentralHallway", 7.075f, 2.1f, 0, 'W'),
            new DoorSpec("Office_CentralHallway", "CentralHallway", "BumbysOffice", 8.95f, 11.475f, 0, 'N'),
            new DoorSpec("Office_UpperHallway", "BumbysOffice", "UpperHallway", 13.075f, 13.15f, 0, 'W'),
            new DoorSpec("Rear_Locked", "CentralHallway", null, 8.8f, -0.125f, 0, 'N', true),
            new DoorSpec("SideRoom_CentralHallway", "CentralHallway", "SideRoom", 10.225f, 3.6f, 0, 'E'),
            new DoorSpec("SideRoom_UpperHallway", "UpperHallway", "SideRoom", 14.05f, 5.725f, 0, 'S'),
            new DoorSpec("Playroom_SideRoom", "SideRoom", "Playroom", 15.025f, 3.0f, 0, 'E'),
            new DoorSpec("Playroom_UnderStairs", "Playroom", "Stairs", 20.625f, 2.75f, 0, 'W'),
            new DoorSpec("Dormitory", "UpperHallway", "Dormitory", 15.025f, 9.0f, 0, 'E'),

            new DoorSpec("AliceBedroom", "AlicesRoom", "Hallway", 3.125f, 4.95f, Upper, 'W'),
            new DoorSpec("SouthWestRoom", "Hallway", "SouthWestRoom", 7.6f, 2.175f, Upper, 'S'),
            new DoorSpec("QuartersNW_North", "Hallway", "QuartersNW", 12.15f, 11.825f, Upper, 'S'),
            new DoorSpec("QuartersNW_West", "Hallway", "QuartersNW", 9.575f, 9.9f, Upper, 'E'),
            new DoorSpec("QuartersNE_North", "Hallway", "QuartersNE", 18.55f, 11.825f, Upper, 'S'),
            new DoorSpec("QuartersNE_West", "QuartersNW", "QuartersNE", 14.625f, 9.55f, Upper, 'E'),
            new DoorSpec("QuartersSW_West", "Hallway", "QuartersSW", 9.575f, 4.2f, Upper, 'E'),
            new DoorSpec("QuartersSE_West", "QuartersSW", "QuartersSE", 14.625f, 3.4f, Upper, 'E'),
        };

        class WindowInfo { public Vector3 P, Inward; public float Base, W, H, Sill; }
        static readonly List<WindowInfo> windows = new List<WindowInfo>();
        internal static Dictionary<string, OpeningRoom> rooms;
        static Transform ground, upstairs;
        static Material mWoodUpper, mWoodLobby, plaster, stone;

        static Transform GroupOf(string room) => rooms[room].Root.parent;

        static void Shell()
        {
            windows.Clear(); rooms = new Dictionary<string, OpeningRoom>();
            ground = Group("GroundFloor"); upstairs = Group("SecondStorey");
            Color bare = new Color(0.215f, 0.215f, 0.205f), raw = new Color(0.24f, 0.225f, 0.205f);
            const string wood = "Assets/Scene 1/textures/wooden-gray-texture.jpg", w13 = WP + "Wallpapers/Wallpaper_13_MultiColor/Wallpaper_13_MultiColor_", w12 = WP + "Wallpapers/Wallpaper_12_LightGreen/Wallpaper_12_LightGreen_";
            plaster = Aged(Surface("OS_Ceiling", null, null, Vector2.one, new Color(0.27f, 0.275f, 0.275f), 0.05f, 0.85f, 1, 1, 99f, 0), 0, 0.5f, 0.9f, new Color(0.15f, 0.145f, 0.14f));
            Material Timber(string n, float top) => Aged(Surface(n, wood, null, new Vector2(0.9f, 0.45f), new Color(0.195f, 0.162f, 0.133f), 0.28f, 0.5f, 1, 0.85f, top), 0, 0.42f, 5f, raw);
            mWoodHall = Timber("OS_Wood_Hall", GroundTop); mWoodUpper = Timber("OS_Wood_Upper", Roof); mWoodLobby = Timber("OS_Wood_Lobby", CommonTop);
            Aged(mWood, 0, 0.42f, 5f, raw).SetFloat("_CeilY", Roof);
            Material Paper(string n, float top, float stain, float peel) => Aged(Surface(n, w13 + "BaseColor.png", w13 + "NormalMap.png", Vector2.one * 0.62f, new Color(0.60f, 0.64f, 0.65f), 0.18f, 0.65f, 1.0f, 0.16f, top), stain, peel, 1.05f, bare);
            Material Lime(string n, float top, float stain = 0.8f, float peel = 0.5f) => Aged(Surface(n, HW + "Plaster_BC.jpg", HW + "Plaster_N.jpg", Vector2.one * 0.4f, new Color(0.50f, 0.51f, 0.50f), 0.1f, 0.65f, 0.6f, 0.3f, top), stain, peel, 0.8f, new Color(0.13f, 0.125f, 0.12f));
            Material hallPaper = Paper("OS_Wallpaper_Hall", GroundTop, 0.8f, 0.64f), lobbyPaper = Paper("OS_Wallpaper_Lobby", CommonTop, 0.95f, 0.70f), upperPaper = Paper("OS_Wallpaper_Upper", Roof, 0.85f, 0.66f);
            Material lime = Lime("OS_Dorm_Wall", GroundTop), limeUp = Lime("OS_Plaster_Upper", Roof);
            Material officePaper = Paper("OS_Wallpaper_Office", GroundTop, 0.55f, 0.52f), sidePaper = Paper("OS_Wallpaper_SideRoom", GroundTop, 1.0f, 0.78f), stairPaper = Paper("OS_Wallpaper_Stairs", Roof, 1.0f, 0.74f);
            Material playLime = Lime("OS_Plaster_Playroom", GroundTop, 0.65f, 0.60f), storeLime = Lime("OS_Plaster_SouthWest", Roof, 1.0f, 0.72f);
            Material alice = Aged(Surface("OS_Wallpaper_Bedroom", w12 + "BaseColor.png", w12 + "NormalMap.png", Vector2.one * 0.62f, new Color(0.36f, 0.435f, 0.445f), 0.2f, 0.7f, 1.1f, 0.22f, Roof), 0.8f, 0.64f, 1.15f, bare);
            Material boards = Surface("OS_Floor_Bedroom", HW + "Woodfloor_BC.jpg", HW + "Woodfloor_N.jpg", Vector2.one * 0.42f, new Color(1.08f, 0.98f, 0.88f), 0.28f, 0.45f, 1, 0.5f, 99f, 0);
            // Bare, unswept boards in the rooms nobody uses; a trodden strip down the middle of the two long halls.
            Material grimy = Surface("OS_Floor_Neglected", HW + "Woodfloor_BC.jpg", HW + "Woodfloor_N.jpg", Vector2.one * 0.42f, new Color(0.96f, 0.90f, 0.84f), 0.16f, 0.72f, 1, 0.38f, 99f, 0);
            Material trodden = Aged(Surface("OS_Floor_CentralHall", HW + "Woodfloor_BC.jpg", HW + "Woodfloor_N.jpg", Vector2.one * 0.42f, new Color(1.04f, 0.95f, 0.86f), 0.24f, 0.55f, 1, 0.45f, 99f, 0), 0, 0, 1, bare, 0.8f); trodden.SetFloat("_PathX", 8.6f);
            Material parquet = Surface("OS_Floor_Hall", WP + "Bonus/Floor_DarkBrown/DarkFingerBlockParquet_BaseColor.png", WP + "Bonus/Floor_DarkBrown/DarkFingerBlockParquet_Normal.png", Vector2.one * 0.5f, new Color(1.10f, 0.98f, 0.86f), 0.30f, 0.5f, 1, 0.55f, 99f, 0);

            void Add(string name, Transform floor, float height, Material wall, Material trim, Material flr, params Vector2[] outline) =>
                rooms[name] = new OpeningRoom("Shell_" + name, floor == upstairs ? Upper : 0, height, outline) { Wall = wall, Wood = trim, CeilMat = plaster, FloorMat = flr };

            // ---- ground floor
            Add("CommonRoom", ground, CommonTop, lobbyPaper, mWoodLobby, parquet, P(0, 0), P(6.95f, 0), P(6.95f, 14.8f), P(0, 14.8f), P(0, 9.95f), P(0.55f, 9.4f), P(0.55f, 6.2f), P(0, 5.65f));
            rooms["CommonRoom"].Flat = new[] { P(0, 0), P(6.95f, 0), P(6.95f, 14.8f), P(0, 14.8f) }; rooms["CommonRoom"].Wainscot = 1.5f; rooms["CommonRoom"].Trim = 1.7f;
            Add("CentralHallway", ground, GroundTop, hallPaper, mWoodHall, trodden, P(7.2f, 0), P(10.1f, 0), P(10.1f, 5.85f), P(12.95f, 5.85f), P(12.95f, 7.85f), P(10.1f, 7.85f), P(10.1f, 11.35f), P(7.2f, 11.35f));
            Add("BumbysOffice", ground, GroundTop, officePaper, mWoodHall, boards, P(7.2f, 11.6f), P(10.35f, 11.6f), P(10.35f, 8.1f), P(12.95f, 8.1f), P(12.95f, 14.8f), P(7.2f, 14.8f));
            Add("UpperHallway", ground, GroundTop, hallPaper, mWoodHall, boards, P(13.2f, 5.85f), P(14.9f, 5.85f), P(14.9f, 11.9f), P(20.5f, 11.9f), P(20.5f, 14.8f), P(13.2f, 14.8f));
            Add("Dormitory", ground, GroundTop, lime, mWoodHall, grimy, P(15.15f, 5.85f), P(20.5f, 5.85f), P(20.5f, 11.65f), P(15.15f, 11.65f));
            Add("SideRoom", ground, GroundTop, sidePaper, mWoodHall, grimy, P(10.35f, 0), P(14.9f, 0), P(14.9f, 5.6f), P(10.35f, 5.6f));
            Add("Playroom", ground, GroundTop, playLime, mWoodHall, boards, P(15.15f, 0), P(20.5f, 0), P(20.5f, 5.6f), P(15.15f, 5.6f));
            // One tall well through both floors.
            Add("Stairs", ground, Roof, stairPaper, mWoodUpper, boards, P(20.75f, 0), P(25.8f, 0), P(25.8f, 14.8f), P(20.75f, 14.8f));

            // ---- second storey
            Add("AlicesRoom", upstairs, UpperRoom, alice, mWood, boards, P(0, 3.65f), P(3.0f, 3.65f), P(3.0f, 6.5f), P(6.4f, 6.5f), P(6.4f, 14.8f), P(0, 14.8f));
            Add("SouthWestRoom", upstairs, UpperRoom, storeLime, mWoodUpper, grimy, P(0, 0), P(9.45f, 0), P(9.45f, 2.05f), P(6.4f, 2.05f), P(6.4f, 3.35f), P(0, 3.35f));
            Add("Hallway", upstairs, UpperRoom, upperPaper, mWoodUpper, boards, P(6.65f, 2.3f), P(9.45f, 2.3f), P(9.45f, 11.95f), P(20.5f, 11.95f), P(20.5f, 14.8f), P(6.65f, 14.8f), P(6.65f, 6.25f), P(3.25f, 6.25f), P(3.25f, 3.6f), P(6.65f, 3.6f));
            Add("QuartersNW", upstairs, UpperRoom, limeUp, mWoodUpper, grimy, P(9.7f, 7.4f), P(14.5f, 7.4f), P(14.5f, 11.7f), P(9.7f, 11.7f));
            Add("QuartersNE", upstairs, UpperRoom, limeUp, mWoodUpper, boards, P(14.75f, 7.4f), P(20.5f, 7.4f), P(20.5f, 11.7f), P(14.75f, 11.7f));
            Add("QuartersSW", upstairs, UpperRoom, limeUp, mWoodUpper, grimy, P(9.7f, 0), P(14.5f, 0), P(14.5f, 7.15f), P(9.7f, 7.15f));
            Add("QuartersSE", upstairs, UpperRoom, limeUp, mWoodUpper, boards, P(14.75f, 0), P(20.5f, 0), P(20.5f, 7.15f), P(14.75f, 7.15f));

            foreach (string n in rooms.Keys.ToList())
            {
                var g = new GameObject(n == "AlicesRoom" ? "Bedroom_Alice" : n).transform; g.SetParent(rooms[n].Y0 > 1 ? upstairs : ground, false);
                rooms[n].Root = new GameObject(rooms[n].Name).transform; rooms[n].Root.SetParent(g, false);
            }
            bedroom = GroupOf("AlicesRoom"); hall = GroupOf("CommonRoom");

            // ---- openings
            foreach (DoorSpec d in Doors)
            {
                rooms[d.A].Open(d.X, d.Z, 1.22f, 0, 2.43f, d.B == null ? 0.25f : 0.125f);
                if (d.B != null) rooms[d.B].Open(d.X, d.Z, 1.22f, 0, 2.43f, 0.125f);
            }
            rooms["CommonRoom"].Open(0.55f, 7.8f, 2.4f, 0, 2.8f, 0).TrimOnly = true;
            foreach (string r in new[] { "UpperHallway", "Stairs" }) rooms[r].Open(20.625f, 13.3f, 1.4f, 0, 2.6f, 0.125f);
            rooms["Hallway"].Open(20.5f, 13.375f, 2.5f, 0, 2.85f, 0.125f); rooms["Stairs"].Open(20.75f, 13.375f, 2.5f, Upper, Upper + 2.85f, 0.125f);

            foreach (float z in new[] { 13.15f, 11.15f, 4.35f, 1.8f }) Window("CommonRoom", 0, z, 90, 1.4f, 3.2f, 0.75f);
            Window("CommonRoom", 3.4f, 0, 0, 1.4f, 3.2f, 0.75f);
            Window("SideRoom", 12.5f, 0, 0); Window("Playroom", 18.2f, 0, 0); Window("UpperHallway", 17.7f, 14.8f, 180);
            foreach (float z in new[] { 12.5f, 9.06f, 5.5f }) Window("AlicesRoom", 0, z, 90, z < 6 ? 1.1f : 1.25f);
            Window("SouthWestRoom", 3.5f, 0, 0); Window("QuartersSW", 12.0f, 0, 0); Window("QuartersSE", 17.65f, 0, 0);
            Window("Stairs", 23.3f, 0, 0, 1.25f, 2.1f, 0.72f, OpeningStairs.LandingY);
            InnerWindow(17.6f, 11.775f);

            foreach (OpeningRoom r in rooms.Values) r.Build(r.Root.parent);

            foreach (DoorSpec d in Doors) Door(GroupOf(d.A), d.Name, d.At, d.Yaw, d.Locked ? 0 : 96, d.Locked, !d.Locked);
            OpeningRoom.MakeBox(GroupOf("CentralHallway"), "Back_RearDoor", new Vector3(8.8f, 1.25f, -0.3f), new Vector3(1.4f, 2.6f, 0.04f), mDarkVoid);
            Casing(GroupOf("UpperHallway"), new Vector3(20.625f, 0, 13.3f), 90, 1.4f, 2.6f, 0.25f, mWoodHall);
            Casing(GroupOf("Hallway"), new Vector3(20.625f, Upper, 13.375f), 90, 2.5f, 2.85f, 0.25f, mWoodUpper);
            OpeningStairs.Build(GroupOf("Stairs"), 20.75f, 25.8f, 14.8f, boards, mWoodUpper, plaster);
            CommonRoomArchitecture();
        }

        /// <summary>Plain flat surround on both faces of an open doorway.</summary>
        static void Casing(Transform parent, Vector3 at, float yaw, float w, float h, float wall, Material m)
        {
            Transform t = new GameObject("Door_Casing").transform; t.SetParent(parent, false); t.position = at; t.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (int f in new[] { -1, 1 })
            {
                float z = f * (wall / 2 + 0.03f);
                foreach (int s in new[] { -1, 1 }) { OpeningRoom.MakeBox(t, "Jamb", new Vector3(s * (w / 2 + 0.07f), h / 2, z), new Vector3(0.14f, h, 0.06f), m); OpeningRoom.MakeBox(t, "Plinth", new Vector3(s * (w / 2 + 0.07f), 0.12f, z + f * 0.01f), new Vector3(0.17f, 0.24f, 0.08f), m); }
                OpeningRoom.MakeBox(t, "Head", new Vector3(0, h + 0.09f, z), new Vector3(w + 0.32f, 0.18f, 0.07f), m); OpeningRoom.MakeBox(t, "Cap", new Vector3(0, h + 0.2f, z + f * 0.02f), new Vector3(w + 0.42f, 0.05f, 0.12f), m);
            }
            Merge(t, m);
        }

        /// <summary>Joins all plain boxes under a holder into one mesh.</summary>
        public static void Merge(Transform holder, Material m)
        {
            var parts = holder.GetComponentsInChildren<MeshFilter>().Where(f => f.transform != holder && f.GetComponent<Renderer>().sharedMaterial == m).ToList();
            var mesh = new Mesh { name = "Merged_" + holder.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = holder.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
            mesh.RecalculateBounds(); OpeningRoom.SaveMesh(mesh);
            foreach (Mesh old in parts.Select(f => f.sharedMesh).Distinct().ToList()) Object.DestroyImmediate(old, true);
            foreach (MeshFilter f in parts) if (f.GetComponent<Collider>()) { Object.DestroyImmediate(f.GetComponent<Renderer>()); Object.DestroyImmediate(f); } else Object.DestroyImmediate(f.gameObject);
            var go = new GameObject("Mesh_" + m.name); go.transform.SetParent(holder, false); go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        // -------------------------------------------------------------- windows
        /// <summary>Small-paned sash window. Yaw is the direction it faces into the room; baseY is the floor it is measured from.</summary>
        static void Window(string roomName, float x, float z, float yaw, float w = 1.25f, float hgt = 2.1f, float sill = 0.72f, float? baseY = null)
        {
            OpeningRoom room = rooms[roomName]; float y = baseY ?? room.Y0; Transform parent = GroupOf(roomName);
            room.Open(x, z, w, y - room.Y0 + sill, y - room.Y0 + sill + hgt, 0.2f);
            var root = new GameObject("Window").transform; root.SetParent(parent, false); root.position = new Vector3(x, y, z); root.rotation = Quaternion.Euler(0, yaw, 0);
            windows.Add(new WindowInfo { P = root.position, Inward = root.forward, Base = y, W = w, H = hgt, Sill = sill });
            Sash(root, w, hgt, sill, -0.11f, room.Wood);
            GameObject pane = OpeningRoom.MakeBox(root, "Overcast_Pane", new Vector3(0, sill + hgt / 2, -0.21f), new Vector3(w + 0.1f, hgt + 0.1f, 0.01f), mPane, 0, true);
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Mesh mesh = pane.GetComponent<MeshFilter>().sharedMesh; mesh.uv = mesh.vertices.Select(v => new Vector2(v.x / (w + 0.1f) + 0.5f, v.y / (hgt + 0.1f) + 0.5f)).ToArray();
            // Shadow-only masks outside the wall stop window light creeping along rails and corners.
            float lo = room.Y0 - y, hi = room.Y1 - y;
            foreach (int s in new[] { -1, 1 }) Mask(root, new Vector3(s * (w / 2 + 0.3f), (lo + hi) / 2, -0.23f), new Vector3(0.6f, hi - lo + 0.3f, 0.03f));
            Mask(root, new Vector3(0, (sill + hgt + hi + 0.15f) / 2, -0.23f), new Vector3(w, hi + 0.15f - sill - hgt, 0.03f)); Mask(root, new Vector3(0, (lo - 0.15f + sill) / 2, -0.23f), new Vector3(w, sill - lo + 0.15f, 0.03f));
            Trim(root, w, hgt, sill, 1, 0, room.Wood);
        }

        static void Trim(Transform root, float w, float hgt, float sill, int face, float z0, Material m)
        {
            Transform t = new GameObject("Casing").transform; t.SetParent(root, false);
            void B(float x, float y, float z, float sx, float sy, float sz) => OpeningRoom.MakeBox(t, "Casing", new Vector3(x, y, z0 + face * z), new Vector3(sx, sy, sz), m);
            foreach (int s in new[] { -1, 1 }) B(s * (w / 2 + 0.055f), sill + hgt / 2, 0.025f, 0.11f, hgt, 0.05f);
            B(0, sill + hgt + 0.065f, 0.03f, w + 0.28f, 0.13f, 0.07f); B(0, sill + hgt + 0.145f, 0.045f, w + 0.36f, 0.04f, 0.11f);
            B(0, sill - 0.02f, 0.0f, w + 0.32f, 0.045f, 0.22f); B(0, sill - 0.10f, 0.02f, w + 0.18f, 0.12f, 0.05f);
            Merge(t, m);
        }

        static void Sash(Transform root, float w, float hgt, float sill, float z, Material m)
        {
            Transform t = new GameObject("Sash").transform; t.SetParent(root, false);
            void B(float x, float y, float sx, float sy, float sz = 0.035f) => OpeningRoom.MakeBox(t, "Bar", new Vector3(x, sill + y, z), new Vector3(sx, sy, sz), m);
            foreach (int s in new[] { -1, 1 }) B(s * (w / 2 - 0.03f), hgt / 2, 0.06f, hgt, 0.06f);
            B(0, 0.04f, w, 0.08f, 0.06f); B(0, hgt - 0.03f, w, 0.06f, 0.06f); B(0, hgt / 2, w, 0.055f, 0.06f);
            int cols = Mathf.RoundToInt(w / 0.31f), rows = 2 * Mathf.RoundToInt(hgt / 2 / 0.36f);
            for (int i = 1; i < cols; i++) B(-w / 2 + w * i / cols, hgt / 2, 0.02f, hgt);
            for (int i = 1; i < rows; i++) if (i != rows / 2) B(0, hgt * i / rows, w, 0.02f);
            Merge(t, m);
        }

        /// <summary>The dormitory's borrowed light: a glazed window onto the Upper Hallway.</summary>
        static void InnerWindow(float x, float z)
        {
            const float w = 1.25f, h = 1.5f, sill = 1.1f;
            foreach (string r in new[] { "Dormitory", "UpperHallway" }) rooms[r].Open(x, z, w, sill, sill + h, 0.125f);
            var root = new GameObject("Window").transform; root.SetParent(GroupOf("Dormitory"), false); root.position = new Vector3(x, 0, z);
            Sash(root, w, h, sill, 0, mWoodHall); Trim(root, w, h, sill, 1, 0.125f, mWoodHall); Trim(root, w, h, sill, -1, -0.125f, mWoodHall);
            Material glass = OpeningArt.Mat("OP_Glass_Dusty", new Color(0.16f, 0.18f, 0.185f, 0.35f), 0.5f); OpeningArt.MakeTransparent(glass);
            OpeningRoom.MakeBox(root, "Glass", new Vector3(0, sill + h / 2, 0), new Vector3(w, h, 0.006f), glass, 0, true).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // --------------------------------------------------------- common room
        static readonly float[] Beams = { 3.08f, 5.38f, 10.18f, 12.12f };

        static void CommonRoomArchitecture()
        {
            Transform order = new GameObject("Door_PilastersAndBeams").transform; order.SetParent(hall, false);
            void B(float x, float y, float z, float sx, float sy, float sz) => OpeningRoom.MakeBox(order, "Part", new Vector3(x, y, z), new Vector3(sx, sy, sz), mWoodLobby);
            foreach (float z in Beams)
            {
                B(3.475f, CommonTop - 0.17f, z, 6.95f, 0.34f, 0.26f); B(3.475f, CommonTop - 0.36f, z, 6.95f, 0.05f, 0.18f);
                foreach (int s in new[] { 0, 1 })
                {
                    float x = s == 0 ? 0 : 6.95f, d = s == 0 ? 1 : -1;
                    B(x + d * 0.09f, 0.22f, z, 0.18f, 0.44f, 0.36f); B(x + d * 0.06f, 2.6f, z, 0.12f, 4.4f, 0.27f); B(x + d * 0.125f, 2.75f, z, 0.014f, 3.3f, 0.15f);
                    B(x + d * 0.085f, 4.52f, z, 0.17f, 0.12f, 0.33f); B(x + d * 0.10f, 4.62f, z, 0.20f, 0.08f, 0.38f); B(x + d * 0.17f, 4.75f, z, 0.34f, 0.20f, 0.22f);
                }
            }
            Merge(order, mWoodLobby);
            Vector2[] rose = { P(0, -.085f), P(.10f, -.085f), P(.13f, -.06f), P(.20f, -.045f), P(.24f, -.06f), P(.29f, -.055f), P(.32f, -.03f), P(.45f, -.022f), P(.50f, -.04f), P(.55f, -.035f), P(.58f, 0) };
            Lathe(hall, "CeilingRose", rose.Select(p => new Vector2(p.x * 1.6f, p.y * 1.3f)).Reverse().ToArray(), new Vector3(3.6f, CommonTop, 7.8f), plaster);
            Fireplace(new Vector3(3.475f, 0, 14.8f), 1.5f);
            Place(A + "MainDoor.prefab", hall, 0.555f, 0, 7.8f, 90, 1.2f, true, 180, true).name = "FrontDoor";
            Place(A + "Chandelier.prefab", hall, 3.6f, CommonTop - 0.08f - 2.22f * 0.92f, 7.8f, 0, 0.92f, false);
        }

        // --------------------------------------------------------------- light
        /// <summary>Overall strength of the soft fill that keeps doors and walking routes readable.</summary>
        const float FillGain = 1.75f;

        static void Lighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.570f, 0.612f, 0.636f); RenderSettings.ambientEquatorColor = new Color(0.530f, 0.562f, 0.578f); RenderSettings.ambientGroundColor = new Color(0.375f, 0.380f, 0.380f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.028f; RenderSettings.fogColor = new Color(0.070f, 0.080f, 0.086f);
            Color cold = new Color(0.72f, 0.79f, 0.83f);

            foreach (WindowInfo w in windows)
            {
                bool tall = w.H > 3; float back = tall ? 4.2f : 2.6f;
                Vector3 mid = w.P + Vector3.up * (w.Sill + w.H / 2), from = w.P - w.Inward * back + Vector3.up * (w.Sill + w.H / 2 + back * 0.62f);
                WindowLight("WindowLight", from, mid, tall ? 5.2f : 4.6f, tall ? 17 : 11.5f, tall ? 46 : 50);
            }
            void Fill(string n, float x, float y, float z, float i, float r) => Lamp("Fill_" + n, new Vector3(x, y, z), cold, i * FillGain, r * 0.72f, false);
            // Rooms with windows live off the window and the general gloom; only windowless ones need help.
            Fill("Central_S", 8.65f, 2.4f, 2.8f, 0.6f, 5); Fill("Central_N", 8.65f, 2.4f, 8.6f, 0.6f, 5); Fill("Office", 11.0f, 2.4f, 12.6f, 0.75f, 5.5f);
            Fill("Dorm", 17.8f, 2.3f, 8.7f, 0.65f, 5); Fill("Stairs_Low", 23.3f, 2.4f, 11.4f, 0.8f, 6); Fill("Stairs_High", 23.3f, 7.6f, 8.5f, 0.85f, 7);
            Fill("Hall_W", 8.05f, 7.7f, 6.6f, 0.65f, 5.5f); Fill("Hall_N", 16.2f, 7.7f, 13.4f, 0.65f, 6); Fill("Q_NW", 12.1f, 7.5f, 9.6f, 0.65f, 5); Fill("Q_NE", 17.6f, 7.5f, 9.6f, 0.65f, 5.5f);

            Lamp("Entrance_Chandelier", new Vector3(3.6f, 3.75f, 7.8f), Flame, 0.7f, 8f, true);
            foreach (float z in new[] { 6.42f, 9.18f }) Sconce(hall, 0.56f, 1.95f, z, 90);
            Transform uh = GroupOf("UpperHallway"), hw = GroupOf("Hallway"), ch = GroupOf("CentralHallway");
            Sconce(uh, 15.6f, 1.75f, 14.79f, 180); Sconce(uh, 19.6f, 1.75f, 14.79f, 180); Sconce(ch, 7.21f, 1.75f, 5.6f, 90); Sconce(ch, 10.09f, 1.75f, 9.6f, -90);
            Sconce(hw, 10.6f, Upper + 1.75f, 14.79f, 180); Sconce(hw, 17.6f, Upper + 1.75f, 14.79f, 180); Sconce(hw, 6.66f, Upper + 1.75f, 11.6f, 90); Sconce(hw, 6.66f, Upper + 1.75f, 7.6f, 90);
            Sconce(GroupOf("Stairs"), 25.79f, Upper + 1.75f, 11.2f, -90);
        }
    }
}

using System.Linq;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>Furniture for every room. Positions are world metres; g is the ground floor, U the second storey.</summary>
    public static partial class OpeningBuilder
    {
        const string Dnk = "Assets/Dnk_Dev/HospitalHorrorPack/Prefab/";
        static Material mChest, mBrass;

        static void Furnish()
        {
            mChest = Surface("OS_Wood_Chest", "Assets/Scene 1/textures/wooden-gray-texture.jpg", null, Vector2.one, new Color(0.30f, 0.25f, 0.205f), 0.28f, 0.45f, 1, 0.5f, 9, 0);
            mBrass = Plain("OP_Brass_Dull", 0.34f, 0.25f, 0.13f, 0.5f, 0.75f);
            FurnishAlice(); FurnishCommonRoom(); FurnishGround(); FurnishUpper();
        }

        // ---- repeated pieces
        static Material WoodOf(Transform room) => room.IsChildOf(upstairs) ? mWoodUpper : mWoodHall;
        static void Chair(Transform room, float x, float y, float z, float yaw) => Recolor(Place(A + "ChairWhite.prefab", room, x, y, z, yaw, 0.92f, true, 180), n => WoodOf(room));
        static void Bench(Transform room, float x, float y, float z, float yaw) => Recolor(Place(A + "Bench.prefab", room, x, y, z, yaw, 1f, true, 180, true), n => WoodOf(room));
        static void Desk(Transform room, float x, float y, float z, float yaw) => Recolor(Place(X + "model 1.fbx", room, x, y, z, yaw, 0.95f, true, 0, true), n => mChest);
        /// <summary>Institutional iron bed; yaw is the way the head points.</summary>
        static void Cot(Transform room, float x, float y, float z, float yaw, bool made = true) => Place(Dnk + (made ? "P_BedBedding.prefab" : "P_Bed_01.prefab"), room, x, y, z, yaw, 0.85f, true, 90);
        static void Bedside(Transform room, float x, float y, float z, float yaw, bool candle = false)
        {
            Place(A + "Table_Bed.prefab", room, x, y, z, yaw, 0.88f, true, 180, true); Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            if (candle) Place(Z + "vase_1.prefab", room, x + f.x * 0.28f, y + 0.665f, z + f.z * 0.28f, yaw, 0.6f, false);
        }
        static void Shelf(Transform room, float x, float y, float z, float yaw, bool full = true)
        {
            Transform shelf = Place(Z + "bookshelf.prefab", room, x, y, z, yaw, 0.85f, true, 0, true);
            Material dark = OpeningArt.Mat("OP_Bookcase_Dark", new Color(0.34f, 0.24f, 0.19f), 0.3f, 0, shelf.GetComponentInChildren<Renderer>().sharedMaterial.mainTexture);
            Recolor(shelf, n => n.Contains("Furnitures_1") ? dark : null);
            if (full) Books(shelf, 0.62f, 0.24f);
        }
        static void Cabinet(Transform room, float x, float y, float z, float yaw)
        {
            Transform t = Place(A + "Cupboard.prefab", room, new Vector3(x, y, z), yaw, new Vector3(0.82f, 0.98f, 1f), true, 180, true);
            OpeningRoom.MakeBox(t, "ClothBehindGlass", new Vector3(0, 1.42f, 0.46f), new Vector3(1.84f, 1.24f, 0.01f), Plain("OP_Cloth_Dark", 0.12f, 0.055f, 0.05f, 0.05f));
        }
        static void Runner(Transform room, float x, float y, float z, float yaw) => Place(Z + "carpet_3.prefab", room, new Vector3(x, y + 0.004f, z), yaw, new Vector3(1.7f, 0.2f, 1f), false);
        static void Rug(Transform room, int kind, float x, float y, float z, float yaw, float size) => Place(Z + "carpet_" + kind + ".prefab", room, new Vector3(x, y + 0.004f, z), yaw, new Vector3(size, kind == 1 ? 0.22f : 0.4f, size), false);
        /// <summary>Hangs a picture on a wall; y is its lower edge.</summary>
        static void Hang(Transform room, string n, float x, float y, float z, float yaw, float scale = 1) => Place(Z + n + ".prefab", room, x, y, z, yaw, scale, false, 0, true);
        static void Crate(Transform room, int kind, float x, float y, float z, float yaw) => Place(A + "Box_V" + kind + ".prefab", room, x, y, z, yaw, 1f);
        /// <summary>Loose sheets on the floor, fixed so every rebuild is the same.</summary>
        static void Papers(Transform room, float x, float y, float z, float spread, int count, int seed)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble() * 2 - 1;
            for (int i = 0; i < count; i++) Place(A + "Paper.prefab", room, x + R() * spread, y + 0.004f + i * 0.0015f, z + R() * spread, R() * 180, 1f, false);
        }

        // ---- second storey, west: Alice
        static void FurnishAlice()
        {
            const float U = Upper; Transform r = bedroom;
            Texture cloth = OpeningArt.Load<Texture2D>("Assets/Scene 1/assets/the-bathroom-free/textures/Fabric_Fabric_BaseColor.png");
            Texture clothN = OpeningArt.Load<Texture2D>("Assets/Scene 1/assets/the-bathroom-free/textures/Fabric_Fabric_Normal.png");
            Material linen = OpeningArt.Mat("OP_Linen", new Color(0.50f, 0.50f, 0.47f), 0.08f, 0, cloth, clothN, 0.6f, Vector2.one * 2);
            // The bed's own UVs are badly stretched, so its wool blanket is projected from object space.
            Material blanket = OpeningArt.Mat("OP_Blanket", new Color(0.40f, 0.41f, 0.395f), 0.05f);
            blanket.shader = OpeningArt.Load<Shader>(OpeningArt.Root + "/Shaders/OpeningPlush.shader");
            OpeningArt.SetImport(OpeningArt.TexDir + "/T_Mohair_Normal.png", UnityEditor.TextureImporterType.NormalMap);
            blanket.SetTexture("_MainTex", OpeningArt.Load<Texture2D>(OpeningArt.TexDir + "/T_Mohair.png"));
            blanket.SetTexture("_BumpMap", OpeningArt.Load<Texture2D>(OpeningArt.TexDir + "/T_Mohair_Normal.png"));
            blanket.SetFloat("_Fuzz", 0.12f);

            Transform bed = Place(X + "iron_bed.fbx", r, 4.2f, U, 14.72f, 180, 0.24f, false, 90, true);
            Recolor(bed, n => n.StartsWith("Plane.002") ? blanket : n.StartsWith("Cube") ? linen : mIron);
            foreach (Renderer q in bed.GetComponentsInChildren<Renderer>()) if (q.sharedMaterial == blanket) blanket.SetFloat("_Scale", 3.2f * q.transform.lossyScale.x);
            BoxCollider bc = bed.gameObject.AddComponent<BoxCollider>(); // mattress-high, so the camera is not blocked by thin rails
            bc.center = new Vector3(0, 1.35f, 4.2f); bc.size = new Vector3(5.3f, 2.7f, 8.3f);
            Place(A + "Table_Bed.prefab", r, 3.18f, U, 14.72f, 180, 0.95f, true, 180, true);
            Place(Z + "light_desk.prefab", r, 3.18f, U + 0.722f, 14.46f, 180, 0.72f, false); Place(Z + "photo_2.prefab", r, 3.30f, U + 0.722f, 14.20f, 160, 0.6f, false);

            Cabinet(r, 5.2f, U, 6.56f, 0);
            Drawers(r, new Vector3(6.35f, U, 10.4f), -90);
            Place(Z + "book_3.prefab", r, 6.16f, U + 1.085f, 9.95f, -70, 0.55f, false); Place(Z + "photo_4.prefab", r, 6.16f, U + 1.085f, 10.85f, -110, 0.7f, false); Place(Z + "vase_2.prefab", r, 6.18f, U + 1.085f, 10.4f, -90, 0.75f, false);

            // Dressing table between the two north windows.
            Place(Z + "photo_frame_desk.prefab", r, 0.10f, U, 10.78f, 90, 0.95f, true, 0, true);
            Mirror(new Vector3(0.015f, U + 1.12f, 10.78f), 90);
            Place(Z + "photo_1.prefab", r, 0.32f, U + 0.885f, 10.40f, 60, 0.6f, false); Place(Z + "vase_1.prefab", r, 0.28f, U + 0.885f, 11.18f, 0, 0.6f, false);
            Stool(r, new Vector3(1.11f, U, 10.70f), 20);

            Place(Z + "sofa_small.prefab", r, 0.98f, U, 13.9f, 135, 0.95f);
            Rug(r, 1, 3.1f, U, 11.1f, 90, 1.05f);
            foreach (var (z, w) in new[] { (12.5f, 1.36f), (9.06f, 1.36f), (5.5f, 1.24f) })
                Recolor(Place(Z + "curtain_1.prefab", r, new Vector3(0.055f, U + 0.42f, z), 90, new Vector3(w, 2.94f, 0.75f), false, 0, true), n => Velvet);
            Recolor(Place(X + "DollHouse_Max_01.FBX", r, 0.45f, U, 7.3f, 80, 0.34f), DollPaint);

            // The nook by the door is where she reads and writes.
            Desk(r, 1.25f, U, 3.72f, 0); Stool(r, new Vector3(1.15f, U, 4.72f), 10);
            Place(Z + "book_5.prefab", r, new Vector3(0.95f, U + 0.80f, 4.05f), 25, Vector3.one * 0.6f, false).rotation = Quaternion.Euler(-90, 25, 0);
            Place(Z + "vase_1.prefab", r, 1.72f, U + 0.775f, 3.95f, 0, 0.6f, false);
            Hang(r, "painting_1", 6.395f, U + 1.5f, 12.2f, -90, 0.95f); Hang(r, "clock_wall", 6.395f, U + 1.55f, 8.9f, -90, 0.9f);
            Hang(r, "painting_4", 2.45f, U + 1.62f, 14.795f, 180); Hang(r, "painting_6", 5.45f, U + 1.62f, 14.795f, 180); Hang(r, "painting_3", 3.75f, U + 1.55f, 6.505f, 0);
        }
        static Material Velvet => Surface("OS_Velvet_Curtain", null, null, Vector2.one, new Color(0.105f, 0.088f, 0.088f), 0.08f, 0.5f, 1, 1, 99f, 0);

        // ---- ground floor, west: the great room. Kept open in the middle so its height and floor read.
        static void FurnishCommonRoom()
        {
            Transform r = hall;
            Hang(r, "painting_3", 3.475f, 2.25f, 14.795f, 180, 2.6f);
            Place(Z + "vase_1.prefab", r, 2.75f, 1.927f, 14.50f, 0, 0.9f, false); Place(Z + "vase_1.prefab", r, 4.20f, 1.927f, 14.50f, 90, 0.8f, false);
            Rug(r, 1, 3.475f, 0, 12.25f, 0, 1.35f); Rug(r, 2, 3.7f, 0, 7.8f, 0, 1.95f);
            Place(Z + "sofa_big.prefab", r, 3.475f, 0, 10.85f, 0, 1f); Place(Z + "sofa_small.prefab", r, 1.55f, 0, 12.35f, 70, 1f); Place(Z + "sofa_small.prefab", r, 5.30f, 0, 12.55f, -75, 1f);
            Place(Z + "tea_table 1.prefab", r, 3.45f, 0, 12.45f, 0, 0.8f); Place(Z + "vase_2.prefab", r, 3.45f, 0.742f, 12.45f, 40, 1f, false);
            Shelf(r, 6.86f, 0, 11.15f, -90);
            Bench(r, 6.87f, 0, 6.8f, -90); Bench(r, 0.08f, 0, 3.75f, 90);
            Place(Z + "tv_desk.prefab", r, 6.86f, 0, 4.23f, -90, 0.95f, true, 0, true); Place(Z + "gramophone.prefab", r, 6.44f, 0.872f, 4.15f, -80, 0.9f, false);
            Hang(r, "clock_wall", 6.945f, 1.95f, 6.8f, -90, 1.35f); Hang(r, "painting_2", 6.945f, 1.95f, 4.23f, -90, 1.4f); Hang(r, "painting_1", 6.945f, 1.85f, 13.45f, -90, 1.35f);
            Hang(r, "painting_5", 1.25f, 2.1f, 14.795f, 180, 1.5f); Hang(r, "painting_6", 5.75f, 2.15f, 14.795f, 180, 1.6f);
            Recolor(Place(A + "TableSmall.prefab", r, new Vector3(3.3f, 0, 1.75f), 0, new Vector3(1.4f, 2.25f, 1.25f)), n => mWoodHall);
            Chair(r, 2.85f, 0, 2.62f, 180); Chair(r, 3.95f, 0, 2.55f, 172); Chair(r, 1.95f, 0, 1.55f, 75);
            Place(A + "Plate.prefab", r, 2.9f, 0.722f, 1.95f, 0, 0.8f, false); Place(Z + "ceramic_teapot.prefab", r, 3.5f, 0.722f, 1.7f, 30, 1f, false);
            Papers(r, 4.7f, 0, 4.6f, 0.8f, 5, 3);
        }

        // ---- ground floor, the smaller rooms
        static void FurnishGround()
        {
            Transform r = GroupOf("CentralHallway");
            Runner(r, 8.65f, 0, 3.2f, 90); Runner(r, 8.65f, 0, 8.1f, 90); Bench(r, 7.28f, 0, 4.2f, 90);
            Hang(r, "painting_5", 7.205f, 1.55f, 7.0f, 90, 1.1f); Hang(r, "painting_1", 7.205f, 1.45f, 10.35f, 90); Hang(r, "painting_6", 10.095f, 1.6f, 1.6f, -90, 1.1f);
            Crate(r, 1, 12.55f, 0, 6.2f, 12); Crate(r, 2, 12.58f, 0.23f, 6.2f, -14); Crate(r, 2, 12.5f, 0, 7.45f, 80); Chair(r, 11.75f, 0, 7.5f, 200);
            Place(A + "Box_V2.prefab", r, 9.68f, 0, 0.46f, -83.3f, 1.396f); // the larger box added by hand in the earlier layout

            r = GroupOf("BumbysOffice");
            Rug(r, 2, 11.6f, 0, 11.6f, 90, 1.25f); Desk(r, 11.65f, 0, 8.17f, 0); Chair(r, 11.55f, 0, 9.25f, 190);
            Place(Z + "light_desk.prefab", r, 12.15f, 0.775f, 8.42f, 0, 0.72f, false); Papers(r, 11.4f, 0.775f, 8.5f, 0.16f, 4, 5); Papers(r, 10.9f, 0, 10.4f, 0.45f, 6, 9);
            Shelf(r, 10.75f, 0, 14.71f, 180); Shelf(r, 8.4f, 0, 14.71f, 180); Place(Z + "sofa_big.prefab", r, 7.29f, 0, 12.75f, 90, 0.9f, true, 0, true);
            Hang(r, "clock_wall", 12.945f, 1.6f, 10.6f, -90); Hang(r, "painting_4", 9.58f, 1.65f, 14.795f, 180, 1.2f); Hang(r, "painting_2", 7.205f, 1.55f, 12.75f, 90, 0.95f);

            r = GroupOf("UpperHallway");
            Runner(r, 16.6f, 0, 13.35f, 0); Runner(r, 14.05f, 0, 9.0f, 90); Bench(r, 17.6f, 0, 11.98f, 0);
            Place(Z + "tea_table 1.prefab", r, 13.75f, 0, 14.3f, 0, 0.72f); Place(Z + "vase_3.prefab", r, 13.75f, 0.668f, 14.3f, 40, 0.85f, false);
            Hang(r, "painting_2", 15.8f, 1.55f, 11.905f, 0, 0.9f); Hang(r, "painting_6", 13.205f, 1.6f, 10.2f, 90, 1.1f); Hang(r, "painting_5", 19.6f, 1.55f, 11.905f, 0);

            r = GroupOf("Dormitory");
            foreach (float z in new[] { 6.65f, 8.2f, 9.75f }) Cot(r, 19.38f, 0, z, 90, z < 9); Cot(r, 16.75f, 0, 6.98f, 180);
            foreach (float z in new[] { 7.42f, 8.97f }) Bedside(r, 20.42f, 0, z, -90, z < 8); Bedside(r, 15.78f, 0, 5.94f, 0);
            Place(A + "Mattress.prefab", r, 16.2f, 0.004f, 10.6f, 78, 0.9f, false); Chair(r, 20.05f, 0, 11.1f, -120); Hang(r, "painting_4", 17.95f, 1.6f, 5.855f, 0);

            r = GroupOf("SideRoom");
            Rug(r, 1, 12.6f, 0, 2.7f, 90, 1.0f); Place(Z + "sofa_small.prefab", r, 11.1f, 0, 0.95f, 40, 1f); Place(Z + "tea_table 1.prefab", r, 12.25f, 0, 0.85f, 0, 0.72f); Place(Z + "ceramic_teapot.prefab", r, 12.2f, 0.668f, 0.8f, 70, 0.9f, false);
            Shelf(r, 11.9f, 0, 5.51f, 180, false); Cabinet(r, 14.81f, 0, 1.2f, -90); Hang(r, "painting_1", 10.355f, 1.5f, 1.9f, 90, 0.95f); Crate(r, 1, 11.75f, 0, 4.65f, 25);

            r = GroupOf("Playroom");
            Desk(r, 18.3f, 0, 5.52f, 180); Chair(r, 18.35f, 0, 4.5f, 8); Shelf(r, 15.24f, 0, 4.7f, 90); Rug(r, 2, 17.6f, 0, 2.3f, 0, 1.2f);
            Recolor(Place(A + "TableSmall.prefab", r, new Vector3(18.2f, 0, 1.0f), 4, new Vector3(0.95f, 1.6f, 1f)), n => mWoodHall); Stool(r, new Vector3(17.2f, 0, 1.05f), 10); Stool(r, new Vector3(19.15f, 0, 1.25f), 50);
            Place(Z + "book_1.prefab", r, new Vector3(18.0f, 0.55f, 1.0f), 0, Vector3.one * 0.7f, false).rotation = Quaternion.Euler(-90, 20, 0);
            Recolor(Place(X + "DollHouse_Max_01.FBX", r, 15.85f, 0, 0.62f, 35, 0.34f), DollPaint); Crate(r, 2, 20.05f, 0, 0.42f, 10); Crate(r, 1, 20.03f, 0.23f, 0.43f, -8); Papers(r, 16.7f, 0, 3.7f, 0.5f, 5, 21);
            Hang(r, "painting_6", 16.75f, 1.6f, 5.595f, 180, 1.1f);

            r = GroupOf("Stairs");
            Bench(r, 25.72f, 0, 12.4f, -90); Hang(r, "painting_1", 25.795f, 1.5f, 12.4f, -90); Hang(r, "painting_2", 20.755f, LandingWall, 1.9f, 90, 1.1f); Hang(r, "painting_5", 25.795f, LandingWall, 1.9f, -90, 1.1f);
            Crate(r, 1, 25.4f, 0, 0.4f, 0); Crate(r, 2, 24.8f, 0, 0.38f, 9); Crate(r, 1, 25.36f, 0.23f, 0.4f, 7); Chair(r, 24.1f, 0, 0.5f, 30); Place(A + "Mattress.prefab", r, 21.5f, 0.004f, 1.25f, 5, 0.9f, false);
            Runner(r, 23.3f, 0, 12.6f, 0); Bench(r, 23.4f, Upper, 14.72f, 180);
        }
        const float LandingWall = OpeningStairs.LandingY + 1.45f;

        // ---- second storey, the rest
        static void FurnishUpper()
        {
            const float U = Upper; Transform r = GroupOf("Hallway");
            Runner(r, 8.05f, U, 9.4f, 90); Runner(r, 8.05f, U, 5.2f, 90); Runner(r, 12.4f, U, 13.4f, 0); Runner(r, 17.4f, U, 13.4f, 0);
            Place(Z + "tv_desk.prefab", r, 6.74f, U, 13.5f, 90, 0.9f, true, 0, true); Place(Z + "vase_3.prefab", r, 7.1f, U + 0.826f, 13.3f, 0, 0.9f, false); Hang(r, "painting_1", 6.655f, U + 1.5f, 13.5f, 90);
            Bench(r, 14.1f, U, 14.72f, 180); Bench(r, 5.0f, U, 3.68f, 0); Hang(r, "painting_2", 14.1f, U + 1.55f, 14.795f, 180); Hang(r, "clock_wall", 6.655f, U + 1.6f, 9.6f, 90); Hang(r, "painting_5", 5.0f, U + 1.6f, 6.245f, 180); Hang(r, "painting_6", 15.3f, U + 1.6f, 11.955f, 0, 1.1f);

            r = GroupOf("SouthWestRoom");
            Cot(r, 1.12f, U, 2.72f, -90, false); Bedside(r, 0.08f, U, 1.75f, 90, true); Cabinet(r, 4.6f, U, 3.27f, 180); Rug(r, 2, 3.3f, U, 1.5f, 0, 1.05f);
            Crate(r, 1, 9.05f, U, 0.35f, 5); Crate(r, 2, 9.05f, U + 0.23f, 0.36f, -9); Chair(r, 5.6f, U, 0.55f, -25); Hang(r, "painting_4", 0.005f, U + 1.6f, 0.9f, 90);

            r = GroupOf("QuartersNW");
            Cot(r, 10.84f, U, 8.0f, -90); Bedside(r, 12.15f, U, 7.48f, 0, true); Cabinet(r, 13.45f, U, 7.48f, 0); Chair(r, 14.0f, U, 11.2f, -140); Hang(r, "painting_6", 13.6f, U + 1.6f, 11.695f, 180);

            r = GroupOf("QuartersNE");
            Cot(r, 19.38f, U, 8.05f, 90); Cot(r, 19.38f, U, 9.7f, 90, false); Bedside(r, 20.42f, U, 8.87f, -90, true); Desk(r, 16.7f, U, 7.48f, 0); Chair(r, 16.75f, U, 8.45f, 186); Rug(r, 2, 17.0f, U, 10.1f, 0, 1.0f); Papers(r, 16.5f, U + 0.775f, 7.8f, 0.15f, 3, 31);
            Hang(r, "painting_5", 20.495f, U + 1.55f, 8.87f, -90);

            r = GroupOf("QuartersSW");
            Cot(r, 10.82f, U, 0.75f, -90); Cot(r, 10.82f, U, 2.4f, -90, false); Cot(r, 10.6f, U, 6.02f, 0); Cot(r, 13.5f, U, 6.02f, 0); Bedside(r, 9.78f, U, 1.57f, 90); Bedside(r, 12.05f, U, 7.07f, 180, true);
            Rug(r, 1, 12.6f, U, 3.6f, 90, 0.95f); Hang(r, "painting_3", 12.05f, U + 1.6f, 7.145f, 180, 1.3f); Chair(r, 14.1f, U, 0.6f, -60);

            r = GroupOf("QuartersSE");
            foreach (float z in new[] { 1.0f, 2.7f, 4.4f }) Cot(r, 19.38f, U, z, 90, z != 2.7f); Cot(r, 15.6f, U, 6.02f, 0); Bedside(r, 20.42f, U, 1.85f, -90); Bedside(r, 20.42f, U, 3.55f, -90, true);
            Cabinet(r, 17.7f, U, 7.07f, 180); Place(A + "Mattress.prefab", r, 15.6f, U + 0.004f, 1.25f, 12, 0.9f, false); Stool(r, new Vector3(17.0f, U, 0.7f), 0); Papers(r, 16.7f, U, 4.6f, 0.4f, 4, 41); Hang(r, "painting_4", 14.755f, U + 1.6f, 5.0f, 90);
        }
    }
}

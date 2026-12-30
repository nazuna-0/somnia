using System.Collections.Generic;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// U-shaped staircase: from the upper hallway down the east flight to a plain landing, then back along the
    /// west flight to the ground floor. Alice walks on smooth hidden ramps laid along the step edges.
    /// </summary>
    public static class OpeningStairs
    {
        public const float LandingY = OpeningBuilder.Upper / 2, TopZ = 8.9f, Run = 0.34f, LandingZ = TopZ - 15 * Run;
        const int Steps = 16; const float Rise = LandingY / Steps, Well = 0.55f;
        static Transform root; static Material wood;

        public static void Build(Transform parent, float x0, float x1, float north, Material floor, Material timber, Material plaster)
        {
            wood = timber; float mid = (x0 + x1) / 2, bIn = mid - Well / 2, aIn = mid + Well / 2;
            Transform T(string n) { root = new GameObject(n).transform; root.SetParent(parent, false); return root; }

            T("Stairs_Floors");
            Slab("Gallery", x0, x1, TopZ, north, OpeningBuilder.Upper, floor, plaster); Slab("Landing", x0, x1, 0, LandingZ, LandingY, floor, plaster);
            foreach (var (a, b, z, y) in new[] { (x0, x1, north, OpeningBuilder.Upper), (x0, x1, 0f, LandingY) }) OpeningRoom.MakeBox(root, "Skirt", new Vector3((a + b) / 2, y + 0.095f, z + (z > 1 ? -0.017f : 0.017f)), new Vector3(b - a, 0.19f, 0.034f), wood);
            OpeningRoom.MakeBox(root, "Skirt", new Vector3(x1 - 0.017f, OpeningBuilder.Upper + 0.095f, (TopZ + north) / 2), new Vector3(0.034f, 0.19f, north - TopZ), wood);
            OpeningRoom.MakeBox(root, "Skirt", new Vector3(x0 + 0.017f, OpeningBuilder.Upper + 0.095f, (TopZ + 12.1f) / 2), new Vector3(0.034f, 0.19f, 12.1f - TopZ), wood);
            foreach (float x in new[] { x0 + 0.017f, x1 - 0.017f }) OpeningRoom.MakeBox(root, "Skirt", new Vector3(x, LandingY + 0.095f, LandingZ / 2), new Vector3(0.034f, 0.19f, LandingZ), wood);
            OpeningBuilder.Merge(root, wood);

            T("Stairs_UpperFlight"); Flight(aIn, x1, TopZ, OpeningBuilder.Upper, -1, aIn, x1); OpeningBuilder.Merge(root, wood);
            T("Stairs_LowerFlight"); Flight(x0, bIn, LandingZ, LandingY, 1, bIn, x0); Spandrel(x0, bIn); OpeningBuilder.Merge(root, wood);

            T("Stairs_Banister");
            Rail(aIn + 0.05f, TopZ, OpeningBuilder.Upper, LandingZ, LandingY + Rise); Rail(bIn - 0.05f, LandingZ, LandingY, TopZ, Rise);
            Level(x0, aIn + 0.05f, TopZ + 0.05f, OpeningBuilder.Upper); Level(bIn - 0.05f, aIn + 0.05f, LandingZ - 0.05f, LandingY);
            foreach (var (x, z, y) in new[] { (aIn + 0.05f, TopZ + 0.05f, OpeningBuilder.Upper), (aIn + 0.05f, LandingZ - 0.05f, LandingY), (bIn - 0.05f, LandingZ - 0.05f, LandingY), (bIn - 0.05f, TopZ + 0.1f, 0f) }) Newel(x, y, z);
            OpeningBuilder.Merge(root, wood);
        }

        static void Slab(string n, float x0, float x1, float z0, float z1, float y, Material top, Material under)
        {
            Vector3 c = new Vector3((x0 + x1) / 2, y, (z0 + z1) / 2), s = new Vector3(x1 - x0, 0.03f, z1 - z0);
            GameObject f = OpeningRoom.MakeBox(root, n + "_Boards", c + Vector3.down * 0.015f, s, top);
            // Floorboard scale and direction match the rooms, which map floors by world position.
            Mesh m = f.GetComponent<MeshFilter>().sharedMesh; var uv = m.uv; var v = m.vertices; for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x + c.x, v[i].z + c.z); m.uv = uv;
            OpeningRoom.MakeBox(root, n + "_Soffit", c + Vector3.down * 0.19f, new Vector3(s.x, 0.02f, s.z), under);
            float edge = z0 < 0.1f ? z1 : z0; OpeningRoom.MakeBox(root, "Fascia", new Vector3(c.x, y - 0.115f, edge), new Vector3(s.x, 0.17f, 0.04f), wood);
            var g = new GameObject(n + "_Collider"); g.transform.SetParent(root, false); g.transform.position = c + Vector3.down * 0.1f; g.AddComponent<BoxCollider>().size = new Vector3(s.x, 0.2f, s.z);
        }

        /// <summary>A straight run going down from (z, y). dir is the way it heads along z.</summary>
        static void Flight(float xa, float xb, float z, float y, int dir, float inner, float wall)
        {
            float w = xb - xa, x = (xa + xb) / 2;
            for (int i = 0; i < Steps; i++)
            {
                OpeningRoom.MakeBox(root, "Riser", new Vector3(x, y - (i + 0.5f) * Rise, z + dir * i * Run), new Vector3(w, Rise, 0.02f), wood);
                if (i < Steps - 1) OpeningRoom.MakeBox(root, "Tread", new Vector3(x, y - (i + 1) * Rise - 0.02f, z + dir * ((i + 0.5f) * Run + 0.012f)), new Vector3(w, 0.04f, Run + 0.025f), wood);
            }
            Vector3 a = new Vector3(x, y, z), b = new Vector3(x, y - LandingY, z + dir * Steps * Run);
            Slope("Soffit", a, b, w, 0.03f, -0.30f, wood); float so = Mathf.Sign(wall - inner);
            Vector3 e = new Vector3(x, b.y + Rise, z + dir * (Steps - 1) * Run); // side boards stop at the last step
            foreach (float sx in new[] { inner - so * 0.012f, wall - so * 0.02f }) Slope("String", new Vector3(sx, a.y, a.z), new Vector3(sx, e.y, e.z), 0.045f, 0.40f, 0.09f, wood);
            GameObject ramp = Slope("WalkRamp", a, b, w, 0.2f, -0.04f, null); ramp.name = "WalkRamp";
        }

        /// <summary>Box laid along a sloping line; top is how far its upper face sits above the line. No material means collider only.</summary>
        static GameObject Slope(string n, Vector3 a, Vector3 b, float w, float h, float top, Material m)
        {
            Quaternion q = Quaternion.LookRotation(b - a, Vector3.up); float len = (b - a).magnitude; Vector3 c = (a + b) / 2 + Vector3.up * top - q * Vector3.up * (h / 2); // raised straight up, so ends stay over the line
            GameObject g;
            if (m != null) g = OpeningRoom.MakeBox(root, n, Vector3.zero, new Vector3(w, h, len), m);
            else { g = new GameObject(n); g.transform.SetParent(root, false); g.AddComponent<BoxCollider>().size = new Vector3(w, h, len); }
            g.transform.SetPositionAndRotation(c, q); return g;
        }

        static void Rail(float x, float z0, float y0, float z1, float y1)
        {
            Vector3 a = new Vector3(x, y0, z0), b = new Vector3(x, y1, z1); int n = Mathf.RoundToInt(Mathf.Abs(z1 - z0) / 0.17f);
            Slope("Handrail", a, b, 0.075f, 0.06f, 0.92f, wood); Slope("RailCollider", a, b, 0.06f, 0.95f, 0.92f, null);
            for (int i = 1; i < n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); OpeningRoom.MakeBox(root, "Baluster", p + Vector3.up * 0.47f, new Vector3(0.032f, 0.86f, 0.032f), wood); OpeningRoom.MakeBox(root, "Baluster_Knop", p + Vector3.up * 0.55f, new Vector3(0.05f, 0.09f, 0.05f), wood); }
        }
        static void Level(float x0, float x1, float z, float y)
        {
            float len = x1 - x0, x = (x0 + x1) / 2; int n = Mathf.RoundToInt(len / 0.16f);
            OpeningRoom.MakeBox(root, "Handrail", new Vector3(x, y + 0.95f, z), new Vector3(len, 0.06f, 0.075f), wood); OpeningRoom.MakeBox(root, "Bottom", new Vector3(x, y + 0.06f, z), new Vector3(len, 0.06f, 0.05f), wood);
            for (int i = 1; i < n; i++) { float bx = x0 + len * i / n; OpeningRoom.MakeBox(root, "Baluster", new Vector3(bx, y + 0.5f, z), new Vector3(0.032f, 0.86f, 0.032f), wood); OpeningRoom.MakeBox(root, "Baluster_Knop", new Vector3(bx, y + 0.55f, z), new Vector3(0.05f, 0.09f, 0.05f), wood); }
            var g = new GameObject("RailCollider"); g.transform.SetParent(root, false); g.transform.position = new Vector3(x, y + 0.5f, z); g.AddComponent<BoxCollider>().size = new Vector3(len, 1f, 0.06f);
        }
        static void Newel(float x, float y, float z)
        {
            OpeningRoom.MakeBox(root, "Newel", new Vector3(x, y + 0.56f, z), new Vector3(0.12f, 1.12f, 0.12f), wood, 0, true); OpeningRoom.MakeBox(root, "Newel_Base", new Vector3(x, y + 0.14f, z), new Vector3(0.15f, 0.28f, 0.15f), wood);
            OpeningRoom.MakeBox(root, "Newel_Neck", new Vector3(x, y + 1.0f, z), new Vector3(0.14f, 0.03f, 0.14f), wood); OpeningRoom.MakeBox(root, "Newel_Cap", new Vector3(x, y + 1.14f, z), new Vector3(0.17f, 0.05f, 0.17f), wood); OpeningRoom.MakeBox(root, "Newel_Top", new Vector3(x, y + 1.185f, z), new Vector3(0.10f, 0.05f, 0.10f), wood);
        }

        /// <summary>Closes the low wedge beneath the last flight.</summary>
        static void Spandrel(float x0, float x1)
        {
            const float zs = 5.15f; float k = Rise / Run, top = LandingY - 0.28f - (zs - LandingZ) * k, ze = zs + top / k;
            OpeningRoom.MakeBox(root, "Spandrel_End", new Vector3((x0 + x1) / 2, top / 2, zs), new Vector3(x1 - x0, top, 0.05f), wood, 0, true);
            var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); const int n = 12; float x = x1 - 0.01f;
            for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(zs, ze, i / (float)n), h = top * (1 - i / (float)n); v.Add(new Vector3(x, 0, z)); v.Add(new Vector3(x, h, z)); u.Add(new Vector2(z, 0)); u.Add(new Vector2(z, h)); c.Add(Color.white * 0.9f); c.Add(Color.white * 0.9f); }
            for (int i = 0; i < n; i++) { int j = i * 2; t.AddRange(new[] { j, j + 1, j + 2, j + 2, j + 1, j + 3 }); }
            var m = new Mesh { name = "Stairs_Spandrel" }; m.SetVertices(v); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); if (m.normals[0].x < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            m.RecalculateTangents(); m.RecalculateBounds(); OpeningRoom.SaveMesh(m);
            var g = new GameObject("SpandrelPanel"); g.transform.SetParent(root.parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = wood; g.AddComponent<MeshCollider>().sharedMesh = m;
        }
    }
}

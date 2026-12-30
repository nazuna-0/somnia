using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Alice's teddy bear as one smooth sewn mesh (blended volumes turned into a surface), sitting,
    /// facing +Z, about 0.33 m tall, origin under the seat. Replace the mesh object freely; the
    /// interaction lives on its parent.
    /// </summary>
    public static class OpeningTeddy
    {
        static readonly Color Fur = new Color(0.42f, 0.325f, 0.235f, 1), Pale = new Color(0.56f, 0.47f, 0.36f, 1), Sole = new Color(0.40f, 0.29f, 0.20f, 0.25f),
            Ribbon = new Color(0.16f, 0.22f, 0.32f, 0), Thread = new Color(0.05f, 0.035f, 0.03f, 0), Patch = new Color(0.36f, 0.33f, 0.30f, 0.3f);

        static readonly Quaternion HeadTilt = Quaternion.Euler(6, 0, -9);
        static readonly Vector3 Neck = new Vector3(0, 0.193f, 0.004f);
        static Vector3 H(Vector3 local) => Neck + HeadTilt * (local - Neck); // head parts are authored upright

        static float Ell(Vector3 p, Vector3 c, Vector3 r, Quaternion? q = null)
        {
            p -= c; if (q.HasValue) p = Quaternion.Inverse(q.Value) * p;
            float k0 = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z).magnitude;
            float k1 = new Vector3(p.x / (r.x * r.x), p.y / (r.y * r.y), p.z / (r.z * r.z)).magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1) / k1;
        }
        static float Cap(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
        }
        static float Join(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0) / k; return Mathf.Min(a, b) - h * h * k * 0.25f; }

        static float Body(Vector3 p) => Join(Ell(p, new Vector3(0, 0.092f, 0), new Vector3(0.080f, 0.092f, 0.070f)), Ell(p, new Vector3(0, 0.150f, -0.004f), new Vector3(0.060f, 0.058f, 0.053f)), 0.05f);
        static float Head(Vector3 p)
        {
            Vector3 q = Neck + Quaternion.Inverse(HeadTilt) * (p - Neck);
            float d = Ell(q, new Vector3(0, 0.250f, 0.004f), new Vector3(0.075f, 0.066f, 0.066f));
            d = Join(d, Ell(q, new Vector3(0, 0.232f, 0.058f), new Vector3(0.034f, 0.027f, 0.030f)), 0.018f);
            foreach (int s in new[] { -1, 1 })
            {
                Quaternion er = Quaternion.Euler(-8, s * 16, s * -30);
                Vector3 c = new Vector3(s * 0.058f, 0.303f, -0.004f);
                float ear = Ell(q, c, new Vector3(0.030f, 0.030f, 0.0135f), er);
                ear = -Join(-ear, Ell(q, c + er * new Vector3(0, -0.001f, 0.017f), new Vector3(0.022f, 0.022f, 0.012f), er), 0.006f);
                d = Join(d, ear, 0.007f);
            }
            return d;
        }
        static float Limbs(Vector3 p)
        {
            float d = 9;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 sh = new Vector3(s * 0.064f, 0.160f, 0.004f), el = new Vector3(s * 0.108f, 0.105f, 0.022f), ha = new Vector3(s * 0.102f, 0.066f, 0.062f);
                d = Mathf.Min(d, Join(Cap(p, sh, el, 0.024f, 0.026f), Cap(p, el, ha, 0.026f, 0.0235f), 0.02f));
                Vector3 hip = new Vector3(s * 0.052f, 0.036f, 0.030f), foot = new Vector3(s * 0.094f, 0.034f, 0.138f);
                float leg = Join(Cap(p, hip, foot, 0.036f, 0.030f), Ell(p, foot + new Vector3(s * 0.004f, 0.010f, 0.006f), new Vector3(0.031f, 0.042f, 0.025f), Quaternion.Euler(-12, s * 22, 0)), 0.018f);
                d = Mathf.Min(d, leg);
            }
            return d;
        }
        static float Bow(Vector3 p)
        {
            Vector3 q = p - Neck; float ring = new Vector2(new Vector2(q.x, q.z).magnitude - 0.051f, q.y * 0.55f).magnitude - 0.0065f;
            foreach (int s in new[] { -1, 1 })
            {
                ring = Mathf.Min(ring, Ell(p, new Vector3(s * 0.024f, 0.187f, 0.066f), new Vector3(0.024f, 0.0135f, 0.0065f), Quaternion.Euler(0, s * 14, s * 14)));
                ring = Mathf.Min(ring, Cap(p, new Vector3(s * 0.005f, 0.182f, 0.066f), new Vector3(s * 0.020f, 0.146f, 0.0715f), 0.0045f, 0.0065f));
            }
            return Mathf.Min(ring, Ell(p, new Vector3(0, 0.186f, 0.069f), new Vector3(0.0085f, 0.0095f, 0.0075f)));
        }
        static float Plush(Vector3 p) => Join(Join(Body(p), Limbs(p), 0.006f), Head(p), 0.008f);
        static float All(Vector3 p) => Mathf.Min(Plush(p), Bow(p));

        static Color Tint(Vector3 p)
        {
            if (Bow(p) < Plush(p)) return Ribbon;
            Vector3 q = Neck + Quaternion.Inverse(HeadTilt) * (p - Neck);
            float wear = Mathf.PerlinNoise(p.x * 38 + 7, p.y * 38 + p.z * 21) * 0.5f + Mathf.PerlinNoise(p.x * 11 + 3, p.z * 13 + p.y * 9) * 0.5f;
            Color c = Color.Lerp(Fur * 0.72f, Fur * 1.12f, wear); c.a = 1;
            if (Ell(q, new Vector3(0, 0.230f, 0.062f), new Vector3(0.033f, 0.026f, 0.032f)) < 0.002f) c = Pale;
            foreach (int s in new[] { -1, 1 })
            {
                if (q.y > 0.27f && Ell(q, new Vector3(s * 0.058f, 0.302f, 0.012f), new Vector3(0.021f, 0.021f, 0.012f)) < 0) c = Pale * new Color(0.85f, 0.8f, 0.78f, 1);
                if (p.z > 0.149f && Mathf.Abs(p.x - s * 0.1f) < 0.026f) c = Sole;
            }
            if (p.z > 0.03f && Mathf.Abs(p.x + 0.034f) < 0.018f && Mathf.Abs(p.y - 0.090f) < 0.019f) c = Patch;
            return c;
        }

        static Vector3 Front(float x, float y, bool head)
        {
            // First surface met coming from the front.
            Vector3 p = new Vector3(x, y, 0.16f); for (int i = 0; i < 80; i++) { float d = head ? Head(p) : Mathf.Min(Body(p), Head(p)); p.z -= d * 0.8f; if (d < 0.0002f) break; }
            return p;
        }
        static Vector3 Grad(Vector3 p)
        {
            const float e = 0.0012f;
            return new Vector3(All(p + Vector3.right * e) - All(p - Vector3.right * e), All(p + Vector3.up * e) - All(p - Vector3.up * e), All(p + Vector3.forward * e) - All(p - Vector3.forward * e)).normalized;
        }

        public static GameObject Make(Transform parent)
        {
            var go = new GameObject("TeddyBear_Mesh"); go.transform.SetParent(parent, false);
            Material plush = OpeningArt.Mat("OP_Teddy_Mohair", Color.white, 0.05f);
            plush.shader = OpeningArt.Load<Shader>(OpeningArt.Root + "/Shaders/OpeningPlush.shader");
            plush.SetTexture("_MainTex", OpeningArt.Load<Texture2D>(OpeningArt.TexDir + "/T_Mohair.png"));
            OpeningArt.SetImport(OpeningArt.TexDir + "/T_Mohair_Normal.png", UnityEditor.TextureImporterType.NormalMap);
            plush.SetTexture("_BumpMap", OpeningArt.Load<Texture2D>(OpeningArt.TexDir + "/T_Mohair_Normal.png"));
            Material button = OpeningArt.Mat("OP_Teddy_Button", new Color(0.018f, 0.014f, 0.012f), 0.86f);

            Mesh body = Surface(new Bounds(new Vector3(0, 0.165f, 0.035f), new Vector3(0.30f, 0.36f, 0.27f)), 0.0032f);
            Add(go.transform, "Body", body, plush);

            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var c = new List<Color>();
            void Blob(Vector3 at, Vector3 r, Quaternion q, Color col)
            {
                const int A = 12, B = 8; int b0 = v.Count;
                for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++)
                    {
                        float th = Mathf.PI * j / B, ph = 2 * Mathf.PI * i / A; Vector3 u = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        v.Add(at + q * Vector3.Scale(u, r)); n.Add((q * new Vector3(u.x / r.x, u.y / r.y, u.z / r.z)).normalized); c.Add(col.linear);
                    }
                for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int k = b0 + j * (A + 1) + i; t.AddRange(new[] { k, k + 1, k + A + 1, k + 1, k + A + 2, k + A + 1 }); }
            }
            void Stitch(Vector3 a, Vector3 b, float w = 0.0011f) { Vector3 d = b - a; Blob((a + b) / 2, new Vector3(w, d.magnitude / 2 + w, w), Quaternion.FromToRotation(Vector3.up, d), Thread); }
            void Sew(float x0, float y0, float x1, float y1, bool head) => Stitch(Front(x0, y0, head) + Vector3.forward * 0.0006f, Front(x1, y1, head) + Vector3.forward * 0.0006f);

            for (int i = 0; i < 11; i++) { float y = 0.040f + i * 0.0095f; Sew(-0.0045f, y - 0.001f, 0.0045f, y + 0.001f, false); } // belly seam
            foreach (float s in new[] { -1f, 1f }) // round the patch
                for (int i = 0; i < 4; i++)
                {
                    float o = -0.0135f + i * 0.009f;
                    Sew(-0.034f + s * 0.0145f, 0.090f + o, -0.034f + s * 0.0215f, 0.090f + o + 0.001f, false);
                    Sew(-0.034f + o, 0.090f + s * 0.0155f, -0.034f + o + 0.001f, 0.090f + s * 0.0225f, false);
                }
            Vector3 nose = Front(H(new Vector3(0, 0.243f, 0.08f)).x, H(new Vector3(0, 0.243f, 0.08f)).y, true);
            for (int i = -3; i <= 3; i++) { Vector3 o = HeadTilt * new Vector3(i * 0.0024f, 0, 0); Stitch(nose + o + HeadTilt * new Vector3(0, 0.0042f, 0), nose + o + HeadTilt * new Vector3(0, -0.0042f + Mathf.Abs(i) * 0.0011f, 0.0006f), 0.0016f); }
            Vector3 lip = nose + HeadTilt * new Vector3(0, -0.018f, 0);
            Sew(nose.x, nose.y - 0.004f, lip.x, lip.y, true);
            foreach (int s in new[] { -1, 1 }) { Vector3 e = lip + HeadTilt * new Vector3(s * 0.012f, -0.0045f, 0); Sew(lip.x, lip.y, e.x, e.y, true); }
            var thread = new Mesh { name = "Teddy_Stitches" }; thread.SetVertices(v); thread.SetNormals(n); thread.SetColors(c); thread.SetTriangles(t, 0); thread.RecalculateBounds();
            OpeningRoom.SaveMesh(thread); Add(go.transform, "Stitches", thread, plush);

            v.Clear(); n.Clear(); t.Clear(); c.Clear();
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 g = H(new Vector3(s * 0.029f, 0.262f, 0)); Vector3 at = Front(g.x, g.y, true);
                Blob(at + Grad(at) * 0.0012f, new Vector3(0.0088f, 0.0036f, 0.0088f), Quaternion.FromToRotation(Vector3.up, Grad(at)), Color.white);
            }
            var eyes = new Mesh { name = "Teddy_Eyes" }; eyes.SetVertices(v); eyes.SetNormals(n); eyes.SetTriangles(t, 0); eyes.RecalculateBounds();
            OpeningRoom.SaveMesh(eyes); Add(go.transform, "ButtonEyes", eyes, button);
            return go;
        }

        static void Add(Transform p, string name, Mesh m, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(p, false);
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Naive surface nets, with normals and colours taken from the volume itself.</summary>
        static Mesh Surface(Bounds b, float h)
        {
            int nx = Mathf.CeilToInt(b.size.x / h) + 1, ny = Mathf.CeilToInt(b.size.y / h) + 1, nz = Mathf.CeilToInt(b.size.z / h) + 1;
            var f = new float[nx * ny * nz]; int I(int x, int y, int z) => x + nx * (y + ny * z);
            Vector3 P(int x, int y, int z) => b.min + new Vector3(x, y, z) * h;
            System.Threading.Tasks.Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[I(x, y, z)] = All(P(x, y, z)); });
            var id = new int[f.Length]; var v = new List<Vector3>(); var t = new List<int>();
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
                    {
                        Vector3 s = Vector3.zero; int k = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int ax = e / 4, u = e & 1, w = (e >> 1) & 1;
                            int x0 = ax == 0 ? 0 : u, y0 = ax == 0 ? u : ax == 1 ? 0 : w, z0 = ax == 2 ? 0 : w;
                            int x1 = x0 + (ax == 0 ? 1 : 0), y1 = y0 + (ax == 1 ? 1 : 0), z1 = z0 + (ax == 2 ? 1 : 0);
                            float a = f[I(x + x0, y + y0, z + z0)], c = f[I(x + x1, y + y1, z + z1)];
                            if (a < 0 == c < 0) continue;
                            s += Vector3.Lerp(P(x + x0, y + y0, z + z0), P(x + x1, y + y1, z + z1), a / (a - c)); k++;
                        }
                        if (k == 0) { id[I(x, y, z)] = -1; continue; }
                        id[I(x, y, z)] = v.Count; v.Add(s / k);
                    }
            void Quad(int a, int c, int d, int e, bool flip) { if (flip) t.AddRange(new[] { a, c, d, a, d, e }); else t.AddRange(new[] { a, d, c, a, e, d }); }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                    {
                        bool s = f[I(x, y, z)] < 0;
                        if (s != f[I(x + 1, y, z)] < 0) Quad(id[I(x, y - 1, z - 1)], id[I(x, y, z - 1)], id[I(x, y, z)], id[I(x, y - 1, z)], s);
                        if (s != f[I(x, y + 1, z)] < 0) Quad(id[I(x - 1, y, z - 1)], id[I(x - 1, y, z)], id[I(x, y, z)], id[I(x, y, z - 1)], s);
                        if (s != f[I(x, y, z + 1)] < 0) Quad(id[I(x - 1, y - 1, z)], id[I(x, y - 1, z)], id[I(x, y, z)], id[I(x - 1, y, z)], s);
                    }
            var n = new Vector3[v.Count]; var col = new Color[v.Count];
            for (int i = 0; i < v.Count; i++) { n[i] = Grad(v[i]); col[i] = Tint(v[i]).linear; }
            var m = new Mesh { name = "Teddy_Body", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.normals = n; m.colors = col; m.SetTriangles(t, 0);
            var tan = new Vector4[v.Count]; for (int i = 0; i < tan.Length; i++) { Vector3 q = Vector3.Cross(n[i], Mathf.Abs(n[i].y) > 0.9f ? Vector3.right : Vector3.up).normalized; tan[i] = new Vector4(q.x, q.y, q.z, 1); }
            m.tangents = tan; m.RecalculateBounds(); OpeningRoom.SaveMesh(m);
            Debug.Log("TEDDY|verts=" + v.Count + "|size=" + m.bounds.size.ToString("F3") + "|minY=" + m.bounds.min.y.ToString("F3"));
            return m;
        }
    }
}

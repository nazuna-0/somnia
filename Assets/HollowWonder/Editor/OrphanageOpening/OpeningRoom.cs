using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Builds a room as one continuous inner surface from a floor outline (counter-clockwise, interior on the left).
    /// Neighbouring walls share the same corner line, wallpaper runs on along the perimeter, and every trim is
    /// mitred at corners, so there is no overlapping wall geometry and no gap.
    /// </summary>
    public class OpeningRoom
    {
        public class Hole
        {
            public int Edge; public float Center, Width, Bottom, Top, Depth;
            /// <summary>Only interrupts trim (for a door mounted on a solid wall); the wall stays closed.</summary>
            public bool TrimOnly;
            public float S0 => Center - Width * 0.5f;
            public float S1 => Center + Width * 0.5f;
        }

        class Geo
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<int> T = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 n, float oa = 1, float ob = 1, float oc = 1, float od = 1)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
                for (int k = 0; k < 4; k++) N.Add(n);
                C.Add(Color.white * oa); C.Add(Color.white * ob); C.Add(Color.white * oc); C.Add(Color.white * od);
                bool ok = Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), n) > 0;
                if (ok) { T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3); }
                else { T.Add(i); T.Add(i + 2); T.Add(i + 1); T.Add(i); T.Add(i + 3); T.Add(i + 2); }
            }
        }

        public readonly string Name;
        public readonly Vector2[] P;
        public readonly float Y0, Y1;
        public readonly List<Hole> Holes = new List<Hole>();
        public Rect? CeilingHole;
        /// <summary>Floor and ceiling outline when walls are not square to the axes; splayed walls then cut across it.</summary>
        public Vector2[] Flat;
        public float Wainscot = 1.0f, Trim = 1f;
        public bool Floor = true, Colliders = true;
        public Material Wall, Wood, FloorMat, CeilMat, Plaster;
        public Transform Root;

        public OpeningRoom(string name, float y0, float height, params Vector2[] outline)
        {
            Name = name; P = outline; Y0 = y0; Y1 = y0 + height;
        }

        int Next(int i) => (i + 1) % P.Length;
        Vector2 Dir(int e) => (P[Next(e)] - P[e]).normalized;
        float Len(int e) => (P[Next(e)] - P[e]).magnitude;
        static Vector2 Left(Vector2 d) => new Vector2(-d.y, d.x);
        Vector3 At(int e, float s, float d, float y)
        {
            Vector2 q = P[e] + Dir(e) * s + Left(Dir(e)) * d;
            return new Vector3(q.x, y, q.y);
        }
        Vector3 Inward(int e) { Vector2 n = Left(Dir(e)); return new Vector3(n.x, 0, n.y); }
        /// <summary>Positive where the corner at the start of edge e folds inwards, negative where it juts into the room; 1 for a right angle.</summary>
        float Fold(int e)
        {
            Vector2 a = Dir((e + P.Length - 1) % P.Length), b = Dir(e);
            return (a.x * b.y - a.y * b.x) / (1 + Vector2.Dot(a, b)); // tangent of half the turn, so any angle mitres
        }

        /// <summary>Cuts an opening centred on the wall point nearest to the given world position.</summary>
        public Hole Open(float x, float z, float width, float bottom, float top, float depth)
        {
            int best = 0; float bd = 1e9f, bs = 0;
            for (int e = 0; e < P.Length; e++)
            {
                Vector2 r = new Vector2(x, z) - P[e];
                float s = Mathf.Clamp(Vector2.Dot(r, Dir(e)), 0, Len(e));
                float d = (r - Dir(e) * s).magnitude;
                if (d < bd) { bd = d; best = e; bs = s; }
            }
            var h = new Hole { Edge = best, Center = bs, Width = width, Bottom = Y0 + bottom, Top = Y0 + top, Depth = depth };
            Holes.Add(h);
            return h;
        }

        bool Inside(float x, float z)
        {
            bool c = false; Vector2[] F = Flat ?? P;
            for (int i = 0, j = F.Length - 1; i < F.Length; j = i++)
                if ((F[i].y > z) != (F[j].y > z) && x < (F[j].x - F[i].x) * (z - F[i].y) / (F[j].y - F[i].y) + F[i].x) c = !c;
            return c;
        }

        float WallDistance(float x, float z)
        {
            float m = 1e9f;
            for (int e = 0; e < P.Length; e++)
            {
                Vector2 r = new Vector2(x, z) - P[e];
                float s = Mathf.Clamp(Vector2.Dot(r, Dir(e)), 0, Len(e));
                m = Mathf.Min(m, (r - Dir(e) * s).magnitude);
            }
            return m;
        }

        static float Shade(float d, float reach, float dark) => Mathf.Lerp(dark, 1f, Mathf.Pow(Mathf.Clamp01(d / reach), 0.6f));

        static List<float> Cuts(IEnumerable<float> raw, float lo, float hi)
        {
            var l = new List<float> { lo, hi };
            foreach (float v in raw) if (v > lo + 0.002f && v < hi - 0.002f) l.Add(v);
            l.Sort();
            for (int i = l.Count - 1; i > 0; i--) if (l[i] - l[i - 1] < 0.002f) l.RemoveAt(i);
            return l;
        }

        public Transform Build(Transform parent)
        {
            if (Root == null) Root = new GameObject(Name).transform;
            Root.SetParent(parent, false);
            float run = 0;
            for (int e = 0; e < P.Length; e++) { BuildWall(e, run); run += Len(e); }
            BuildFlat();
            return Root;
        }

        void BuildWall(int e, float run)
        {
            float L = Len(e);
            Vector3 n = Inward(e);
            var holes = Holes.FindAll(h => h.Edge == e);
            var sc = new List<float> { 0.12f, 0.35f, 0.8f, L - 0.8f, L - 0.35f, L - 0.12f };
            var yc = new List<float> { Y0 + 0.5f, Y0 + Wainscot, Y1 - 0.8f, Y1 - 0.35f, Y1 - 0.12f };
            foreach (Hole h in holes) { sc.Add(h.S0); sc.Add(h.S1); yc.Add(h.Bottom); yc.Add(h.Top); }
            List<float> S = Cuts(sc, 0, L), Y = Cuts(yc, Y0, Y1);
            float f0 = Fold(e), f1 = Fold(Next(e));
            float Ao(float s, float y)
            {
                float a = f0 > 0 ? Shade(s, 0.8f, 0.35f) : 1f, b = f1 > 0 ? Shade(L - s, 0.8f, 0.35f) : 1f;
                return a * b * Shade(Y1 - y, 0.8f, 0.45f);
            }

            var wall = new Geo();
            for (int i = 0; i < S.Count - 1; i++)
                for (int j = 0; j < Y.Count - 1; j++)
                {
                    float sm = (S[i] + S[i + 1]) / 2, ym = (Y[j] + Y[j + 1]) / 2;
                    if (holes.Exists(h => !h.TrimOnly && sm > h.S0 && sm < h.S1 && ym > h.Bottom && ym < h.Top)) continue;
                    float a = S[i], b = S[i + 1], c = Y[j], d = Y[j + 1];
                    // Interior is on the left of travel, so u runs against travel for the pattern to read the right way round.
                    wall.Quad(At(e, a, 0, c), At(e, b, 0, c), At(e, b, 0, d), At(e, a, 0, d),
                        new Vector2(-run - a, c), new Vector2(-run - b, c), new Vector2(-run - b, d), new Vector2(-run - a, d), n, Ao(a, c), Ao(b, c), Ao(b, d), Ao(a, d));
                }
            Emit(wall, "Wall_" + e, Wall);

            var reveal = new Geo();
            foreach (Hole h in holes)
            {
                if (h.TrimOnly) continue;
                Vector3 along = new Vector3(Dir(e).x, 0, Dir(e).y);
                void R(float s0, float y0, float s1, float y1, Vector3 nn)
                {
                    float w = Mathf.Max(Mathf.Abs(s1 - s0), Mathf.Abs(y1 - y0));
                    reveal.Quad(At(e, s0, 0, y0), At(e, s1, 0, y1), At(e, s1, -h.Depth, y1), At(e, s0, -h.Depth, y0),
                        new Vector2(0, 0), new Vector2(0, w), new Vector2(h.Depth, w), new Vector2(h.Depth, 0), nn, 0.9f, 0.9f, 0.6f, 0.6f);
                }
                R(h.S0, h.Bottom, h.S0, h.Top, along);
                R(h.S1, h.Bottom, h.S1, h.Top, -along);
                R(h.S0, h.Top, h.S1, h.Top, Vector3.down);
                R(h.S0, h.Bottom, h.S1, h.Bottom, Vector3.up);
            }
            if (reveal.V.Count > 0) Emit(reveal, "Reveals_" + e, Wood);

            // Trim: (distance from wall, height) profiles, bottom to top.
            var trim = new Geo();
            Vector2 V(float d, float y) => new Vector2(d, y);
            Vector2[] skirting = { V(0.034f * Trim, Y0), V(0.034f * Trim, Y0 + 0.13f * Trim), V(0.026f * Trim, Y0 + 0.15f * Trim), V(0.026f * Trim, Y0 + 0.165f * Trim), V(0.014f * Trim, Y0 + 0.19f * Trim), V(0, Y0 + 0.195f * Trim) };
            Vector2[] cornice = { V(0, Y1 - 0.20f * Trim), V(0.016f * Trim, Y1 - 0.19f * Trim), V(0.018f * Trim, Y1 - 0.15f * Trim), V(0.05f * Trim, Y1 - 0.12f * Trim), V(0.085f * Trim, Y1 - 0.06f * Trim), V(0.11f * Trim, Y1 - 0.045f * Trim), V(0.115f * Trim, Y1) };
            Vector2[] picture = { V(0, Y1 - 0.52f * Trim), V(0.02f * Trim, Y1 - 0.51f * Trim), V(0.028f * Trim, Y1 - 0.49f * Trim), V(0.014f * Trim, Y1 - 0.47f * Trim), V(0, Y1 - 0.465f * Trim) };
            Sweep(trim, e, holes, skirting, Y0, Y0 + 0.19f * Trim, f0, f1, run);
            Sweep(trim, e, holes, cornice, Y1 - 0.19f * Trim, Y1, f0, f1, run);
            Sweep(trim, e, holes, picture, Y1 - 0.51f * Trim, Y1 - 0.47f * Trim, f0, f1, run);
            if (Wainscot > 0)
            {
                float w = Y0 + Wainscot;
                Sweep(trim, e, holes, new[] { V(0.012f, Y0 + 0.15f), V(0.012f, w - 0.05f) }, Y0 + 0.2f, w, f0, f1, run, false);
                Sweep(trim, e, holes, new[] { V(0.012f, w - 0.07f), V(0.03f, w - 0.055f), V(0.034f, w - 0.02f), V(0.05f, w - 0.012f), V(0.05f, w + 0.01f), V(0, w + 0.018f) }, Y0 + 0.2f, w, f0, f1, run);
                foreach (Vector2 span in Spans(holes, L, Y0 + 0.2f, w))
                {
                    float a = span.x + 0.05f, b = span.y - 0.05f;
                    int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.55f));
                    if (b - a < 0.16f) continue;
                    float step = (b - a) / count;
                    for (int k = 0; k < count; k++)
                        Panel(trim, e, a + k * step + 0.04f, a + (k + 1) * step - 0.04f, Y0 + 0.26f, w - 0.13f, run);
                }
            }
            Emit(trim, "Trim_" + e, Wood);

            if (!Colliders) return;
            holes = holes.FindAll(h => !h.TrimOnly);
            // Upright strips between opening edges; openings may sit above one another (the stairwell spans both floors).
            var edges = new List<float>(); foreach (Hole h in holes) { edges.Add(h.S0); edges.Add(h.S1); }
            List<float> E = Cuts(edges, 0, L);
            for (int i = 0; i < E.Count - 1; i++)
            {
                float m = (E[i] + E[i + 1]) / 2, y = Y0; var above = holes.FindAll(h => m > h.S0 && m < h.S1); above.Sort((a, b) => a.Bottom.CompareTo(b.Bottom));
                foreach (Hole h in above) { if (h.Bottom > y + 0.02f) Box(e, E[i], E[i + 1], y, h.Bottom); y = Mathf.Max(y, h.Top); }
                if (Y1 > y + 0.02f) Box(e, E[i], E[i + 1], y, Y1);
            }
        }

        static List<Vector2> Spans(List<Hole> holes, float L, float y0, float y1)
        {
            var hs = holes.FindAll(h => h.Bottom < y1 - 0.01f && h.Top > y0 + 0.01f);
            hs.Sort((a, b) => a.S0.CompareTo(b.S0));
            var r = new List<Vector2>(); float s = 0;
            foreach (Hole h in hs) { if (h.S0 > s + 0.005f) r.Add(new Vector2(s, h.S0)); s = h.S1; }
            if (L > s + 0.005f) r.Add(new Vector2(s, L));
            return r;
        }

        void Sweep(Geo g, int e, List<Hole> holes, Vector2[] prof, float y0, float y1, float f0, float f1, float run, bool caps = true)
        {
            float L = Len(e); Vector3 n = Inward(e);
            foreach (Vector2 sp in Spans(holes, L, y0, y1))
            {
                float k0 = sp.x < 0.01f ? f0 : 0, k1 = sp.y > L - 0.01f ? f1 : 0, acc = 0;
                for (int i = 0; i < prof.Length - 1; i++)
                {
                    Vector2 a = prof[i], b = prof[i + 1]; float len = (b - a).magnitude;
                    Vector3 nn = (n * (b.y - a.y) + Vector3.up * (a.x - b.x)).normalized;
                    float a0 = sp.x + a.x * k0, a1 = sp.y - a.x * k1, b0 = sp.x + b.x * k0, b1 = sp.y - b.x * k1;
                    // Grain runs along the trim.
                    g.Quad(At(e, a0, a.x, a.y), At(e, a1, a.x, a.y), At(e, b1, b.x, b.y), At(e, b0, b.x, b.y),
                        new Vector2(acc, run + a0), new Vector2(acc, run + a1), new Vector2(acc + len, run + b1), new Vector2(acc + len, run + b0), nn, 0.9f, 0.9f, 0.9f, 0.9f);
                    acc += len;
                }
                if (!caps) continue;
                Vector3 along = new Vector3(Dir(e).x, 0, Dir(e).y);
                for (int side = 0; side < 2; side++)
                {
                    if ((side == 0 ? k0 : k1) != 0) continue;
                    float s = side == 0 ? sp.x : sp.y;
                    for (int i = 0; i < prof.Length - 1; i++)
                        g.Quad(At(e, s, 0, prof[i].y), At(e, s, prof[i].x, prof[i].y), At(e, s, prof[i + 1].x, prof[i + 1].y), At(e, s, 0, prof[i + 1].y),
                            Vector2.zero, Vector2.right * 0.05f, Vector2.one * 0.05f, Vector2.up * 0.05f, side == 0 ? -along : along);
                }
            }
        }

        void Panel(Geo g, int e, float s0, float s1, float y0, float y1, float run)
        {
            const float back = 0.012f, front = 0.03f, bev = 0.04f;
            Vector3 n = Inward(e), along = new Vector3(Dir(e).x, 0, Dir(e).y);
            Vector2 U(float s, float y) => new Vector2(run + s, y);
            void F(float a0, float ay, float ad, float b0, float by, float bd, float c0, float cy, float cd, float d0, float dy, float dd, Vector3 nn) =>
                g.Quad(At(e, a0, ad, ay), At(e, b0, bd, by), At(e, c0, cd, cy), At(e, d0, dd, dy), U(a0, ay), U(b0, by), U(c0, cy), U(d0, dy), nn.normalized);
            float i0 = s0 + bev, i1 = s1 - bev, j0 = y0 + bev, j1 = y1 - bev; float slope = (front - back) / bev;
            F(i0, j0, front, i1, j0, front, i1, j1, front, i0, j1, front, n);
            F(s0, y0, back, s1, y0, back, i1, j0, front, i0, j0, front, n + Vector3.down * slope * 1.6f);
            F(s0, y1, back, s1, y1, back, i1, j1, front, i0, j1, front, n + Vector3.up * slope * 1.6f);
            F(s0, y0, back, s0, y1, back, i0, j1, front, i0, j0, front, n - along * slope * 1.6f);
            F(s1, y0, back, s1, y1, back, i1, j1, front, i1, j0, front, n + along * slope * 1.6f);
        }

        void BuildFlat()
        {
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            foreach (Vector2 p in P) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); }
            var hx = new List<float>(); var hz = new List<float>();
            foreach (Vector2 p in Flat ?? P) { hx.Add(p.x); hz.Add(p.y); }
            if (CeilingHole.HasValue) { Rect r = CeilingHole.Value; hx.Add(r.xMin); hx.Add(r.xMax); hz.Add(r.yMin); hz.Add(r.yMax); }
            List<float> cx = Cuts(hx, x0, x1), cz = Cuts(hz, z0, z1);
            var fx = new List<float>(hx); var fz = new List<float>(hz);
            foreach (float v in hx) { fx.Add(v - 0.3f); fx.Add(v + 0.3f); }
            foreach (float v in hz) { fz.Add(v - 0.3f); fz.Add(v + 0.3f); }
            for (float v = x0 + 0.8f; v < x1; v += 0.8f) fx.Add(v);
            for (float v = z0 + 0.8f; v < z1; v += 0.8f) fz.Add(v);
            List<float> X = Cuts(fx, x0, x1), Z = Cuts(fz, z0, z1);
            var fl = new Geo(); var ce = new Geo();
            bool InHole(float x, float z) => CeilingHole.HasValue && CeilingHole.Value.Contains(new Vector2(x, z));
            for (int i = 0; i < X.Count - 1; i++)
                for (int j = 0; j < Z.Count - 1; j++)
                {
                    float a = X[i], b = X[i + 1], c = Z[j], d = Z[j + 1], mx = (a + b) / 2, mz = (c + d) / 2;
                    if (!Inside(mx, mz)) continue;
                    float Sh(float x, float z, float k) => Shade(WallDistance(x, z), 0.7f, k);
                    Vector2 ua = new Vector2(a, c), ub = new Vector2(b, c), uc = new Vector2(b, d), ud = new Vector2(a, d);
                    if (Floor) fl.Quad(new Vector3(a, Y0, c), new Vector3(b, Y0, c), new Vector3(b, Y0, d), new Vector3(a, Y0, d), ua, ub, uc, ud, Vector3.up, Sh(a, c, .4f), Sh(b, c, .4f), Sh(b, d, .4f), Sh(a, d, .4f));
                    if (!InHole(mx, mz)) ce.Quad(new Vector3(a, Y1, c), new Vector3(b, Y1, c), new Vector3(b, Y1, d), new Vector3(a, Y1, d), ua, ub, uc, ud, Vector3.down, Sh(a, c, .4f), Sh(b, c, .4f), Sh(b, d, .4f), Sh(a, d, .4f));
                }
            if (Floor) Emit(fl, "Floor", FloorMat);
            Emit(ce, "Ceiling", CeilMat);
            if (!Colliders) return;
            for (int i = 0; i < cx.Count - 1; i++)
                for (int j = 0; j < cz.Count - 1; j++)
                {
                    float mx = (cx[i] + cx[i + 1]) / 2, mz = (cz[j] + cz[j + 1]) / 2;
                    if (!Inside(mx, mz)) continue;
                    Vector3 size = new Vector3(cx[i + 1] - cx[i], 0.2f, cz[j + 1] - cz[j]);
                    // Floors reach 0.13 m under the walls so doorways between rooms have no gap.
                    if (Floor) Col("Col_Floor", new Vector3(mx, Y0 - 0.1f, mz), size + new Vector3(0.26f, 0, 0.26f));
                    if (!InHole(mx, mz)) Col("Col_Ceiling", new Vector3(mx, Y1 + 0.1f, mz), size);
                }
        }

        void Box(int e, float s0, float s1, float y0, float y1)
        {
            const float t = 0.12f;
            Vector3 c = At(e, (s0 + s1) / 2, -t / 2, (y0 + y1) / 2);
            if (Mathf.Min(Mathf.Abs(Dir(e).x), Mathf.Abs(Dir(e).y)) > 0.01f) { Col("Col_Wall", c, new Vector3(s1 - s0, y1 - y0, t)).rotation = Quaternion.LookRotation(Inward(e)); return; }
            bool alongX = Mathf.Abs(Dir(e).x) > 0.5f;
            Col("Col_Wall", c, new Vector3(alongX ? s1 - s0 : t, y1 - y0, alongX ? t : s1 - s0));
        }

        Transform Col(string n, Vector3 c, Vector3 size)
        {
            var g = new GameObject(n);
            g.transform.SetParent(Root, false);
            g.transform.position = c;
            g.AddComponent<BoxCollider>().size = size;
            g.isStatic = true; return g.transform;
        }

        void Emit(Geo g, string part, Material m)
        {
            if (g.V.Count == 0) return;
            var mesh = new Mesh { name = Name + "_" + part, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(g.V); mesh.SetNormals(g.N); mesh.SetUVs(0, g.U); mesh.SetColors(g.C); mesh.SetTriangles(g.T, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            SaveMesh(mesh);
            var go = new GameObject(part);
            go.transform.SetParent(Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            // Two-sided casting: the single inner surface also stops outside light leaking in.
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            go.isStatic = true;
        }

        /// <summary>Box with metre-scaled UVs; grain follows the longest side.</summary>
        public static GameObject MakeBox(Transform parent, string name, Vector3 center, Vector3 size, Material m, float yaw = 0, bool collider = false)
        {
            var g = new Geo(); Vector3 h = size / 2;
            foreach (Vector3 n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = n.x != 0 ? Vector3.forward : Vector3.right, b = n.y != 0 ? Vector3.forward : Vector3.up;
                float ha = Mathf.Abs(Vector3.Dot(a, h)), hb = Mathf.Abs(Vector3.Dot(b, h)); Vector3 o = n * Mathf.Abs(Vector3.Dot(n, h));
                Vector2 U(float x, float y) => ha > hb ? new Vector2(y, x) : new Vector2(x, y);
                g.Quad(o - a * ha - b * hb, o + a * ha - b * hb, o + a * ha + b * hb, o - a * ha + b * hb, U(-ha, -hb), U(ha, -hb), U(ha, hb), U(-ha, hb), n);
            }
            var mesh = new Mesh { name = "Box_" + name };
            mesh.SetVertices(g.V); mesh.SetNormals(g.N); mesh.SetUVs(0, g.U); mesh.SetColors(g.C); mesh.SetTriangles(g.T, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); SaveMesh(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static readonly string Container = OpeningArt.MeshDir + "/OpeningRooms.asset";
        public static void ResetMeshes()
        {
            OpeningArt.EnsureFolder(OpeningArt.MeshDir);
            AssetDatabase.DeleteAsset(Container); // generated by this builder only
            AssetDatabase.CreateAsset(new Mesh { name = "OpeningRooms" }, Container);
        }
        public static void SaveMesh(Mesh m) => AssetDatabase.AddObjectToAsset(m, Container);
    }
}

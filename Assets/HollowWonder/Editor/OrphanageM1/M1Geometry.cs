using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageM1
{
    /// <summary>
    /// Generates metre-scaled box meshes (world-scale UVs) and stores them as sub-assets of a single
    /// generated mesh container so the saved scene keeps valid references.
    /// </summary>
    public static class M1Geometry
    {
        public const string RootDir = "Assets/HollowWonder/Art/OrphanageM1";
        public const string GeneratedDir = RootDir + "/Generated";
        public const string MeshAssetPath = GeneratedDir + "/M1Geometry.asset";

        struct Face
        {
            public Vector3 normal, u, v;
            public float halfU, halfV, distance;
        }

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Mesh container;

        static readonly Dictionary<string, Mesh> BeamCache = new Dictionary<string, Mesh>();

        /// <summary>Crossed additive light-shaft mesh running along local +Z, fading from the window (alpha 1) to the far end (alpha 0).</summary>
        public static Mesh GetBeamMesh(float length, float wNear, float wFar)
        {
            string key = Q(length).ToString("F2") + "|" + Q(wNear).ToString("F2") + "|" + Q(wFar).ToString("F2");
            if (BeamCache.TryGetValue(key, out Mesh existing)) return existing;
            float n = wNear * 0.5f, f = wFar * 0.5f, L = length;
            float mw = Mathf.Lerp(n, f, 0.35f), mz = L * 0.35f;
            var verts = new List<Vector3>
            {
                new Vector3(-n, 0, 0), new Vector3(n, 0, 0), new Vector3(-mw, 0, mz), new Vector3(mw, 0, mz), new Vector3(-f, 0, L), new Vector3(f, 0, L),
                new Vector3(0, -n, 0), new Vector3(0, n, 0), new Vector3(0, -mw, mz), new Vector3(0, mw, mz), new Vector3(0, -f, L), new Vector3(0, f, L),
            };
            var c0 = new Color(1, 1, 1, 0f);
            var c1 = new Color(1, 1, 1, 0.65f);
            var c2 = new Color(1, 1, 1, 0f);
            var cols = new List<Color> { c0, c0, c1, c1, c2, c2, c0, c0, c1, c1, c2, c2 };
            var tris = new List<int>
            {
                0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5,
                6, 8, 7, 7, 8, 9, 8, 10, 9, 9, 10, 11,
            };
            var mesh = new Mesh { name = "Beam_" + key };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, container);
            BeamCache[key] = mesh;
            return mesh;
        }

        public static void Begin()
        {
            Cache.Clear();
            BeamCache.Clear();
            Directory.CreateDirectory(GeneratedDir);
            AssetDatabase.Refresh();
            if (AssetDatabase.LoadAssetAtPath<Object>(MeshAssetPath) != null)
                AssetDatabase.DeleteAsset(MeshAssetPath);

            container = new Mesh { name = "M1Geometry" };
            container.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.CreateAsset(container, MeshAssetPath);
        }

        public static void End()
        {
            if (container != null) EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
        }

        static float Q(float v) => Mathf.Round(v * 1000f) / 1000f;

        public static Mesh GetBoxMesh(Vector3 rawSize)
        {
            Vector3 size = new Vector3(
                Mathf.Max(0.001f, Q(rawSize.x)),
                Mathf.Max(0.001f, Q(rawSize.y)),
                Mathf.Max(0.001f, Q(rawSize.z)));
            string key = size.x.ToString("F3") + "|" + size.y.ToString("F3") + "|" + size.z.ToString("F3");
            if (Cache.TryGetValue(key, out Mesh existing)) return existing;

            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            var faces = new Face[]
            {
                new Face { normal = Vector3.right,   u = Vector3.back,    v = Vector3.up,    halfU = hz, halfV = hy, distance = hx },
                new Face { normal = Vector3.left,    u = Vector3.forward, v = Vector3.up,    halfU = hz, halfV = hy, distance = hx },
                new Face { normal = Vector3.forward, u = Vector3.right,   v = Vector3.up,    halfU = hx, halfV = hy, distance = hz },
                new Face { normal = Vector3.back,    u = Vector3.left,    v = Vector3.up,    halfU = hx, halfV = hy, distance = hz },
                new Face { normal = Vector3.up,      u = Vector3.forward, v = Vector3.right, halfU = hz, halfV = hx, distance = hy },
                new Face { normal = Vector3.down,    u = Vector3.right,   v = Vector3.forward, halfU = hx, halfV = hz, distance = hy }
            };

            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            foreach (Face f in faces)
            {
                int b = verts.Count;
                float[] cu = { -f.halfU, f.halfU, f.halfU, -f.halfU };
                float[] cv = { -f.halfV, -f.halfV, f.halfV, f.halfV };
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(f.normal * f.distance + f.u * cu[i] + f.v * cv[i]);
                    normals.Add(f.normal);
                    // World-scale UVs in metres; materials apply their own tiling.
                    uvs.Add(new Vector2(cu[i] + f.halfU, cv[i] + f.halfV));
                }
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            var mesh = new Mesh { name = "Box_" + key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(false);
            AssetDatabase.AddObjectToAsset(mesh, container);
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>World-space axis-aligned box. Pass mat == null to create a collider-only object.</summary>
        public static GameObject Box(Transform parent, string name, float x0, float x1, float y0, float y1,
            float z0, float z1, Material mat, bool collider = true, bool shadows = true)
        {
            float sx = Mathf.Abs(x1 - x0), sy = Mathf.Abs(y1 - y0), sz = Mathf.Abs(z1 - z0);
            if (sx < 0.0005f || sy < 0.0005f || sz < 0.0005f)
                throw new System.Exception("Degenerate box '" + name + "' size=" + sx + "," + sy + "," + sz);
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            if (mat != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBoxMesh(new Vector3(sx, sy, sz));
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                go.isStatic = true;
            }
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(Q(sx), Q(sy), Q(sz));
            }
            return go;
        }

        public static GameObject OrientedBox(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rotation,
            Material mat, bool collider = false, bool shadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = rotation;
            if (mat != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBoxMesh(size);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                go.isStatic = true;
            }
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(Q(size.x), Q(size.y), Q(size.z));
            }
            return go;
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform t = FindDeep(root.GetChild(i), name);
                if (t != null) return t;
            }
            return null;
        }
    }
}

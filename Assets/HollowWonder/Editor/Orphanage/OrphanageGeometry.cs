using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>
    /// Generates architecture boxes with world-scale (metre based) UVs and stores the
    /// meshes as sub-assets so the saved scene keeps valid references.
    /// </summary>
    public static class OrphanageGeometry
    {
        struct Face
        {
            public Vector3 normal, u, v;
            public float halfU, halfV, distance;
        }

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Mesh container;

        public static void Begin()
        {
            Cache.Clear();
            if (AssetDatabase.LoadAssetAtPath<Object>(OrphanageLayout.MeshAssetPath) != null)
                AssetDatabase.DeleteAsset(OrphanageLayout.MeshAssetPath);

            container = new Mesh { name = "OrphanageGeometry" };
            container.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.CreateAsset(container, OrphanageLayout.MeshAssetPath);
        }

        public static void End()
        {
            EditorUtility.SetDirty(container);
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
                new Face { normal = Vector3.right,   u = Vector3.back,    v = Vector3.up,   halfU = hz, halfV = hy, distance = hx },
                new Face { normal = Vector3.left,    u = Vector3.forward, v = Vector3.up,   halfU = hz, halfV = hy, distance = hx },
                new Face { normal = Vector3.forward, u = Vector3.right,   v = Vector3.up,   halfU = hx, halfV = hy, distance = hz },
                new Face { normal = Vector3.back,    u = Vector3.left,    v = Vector3.up,   halfU = hx, halfV = hy, distance = hz },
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
                    uvs.Add(new Vector2(cu[i] + f.halfU, cv[i] + f.halfV));
                }
                // Quad corners in (u,v) order: bottom-left, bottom-right, top-right, top-left.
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

        public static GameObject WorldBox(Transform parent, string name, Vector3 worldCenter, Vector3 size,
            Material mat, bool collider = false, Quaternion? worldRotation = null)
        {
            GameObject go = NewBoxObject(parent, name, size, mat, collider);
            go.transform.position = worldCenter;
            go.transform.rotation = worldRotation ?? Quaternion.identity;
            return go;
        }

        public static GameObject LocalBox(Transform parent, string name, Vector3 localCenter, Vector3 size,
            Material mat, bool collider = false, Quaternion? localRotation = null)
        {
            GameObject go = NewBoxObject(parent, name, size, mat, collider);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            return go;
        }

        static GameObject NewBoxObject(Transform parent, string name, Vector3 size, Material mat, bool collider)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetBoxMesh(size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(Q(size.x), Q(size.y), Q(size.z));
            }
            go.isStatic = true;
            return go;
        }

        public static GameObject ColliderBox(Transform parent, string name, Vector3 worldCenter, Vector3 size,
            Quaternion? worldRotation = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.transform.rotation = worldRotation ?? Quaternion.identity;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            return go;
        }

        public static GameObject Knob(Transform parent, string name, Vector3 localPosition, float diameter, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }
    }
}

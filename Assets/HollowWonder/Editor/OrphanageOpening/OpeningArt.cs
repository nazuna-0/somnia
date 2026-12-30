using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Material library for the Orphanage opening scene. Everything it writes goes to
    /// Art/OrphanageOpening; source packs are only read. Pack materials whose shader does not
    /// exist in this Built-in project (they would render pink) get a Standard copy here.
    /// </summary>
    public static class OpeningArt
    {
        public const string Root = "Assets/HollowWonder/Art/OrphanageOpening";
        public const string MatDir = Root + "/Materials";
        public const string TexDir = Root + "/Textures";
        public const string MeshDir = Root + "/Meshes";

        static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T Load<T>(string path) where T : Object
        {
            T a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogError("OPENING_MISSING_ASSET|" + typeof(T).Name + "|" + path);
            return a;
        }

        /// <summary>Creates or updates a Standard material owned by this scene.</summary>
        public static Material Mat(string name, Color color, float smoothness, float metallic = 0f,
            Texture main = null, Texture normal = null, float bump = 1f, Vector2? tiling = null)
        {
            EnsureFolder(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Standard");
            m.color = color;
            m.mainTexture = main;
            m.mainTextureScale = tiling ?? Vector2.one;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            Texture n = AsNormal(normal);
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", bump);
            if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A texture usable as a normal map. If the original is imported as colour, a private copy is made.</summary>
        static Texture AsNormal(Texture t)
        {
            if (t == null) return null;
            string src = AssetDatabase.GetAssetPath(t);
            var ti = AssetImporter.GetAtPath(src) as TextureImporter;
            if (ti == null || ti.textureType == TextureImporterType.NormalMap) return t;
            EnsureFolder(TexDir);
            string dst = TexDir + "/" + Path.GetFileNameWithoutExtension(src).Replace(' ', '_') + "_NormalCopy" + Path.GetExtension(src);
            if (AssetDatabase.LoadAssetAtPath<Texture>(dst) == null)
            {
                AssetDatabase.CopyAsset(src, dst);
                var ci = (TextureImporter)AssetImporter.GetAtPath(dst);
                ci.textureType = TextureImporterType.NormalMap;
                ci.maxTextureSize = 2048;
                ci.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture>(dst);
        }

        /// <summary>Sets import options on a texture owned by this scene.</summary>
        public static void SetImport(string path, TextureImporterType type, int border = 0)
        {
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            Vector4 b = Vector4.one * border;
            if (ti.textureType == type && ti.spriteBorder == b) return;
            ti.textureType = type;
            if (type == TextureImporterType.Sprite) { ti.spriteImportMode = SpriteImportMode.Single; ti.spriteBorder = b; ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed; }
            ti.SaveAndReimport();
        }

        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Mode", 3f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
        }

        public static void MakeEmissive(Material m, Color c)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
        }

        public static bool IsBroken(Material m)
        {
            return m == null || m.shader == null || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader";
        }

        static Texture SavedTexture(Material m, params string[] names)
        {
            // Read serialized properties: GetTexture() fails when the material's shader is missing.
            var props = new SerializedObject(m).FindProperty("m_SavedProperties.m_TexEnvs");
            foreach (string n in names)
                for (int i = 0; i < props.arraySize; i++)
                {
                    var e = props.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("first").stringValue != n) continue;
                    var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                    if (t != null) return t;
                }
            return null;
        }

        public static Material Convert(Material src)
        {
            if (src == null) return Mat("OP_Fallback", new Color(0.25f, 0.2f, 0.16f), 0.2f);
            if (converted.TryGetValue(src, out Material done) && done != null) return done;
            Material m;
            if (src.name.StartsWith("Glass") || src.name == "New Material")
            {
                m = Mat("OP_" + src.name.Replace(' ', '_'), new Color(0.55f, 0.62f, 0.66f, 0.22f), 0.85f);
                MakeTransparent(m);
            }
            else
            {
                // The pack is clean and bright; tint it down so it sits in a gloomy, old interior.
                m = Mat("OP_" + src.name.Replace(' ', '_'), new Color(0.80f, 0.76f, 0.70f), 0.22f, 0f,
                    SavedTexture(src, "_BaseColorMap", "_BaseMap", "_MainTex"), SavedTexture(src, "_NormalMap", "_BumpMap"));
            }
            converted[src] = m;
            return m;
        }

        /// <summary>Replaces unusable materials on a scene instance; the source asset is untouched.</summary>
        public static void FixMaterials(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool change = false;
                for (int i = 0; i < ms.Length; i++)
                    if (IsBroken(ms[i])) { ms[i] = Convert(ms[i]); change = true; }
                if (change) r.sharedMaterials = ms;
            }
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>Materials created for Scene 1. All UVs on generated architecture meshes are in metres.</summary>
    public class OrphanageMaterials
    {
        public Material FloorWood;
        public Material FloorUpperWood;
        public Material Plaster;
        public Material WallBacking;
        public Material HallDamask;
        public Material CorridorDamask;
        public Material RedGold;
        public Material DarkGreen;
        public Material LightBlue;
        public Material LightGreen;
        public Material MultiColor;
        public Material TrimDark;
        public Material TrimMahogany;
        public Material PanelInset;
        public Material TrimCream;
        public Material GlassFrosted;
        public Material GlassDim;
        public Material Stone;
        public Material StoneDark;
        public Material StoneFloor;
        public Material Brass;
        public Material FloorEdgeDark;

        const string WallpaperRoot = "Assets/VintageVictorianWallpapersFree/Textures/Wallpapers/";
        const string HallwayRoot = "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/";

        public static OrphanageMaterials Create()
        {
            var m = new OrphanageMaterials();

            m.FloorWood = MakeTextured("M_OH_Floor_Wood", HallwayRoot + "Woodfloor_BC.jpg",
                new Color(0.60f, 0.56f, 0.52f), 0.36f, 0.28f);
            m.FloorUpperWood = MakeTextured("M_OH_Floor_UpperWood", HallwayRoot + "Woodfloor_BC.jpg",
                new Color(0.54f, 0.50f, 0.47f), 0.36f, 0.25f);
            m.Plaster = MakeTextured("M_OH_Plaster", HallwayRoot + "Plaster_BC.jpg",
                new Color(0.62f, 0.63f, 0.66f), 0.34f, 0.06f);
            m.WallBacking = MakePlain("M_OH_WallBacking", new Color(0.28f, 0.29f, 0.31f), 0.05f, 0f);

            m.HallDamask = MakeTextured("M_OH_HallDamask", HallwayRoot + "Wallpaper_BC.jpg",
                new Color(0.55f, 0.57f, 0.62f), 0.28f, 0.10f);
            m.CorridorDamask = MakeTextured("M_OH_CorridorDamask", HallwayRoot + "Wallpaper_BC.jpg",
                new Color(0.52f, 0.54f, 0.58f), 0.32f, 0.10f);

            m.RedGold = MakeTextured("M_OH_Wall_RedGold", WallpaperRoot + "Wallpaper_04_RedGold 1/Wallpaper_04_RedGold_BaseColor.png",
                new Color(0.56f, 0.52f, 0.52f), 0.40f, 0.10f);
            m.DarkGreen = MakeTextured("M_OH_Wall_DarkGreen", WallpaperRoot + "Wallpaper_11_DarkGreen/Wallpaper_11_DarkGreen_BaseColor.png",
                new Color(0.58f, 0.62f, 0.62f), 0.40f, 0.10f);
            m.LightBlue = MakeTextured("M_OH_Wall_LightBlue", WallpaperRoot + "Wallpaper_05_LightBlue/Wallpaper_05_LightBlue_BaseColor.png",
                new Color(0.52f, 0.57f, 0.64f), 0.40f, 0.10f);
            m.LightGreen = MakeTextured("M_OH_Wall_LightGreen", WallpaperRoot + "Wallpaper_12_LightGreen/Wallpaper_12_LightGreen_BaseColor.png",
                new Color(0.52f, 0.58f, 0.56f), 0.40f, 0.10f);
            m.MultiColor = MakeTextured("M_OH_Wall_MultiColor", WallpaperRoot + "Wallpaper_13_MultiColor/Wallpaper_13_MultiColor_BaseColor.png",
                new Color(0.54f, 0.53f, 0.55f), 0.40f, 0.10f);

            m.TrimDark = MakePlain("M_OH_Trim_DarkOak", new Color(0.125f, 0.095f, 0.075f), 0.30f, 0f);
            m.TrimMahogany = MakePlain("M_OH_Trim_Mahogany", new Color(0.195f, 0.115f, 0.08f), 0.36f, 0f);
            m.PanelInset = MakePlain("M_OH_Panel_Inset", new Color(0.10f, 0.072f, 0.058f), 0.28f, 0f);
            m.TrimCream = MakePlain("M_OH_Trim_PaintedCream", new Color(0.58f, 0.58f, 0.57f), 0.22f, 0f);
            m.Brass = MakePlain("M_OH_Brass", new Color(0.42f, 0.34f, 0.19f), 0.68f, 0.72f);
            m.FloorEdgeDark = MakePlain("M_OH_FloorEdgeDark", new Color(0.08f, 0.06f, 0.048f), 0.26f, 0f);

            // Muted cold frosted glass: reads as overcast daylight outside without flooding the rooms.
            m.GlassFrosted = MakePlain("M_OH_Glass_FrostedDaylight", new Color(0.34f, 0.38f, 0.45f), 0.42f, 0f);
            m.GlassFrosted.EnableKeyword("_EMISSION");
            m.GlassFrosted.SetColor("_EmissionColor", new Color(0.085f, 0.105f, 0.145f));
            m.GlassFrosted.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m.GlassFrosted);

            // Even dimmer fanlight glass over the main entrance.
            m.GlassDim = MakePlain("M_OH_Glass_DimFanlight", new Color(0.24f, 0.27f, 0.33f), 0.38f, 0f);
            m.GlassDim.EnableKeyword("_EMISSION");
            m.GlassDim.SetColor("_EmissionColor", new Color(0.045f, 0.060f, 0.085f));
            m.GlassDim.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m.GlassDim);

            // Cold, desaturated stone for the entrance porch and threshold.
            m.Stone = MakePlain("M_OH_Stone_Cold", new Color(0.215f, 0.225f, 0.245f), 0.16f, 0f);
            m.StoneDark = MakePlain("M_OH_Stone_Dark", new Color(0.13f, 0.14f, 0.16f), 0.12f, 0f);
            m.StoneFloor = MakePlain("M_OH_Stone_Floor", new Color(0.18f, 0.19f, 0.21f), 0.24f, 0f);

            AssetDatabase.SaveAssets();
            return m;
        }

        static Material MakeTextured(string name, string texturePath, Color color, float glossiness, float tilesPerMetre)
        {
            Material mat = GetOrCreate(name);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) Debug.LogWarning("OrphanageMaterials: texture missing: " + texturePath);
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(tilesPerMetre, tilesPerMetre);
            mat.mainTextureOffset = Vector2.zero;
            mat.color = tex != null ? color : new Color(color.r * 0.6f, color.g * 0.55f, color.b * 0.5f, 1f);
            mat.SetFloat("_Glossiness", glossiness);
            mat.SetFloat("_Metallic", 0f);
            mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakePlain(string name, Color color, float glossiness, float metallic)
        {
            Material mat = GetOrCreate(name);
            mat.mainTexture = null;
            mat.mainTextureScale = Vector2.one;
            mat.color = color;
            mat.SetFloat("_Glossiness", glossiness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material GetOrCreate(string name)
        {
            string path = OrphanageLayout.MaterialFolder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                mat.name = name;
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        public static Material CreateLightBeamMaterial()
        {
            string path = OrphanageLayout.MaterialFolder + "/M_OH_LightBeam.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("HollowWonder/LightBeamAdditive");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                mat.name = "M_OH_LightBeam";
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Tint", new Color(0.74f, 0.84f, 1f, 1f));
            mat.SetFloat("_Intensity", 0.55f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void EnsureFolders()
        {
            EnsureFolder("Assets/HollowWonder");
            EnsureFolder(OrphanageLayout.RootFolder);
            EnsureFolder(OrphanageLayout.MaterialFolder);
            EnsureFolder(OrphanageLayout.GeneratedFolder);
            EnsureFolder(OrphanageLayout.AnimationsFolder);
            EnsureFolder("Assets/Scenes");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int lastSlash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, lastSlash));
            AssetDatabase.CreateFolder(path.Substring(0, lastSlash), path.Substring(lastSlash + 1));
        }
    }
}

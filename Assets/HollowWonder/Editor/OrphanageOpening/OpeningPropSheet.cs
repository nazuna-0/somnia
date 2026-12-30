using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>Renders candidate props (front and back) in an unsaved scratch scene and logs their sizes.</summary>
    public static class OpeningPropSheet
    {
        const string A = "Assets/Abandoned_Asylum/Prefabs/", Z = "Assets/Scene 1/assets/ZNS3D/Prefabs/", X = "Assets/Scene 1/assets/mixed/";
        static readonly string[] Props =
        {
            X + "iron_bed.fbx", A + "BedFeather.prefab", A + "Mattress.prefab", A + "Pillow.prefab", "Assets/Dnk_Dev/HospitalHorrorPack/Prefab/P_BedBedding.prefab",
            A + "Cupboard.prefab", X + "model 1.fbx", X + "model.fbx", X + "005_BookShelf_low.fbx", X + "Vintage Rugs.fbx", X + "buchset_artstation.fbx",
            A + "Table_Bed.prefab", A + "MirrorShelf.prefab", A + "Lamp.prefab", A + "Chandelier.prefab", A + "MainDoor.prefab", A + "Door_V1.prefab", A + "LampWall.prefab",
            A + "Bench.prefab", A + "ChairLeather.prefab", A + "Statue.prefab", A + "Window.prefab", A + "Window_DayRoom.prefab", A + "Antlers.prefab",
            Z + "curtain_1.prefab", Z + "curtain_2.prefab", Z + "painting_1.prefab", Z + "painting_2.prefab", Z + "painting_3.prefab", Z + "painting_4.prefab", Z + "painting_5.prefab", Z + "painting_6.prefab",
            Z + "photo_1.prefab", Z + "photo_2.prefab", Z + "photo_4.prefab", Z + "photo_frame_desk.prefab", Z + "clock_wall.prefab", Z + "bookshelf.prefab", Z + "light_desk.prefab", Z + "light_tall.prefab", Z + "antique_light.prefab",
            Z + "vase_1.prefab", Z + "vase_2.prefab", Z + "tea_table 1.prefab", Z + "tv_desk.prefab", Z + "sofa_small.prefab", Z + "carpet_1.prefab", Z + "carpet_2.prefab", Z + "carpet_3.prefab", Z + "wall_with_one_window.prefab", Z + "wall_with_small_door.prefab", Z + "book_3.prefab", Z + "ceramic_teapot.prefab",
            X + "vintage-double-wooden-doors-4096px2/source/Asylum Entrance Doors.fbx", X + "door-wooden-old-9mb/source/Door_-Wooden_-Old_-_8MB.fbx", X + "voodoo-doll/source/Doll(stab).fbx", X + "DollHouse_Max_01.FBX",
            "Assets/Scene 1/assets/antique-chandelier/source/model.fbx", X + "modular-wooden-stairs-game-ready-asset/source/SM_ModularWoodenStairs_com.fbx", "Assets/Scene 1/assets/the-bathroom-free/source/Old House scene.fbx",
        };

        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable("HW_OUT");
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * 0.45f;
            var sun = new GameObject("s").AddComponent<Light>();
            sun.type = LightType.Directional;
            var cam = new GameObject("c").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.34f, 0.38f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 5000f;
            var rt = new RenderTexture(300, 260, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var sheet = new Texture2D(600, 260, TextureFormat.RGB24, false);
            for (int n = 0; n < Props.Length; n++)
            {
                var asset = OpeningArt.Load<GameObject>(Props[n]);
                if (asset == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.transform.position = Vector3.zero;
                foreach (Light l in go.GetComponentsInChildren<Light>()) l.enabled = false;
                OpeningArt.FixMaterials(go);
                Bounds b = OpeningArt.BoundsOf(go);
                string mats = "";
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                    foreach (Material m in r.sharedMaterials)
                    {
                        string s = m == null ? "NULL" : m.name + "(" + (m.mainTexture ? m.mainTexture.name : "-") + ")";
                        if (!mats.Contains(s)) mats += s + " ";
                    }
                Debug.Log($"PROP|{n:00}|{Props[n]}|size={b.size.ToString("F2")}|min={b.min.ToString("F2")}|rot={go.transform.eulerAngles}|colliders={go.GetComponentsInChildren<Collider>().Length}|{mats}");
                if (go.transform.childCount > 0 && go.GetComponentsInChildren<Renderer>().Length < 45)
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                        Debug.Log($"PART|{n:00}|{r.name}|c={r.bounds.center.ToString("F2")}|s={r.bounds.size.ToString("F2")}");
                for (int v = 0; v < 2; v++)
                {
                    Vector3 d = Quaternion.Euler(0, v * 180f, 0) * new Vector3(0.45f, 0.4f, -1f).normalized;
                    cam.transform.position = b.center + d * b.extents.magnitude / Mathf.Sin(15f * Mathf.Deg2Rad) * 0.95f;
                    cam.transform.LookAt(b.center);
                    sun.transform.rotation = cam.transform.rotation * Quaternion.Euler(20, 30, 0);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, 300, 260), v * 300, 0);
                }
                File.WriteAllBytes(Path.Combine(dir, n.ToString("00") + ".png"), sheet.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("PROP_DONE");
        }
    }
}

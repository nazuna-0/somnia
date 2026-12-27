using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>Dev utility: renders preview shots of Scene 1 and EnemyTest into _backup.</summary>
    public static class OrphanagePreviewRenderer
    {
        const string OutDir = "_backup/scene1_previews";
        const string EnemyOutDir = "_backup/enemytest_previews";
        const int Width = 1280;
        const int Height = 720;

        public static void RenderPreviews()
        {
            RenderScene1();
        }

        public static void RenderAll()
        {
            RenderScene1();
            RenderEnemyTest();
        }

        static Camera MakePreviewCamera()
        {
            var camGO = new GameObject("PreviewCamera_TEMP");
            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
            return cam;
        }

        static void RenderScene1()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(OrphanageLayout.ScenePath, OpenSceneMode.Single);
            Camera cam = MakePreviewCamera();

            // Main Hall (darkened, reduced windows, closed grand entrance and closed hall double doors).
            Shot(cam, OutDir, "hall_from_sw_to_stairs", new Vector3(-10.2f, 1.75f, -5.9f), new Vector3(-0.8f, 2.7f, 0.4f));
            Shot(cam, OutDir, "hall_from_ne_to_westwindows", new Vector3(-1.0f, 1.75f, 5.6f), new Vector3(-10.5f, 2.6f, -1.2f));
            Shot(cam, OutDir, "hall_toward_ceiling", new Vector3(-8.8f, 1.8f, 0f), new Vector3(-5.2f, 6.4f, 0f));
            Shot(cam, OutDir, "hall_spawn_player_camera", new Vector3(-9.2f, 2.15f, -2.6f), new Vector3(-4.8f, 1.35f, -2.6f));
            Shot(cam, OutDir, "hall_player_front", new Vector3(-1.6f, 1.55f, -2.3f), new Vector3(-5.2f, 1.05f, -2.6f));
            Shot(cam, OutDir, "hall_south_window", new Vector3(-6.4f, 2.3f, 0.8f), new Vector3(-5.8f, 2.8f, -7.6f));
            Shot(cam, OutDir, "hall_west_entrance_windows", new Vector3(-0.6f, 1.9f, 0.0f), new Vector3(-11.7f, 2.5f, 0f));
            Shot(cam, OutDir, "hall_double_doors_closed", new Vector3(-4.6f, 1.8f, 0.0f), new Vector3(0.1f, 1.5f, 0.2f));
            Shot(cam, OutDir, "main_entrance_closed_hall", new Vector3(-7.4f, 1.75f, 0.0f), new Vector3(-11.7f, 1.9f, 0f));
            Shot(cam, OutDir, "main_entrance_detail_closed", new Vector3(-8.6f, 1.6f, -1.9f), new Vector3(-11.7f, 1.95f, 0f));

            // Staircase.
            Shot(cam, OutDir, "stairs_from_hall", new Vector3(-5.4f, 1.75f, -3.8f), new Vector3(-0.9f, 2.2f, -2.6f));
            Shot(cam, OutDir, "stairs_mid_flight", new Vector3(-0.95f, 2.45f, -4.3f), new Vector3(-0.95f, 4.35f, -0.6f));
            Shot(cam, OutDir, "landing_from_stair_top", new Vector3(-0.95f, 5.40f, -1.3f), new Vector3(-0.35f, 4.85f, 0.9f));

            // Ground corridor and rooms.
            Shot(cam, OutDir, "ground_corridor_west_end", new Vector3(0.65f, 1.60f, 0f), new Vector3(10.5f, 1.35f, 0f));
            Shot(cam, OutDir, "ground_corridor_east_end", new Vector3(10.9f, 1.60f, 0f), new Vector3(0.4f, 1.35f, 0f));
            Shot(cam, OutDir, "ground_parlour", new Vector3(3.01f, 1.65f, -1.55f), new Vector3(3.0f, 1.25f, -6.5f));
            Shot(cam, OutDir, "ground_refectory", new Vector3(9.25f, 1.65f, -1.55f), new Vector3(9.2f, 1.25f, -6.5f));
            Shot(cam, OutDir, "ground_kitchen", new Vector3(3.01f, 1.65f, 1.55f), new Vector3(3.0f, 1.25f, 6.5f));
            Shot(cam, OutDir, "ground_washroom", new Vector3(9.25f, 1.65f, 1.55f), new Vector3(9.2f, 1.25f, 6.5f));

            // Upper floor.
            Shot(cam, OutDir, "upper_corridor_west_end", new Vector3(0.55f, 5.45f, 0.5f), new Vector3(10.5f, 5.2f, 0.5f));
            Shot(cam, OutDir, "upper_corridor_east_end", new Vector3(10.9f, 5.45f, 0.5f), new Vector3(0.4f, 5.2f, 0.5f));
            Shot(cam, OutDir, "upper_infirmary", new Vector3(3.01f, 5.50f, -1.25f), new Vector3(3.0f, 5.05f, -6.5f));
            Shot(cam, OutDir, "upper_matron", new Vector3(9.25f, 5.50f, -1.25f), new Vector3(9.2f, 5.05f, -6.5f));
            Shot(cam, OutDir, "upper_girls", new Vector3(3.01f, 5.50f, 2.25f), new Vector3(3.0f, 5.05f, 6.5f));
            Shot(cam, OutDir, "upper_boys", new Vector3(9.25f, 5.50f, 2.25f), new Vector3(9.2f, 5.05f, 6.5f));

            // Details (closed doors).
            Shot(cam, OutDir, "window_hall_south", new Vector3(-5.8f, 2.6f, -3.4f), new Vector3(-5.8f, 2.9f, -7.6f));
            Shot(cam, OutDir, "door_parlour", new Vector3(3.01f, 1.45f, 0.9f), new Vector3(3.01f, 1.35f, -1.7f));

            // Exterior porch seen from outside the building (closed entrance).
            Shot(cam, OutDir, "porch_exterior_closed", new Vector3(-19.0f, 2.4f, 4.8f), new Vector3(-12.2f, 2.6f, 0f));

            // Open every door in memory (never saved) to preview the open hinges and clear openings.
            foreach (InteractiveDoor door in Object.FindObjectsOfType<InteractiveDoor>())
                door.SetOpenImmediate(true);

            Shot(cam, OutDir, "main_entrance_open_from_hall", new Vector3(-7.6f, 1.7f, 1.5f), new Vector3(-12.6f, 2.15f, 0f));
            Shot(cam, OutDir, "main_entrance_open_front", new Vector3(-8.9f, 1.6f, 0f), new Vector3(-11.9f, 1.7f, 0f));
            Shot(cam, OutDir, "porch_inside_to_open_door", new Vector3(-13.7f, 1.65f, 0.85f), new Vector3(-11.6f, 1.8f, 0f));
            Shot(cam, OutDir, "porch_exterior_open", new Vector3(-19.0f, 2.4f, 4.8f), new Vector3(-12.2f, 2.6f, 0f));
            Shot(cam, OutDir, "hall_double_doors_open_to_corridor", new Vector3(-4.4f, 1.75f, 0.0f), new Vector3(3.0f, 1.45f, 0f));
            Shot(cam, OutDir, "hall_double_doors_open_closeup", new Vector3(-1.8f, 1.55f, -1.2f), new Vector3(0.4f, 1.4f, 0.1f));
            Shot(cam, OutDir, "door_parlour_open", new Vector3(3.01f, 1.55f, 0.25f), new Vector3(3.01f, 1.25f, -2.4f));
            Shot(cam, OutDir, "door_kitchen_open", new Vector3(3.01f, 1.55f, -0.25f), new Vector3(3.01f, 1.25f, 2.4f));
            Shot(cam, OutDir, "upper_corridor_doors_open", new Vector3(0.7f, 5.45f, 0.5f), new Vector3(10.5f, 5.2f, 0.5f));
            Shot(cam, OutDir, "upper_door_girls_open", new Vector3(3.01f, 5.40f, 0.4f), new Vector3(3.01f, 5.05f, 2.6f));

            foreach (InteractiveDoor door in Object.FindObjectsOfType<InteractiveDoor>())
                door.SetOpenImmediate(false);

            Object.DestroyImmediate(cam.gameObject);
            Debug.Log("ORPHANAGE_PREVIEWS|done");
        }

        static void RenderEnemyTest()
        {
            const string scenePath = "Assets/Scenes/EnemyTest.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning("ORPHANAGE_PREVIEWS|enemytest missing|" + scenePath);
                return;
            }
            Directory.CreateDirectory(EnemyOutDir);
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = MakePreviewCamera();

            GameObject enemy = GameObject.Find("Enemy");
            Vector3 p = enemy != null ? enemy.transform.position : new Vector3(-3f, 0f, -3f);
            Shot(cam, EnemyOutDir, "enemy_scene_overview", new Vector3(0f, 3.2f, -7.5f), new Vector3(0f, 1.0f, 0f));
            Shot(cam, EnemyOutDir, "enemy_rabbit_front", p + new Vector3(0.9f, 1.25f, 3.0f), p + new Vector3(0f, 0.95f, 0f));
            Shot(cam, EnemyOutDir, "enemy_rabbit_front_other", p + new Vector3(-0.9f, 1.25f, 3.0f), p + new Vector3(0f, 0.95f, 0f));
            Shot(cam, EnemyOutDir, "enemy_rabbit_side", p + new Vector3(3.0f, 1.2f, 0.0f), p + new Vector3(0f, 0.9f, 0f));
            Shot(cam, EnemyOutDir, "enemy_rabbit_back_three_quarter", p + new Vector3(2.2f, 1.6f, -2.8f), p + new Vector3(0f, 0.9f, 0f));
            Shot(cam, EnemyOutDir, "enemy_rabbit_closeup", p + new Vector3(0.55f, 1.35f, 1.7f), p + new Vector3(0f, 1.1f, 0f));

            Object.DestroyImmediate(cam.gameObject);
            Debug.Log("ORPHANAGE_PREVIEWS|enemytest_done");
        }

        static void Shot(Camera cam, string outDir, string name, Vector3 position, Vector3 lookAt)
        {
            cam.transform.position = position;
            cam.transform.LookAt(lookAt);

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();

            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();

            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("ORPHANAGE_SHOT|" + name);
        }
    }
}

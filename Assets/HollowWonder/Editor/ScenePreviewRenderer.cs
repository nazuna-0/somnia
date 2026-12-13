using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dev utility: opens the saved AsylumDemo scene and renders eye-level shots of
/// each room into _backup/room_previews for visual verification. Never saves the scene.
/// </summary>
public static class ScenePreviewRenderer
{
    const string ScenePath = "Assets/Scenes/AsylumDemo.unity";
    const string OutDir = "_backup/room_previews";
    const int Width = 1280;
    const int Height = 720;

    public static void RenderRooms()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var camGO = new GameObject("PreviewCamera_TEMP");
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);

        // Reception: bench + cupboard on the west side, table + chair on the east.
        Shot(cam, "reception_from_south", new Vector3(0.0f, 1.65f, -3.4f), new Vector3(0.0f, 1.0f, 2.0f));
        Shot(cam, "reception_west_side", new Vector3(2.3f, 1.65f, 1.3f), new Vector3(-3.4f, 0.7f, 0.0f));
        Shot(cam, "reception_east_side", new Vector3(-2.3f, 1.65f, 0.7f), new Vector3(3.3f, 0.6f, -1.4f));

        // Ward: beds on the side walls, rack / table / cupboard at the north end.
        Shot(cam, "ward_from_south", new Vector3(0.0f, 1.65f, 7.5f), new Vector3(0.0f, 1.0f, 13.5f));
        Shot(cam, "ward_from_north", new Vector3(0.0f, 1.65f, 15.4f), new Vector3(0.0f, 1.0f, 9.0f));
        Shot(cam, "ward_enemy_spawn", new Vector3(0.35f, 1.6f, 7.35f), new Vector3(-1.2f, 0.9f, 8.7f));
        Shot(cam, "enemy_closeup", new Vector3(0.05f, 1.5f, 10.2f), new Vector3(-1.2f, 0.85f, 8.7f));

        // Treatment: stretchers, trolley, rack, sink and cupboards.
        Shot(cam, "treatment_from_south", new Vector3(0.0f, 1.65f, 19.6f), new Vector3(0.0f, 0.9f, 24.5f));
        Shot(cam, "treatment_from_north", new Vector3(0.0f, 1.65f, 26.4f), new Vector3(0.0f, 0.9f, 21.5f));

        // Victorian hallways: runner, panelling, sconces and open doors.
        Shot(cam, "hall1_from_reception", new Vector3(0.0f, 1.6f, 4.35f), new Vector3(0.0f, 1.25f, 6.9f));
        Shot(cam, "hall1_from_ward", new Vector3(0.0f, 1.6f, 6.65f), new Vector3(0.0f, 1.25f, 4.1f));
        Shot(cam, "hall1_bench_closeup", new Vector3(0.45f, 1.45f, 5.5f), new Vector3(-0.85f, 1.1f, 5.2f));
        Shot(cam, "hall2_from_ward", new Vector3(0.0f, 1.6f, 16.35f), new Vector3(0.0f, 1.25f, 18.9f));
        Shot(cam, "hall2_from_treatment", new Vector3(0.0f, 1.6f, 18.65f), new Vector3(0.0f, 1.25f, 16.1f));
        Shot(cam, "reception_door_open", new Vector3(1.2f, 1.55f, 2.6f), new Vector3(0.2f, 1.2f, 4.15f));

        // Close-ups for the items whose front is not obvious from a wide shot.
        Shot(cam, "sink_closeup", new Vector3(-1.4f, 1.4f, 25.8f), new Vector3(-3.4f, 0.7f, 25.8f));
        Shot(cam, "bench_closeup", new Vector3(-1.6f, 1.5f, -1.2f), new Vector3(-3.75f, 0.5f, -1.2f));
        Shot(cam, "chair_table_closeup", new Vector3(1.5f, 1.6f, -2.4f), new Vector3(3.0f, 0.5f, -1.1f));

        Object.DestroyImmediate(camGO);
        Debug.Log("ROOMSHOTS|done");
    }

    /// <summary>Dev utility: renders the minimal EnemyTest scene for visual proof.</summary>
    public static void RenderEnemyTest()
    {
        string outDir = "_backup/room_previews";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene("Assets/Scenes/EnemyTest.unity", OpenSceneMode.Single);

        var camGO = new GameObject("PreviewCamera_TEMP");
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);

        var lightGO = new GameObject("PreviewLight_TEMP");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Shot(cam, "enemytest_overview", new Vector3(9f, 7f, -9f), new Vector3(0f, 0.8f, 0f));
        Shot(cam, "enemytest_enemy", new Vector3(0.6f, 2.3f, -7.2f), new Vector3(-3f, 0.85f, -3f));

        Object.DestroyImmediate(lightGO);
        Object.DestroyImmediate(camGO);
        Debug.Log("ENEMYSHOT|done");
    }

    static void Shot(Camera cam, string name, Vector3 position, Vector3 lookAt)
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

        File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("ROOMSHOT|" + name);
    }
}

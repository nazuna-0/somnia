using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dev utility: renders each furniture prefab from all four sides into
/// _backup/prop_previews so front/back orientation can be checked visually.
/// Red marker = local +Z, blue marker = local +X.
/// Montage layout: top-left from +Z, top-right from -Z,
/// bottom-left from +X, bottom-right from -X.
/// </summary>
public static class PropPreviewRenderer
{
    const string PrefabFolder = "Assets/Abandoned_Asylum/Prefabs/";
    const string OutDir = "_backup/prop_previews";
    const int Size = 512;

    static readonly string[] Prefabs =
    {
        "Door_V1", "Door_V2", "Door_V3", "DoorD_V1", "DoorD_V2", "MainDoor",
        "LampWall", "PosterHuman", "WindowHall", "Carpet", "Bench", "WheelChair",
        "TableSmall"
    };

    public static void RenderAll()
    {
        Directory.CreateDirectory(OutDir);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var sunGO = new GameObject("Sun");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sunGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var fillGO = new GameObject("Fill");
        var fill = fillGO.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.6f;
        fillGO.transform.rotation = Quaternion.Euler(25f, 150f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.38f, 0.38f, 0.40f);

        var camGO = new GameObject("PreviewCam");
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        cam.fieldOfView = 35f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 500f;

        foreach (string name in Prefabs)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
            if (asset == null)
            {
                Debug.LogWarning("PREVIEW|missing|" + name);
                continue;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;

            if (!TryGetBounds(go, out Bounds b))
            {
                Debug.LogWarning("PREVIEW|no bounds|" + name);
                Object.DestroyImmediate(go);
                continue;
            }

            float r = Mathf.Max(0.25f, b.extents.magnitude);
            GameObject markZ = MakeMarker("MarkerZ", new Color(0.95f, 0.15f, 0.15f), r * 0.06f);
            GameObject markX = MakeMarker("MarkerX", new Color(0.2f, 0.45f, 1f), r * 0.06f);
            markZ.transform.position = new Vector3(b.center.x, b.min.y + 0.01f, b.center.z + r * 1.15f);
            markX.transform.position = new Vector3(b.center.x + r * 1.15f, b.min.y + 0.01f, b.center.z);

            TextMesh labelZ = MakeLabel("LabelZ", "Z+", new Color(1f, 0.2f, 0.2f), r * 0.035f);
            TextMesh labelX = MakeLabel("LabelX", "X+", new Color(0.35f, 0.6f, 1f), r * 0.035f);
            labelZ.transform.position = new Vector3(b.center.x, b.max.y + r * 0.30f, b.center.z + r * 1.25f);
            labelX.transform.position = new Vector3(b.center.x + r * 1.25f, b.max.y + r * 0.30f, b.center.z);

            var montage = new Texture2D(Size * 2, Size * 2, TextureFormat.RGB24, false);
            Vector3[] camDirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            float dist = r / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.12f;

            Debug.Log(string.Format(
                "PREVIEW_SIZE|{0}|size=({1:F3},{2:F3},{3:F3})|min=({4:F3},{5:F3},{6:F3})|max=({7:F3},{8:F3},{9:F3})",
                name, b.size.x, b.size.y, b.size.z,
                b.min.x, b.min.y, b.min.z, b.max.x, b.max.y, b.max.z));

            foreach (Light l in go.GetComponentsInChildren<Light>())
            {
                Debug.Log(string.Format(
                    "PREVIEW_LIGHT|{0}|type={1}|range={2:F2}|intensity={3:F2}|localPos=({4:F2},{5:F2},{6:F2})",
                    name, l.type, l.range, l.intensity,
                    l.transform.position.x, l.transform.position.y, l.transform.position.z));
            }

            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = b.center + camDirs[i] * dist + Vector3.up * dist * 0.22f;
                cam.transform.position = pos;
                cam.transform.LookAt(b.center);
                labelZ.transform.rotation = cam.transform.rotation;
                labelX.transform.rotation = cam.transform.rotation;
                Texture2D shot = Render(cam);
                int ox = (i % 2) * Size;
                int oy = (1 - i / 2) * Size;
                montage.SetPixels(ox, oy, Size, Size, shot.GetPixels());
                Object.DestroyImmediate(shot);
            }

            montage.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), montage.EncodeToPNG());
            Object.DestroyImmediate(montage);

            LogHierarchy(go, name);

            Object.DestroyImmediate(labelZ.gameObject);
            Object.DestroyImmediate(labelX.gameObject);
            Object.DestroyImmediate(markZ);
            Object.DestroyImmediate(markX);
            Object.DestroyImmediate(go);
            Debug.Log("PREVIEW|saved|" + name);
        }
    }

    static Texture2D Render(Camera cam)
    {
        var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        return tex;
    }

    static GameObject MakeMarker(string name, Color color, float scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = Vector3.one * Mathf.Max(0.02f, scale);

        var mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = color;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static TextMesh MakeLabel(string name, string text, Color color, float size)
    {
        var go = new GameObject(name);
        var label = go.AddComponent<TextMesh>();
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 96;
        label.characterSize = Mathf.Max(0.05f, size);
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        return label;
    }

    static void LogHierarchy(GameObject root, string prefabName)
    {
        var names = new List<string>();
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
        {
            if (t == root.transform) continue;
            names.Add(t.name);
            if (names.Count >= 12) break;
        }

        Debug.Log("PREVIEW_HIER|" + prefabName + "|" + string.Join(",", names));
    }

    static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds(root.transform.position, Vector3.zero);
        bool has = false;

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            Bounds local;
            if (r is SkinnedMeshRenderer skinned)
            {
                local = skinned.localBounds;
            }
            else
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                local = filter.sharedMesh.bounds;
            }

            Matrix4x4 m = r.transform.localToWorldMatrix;
            Vector3 c = local.center;
            Vector3 e = local.extents;

            for (int i = 0; i < 8; i++)
            {
                Vector3 world = m.MultiplyPoint3x4(c + new Vector3(
                    (i & 1) == 0 ? -e.x : e.x,
                    (i & 2) == 0 ? -e.y : e.y,
                    (i & 4) == 0 ? -e.z : e.z));

                if (!has) { bounds = new Bounds(world, Vector3.zero); has = true; }
                else bounds.Encapsulate(world);
            }
        }

        return has;
    }
}

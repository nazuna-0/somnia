using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Assets/Scenes/EnemyTest.unity: a flat plane, one dark red capsule
/// enemy with EnemyAI, and four patrol waypoints. It deliberately contains no
/// asylum geometry, furniture, Alice or camera so patrol behaviour can be
/// tested in isolation.
/// </summary>
public static class EnemyTestBuilder
{
    const string ScenePath = "Assets/Scenes/EnemyTest.unity";
    const string MaterialFolder = "Assets/HollowWonder/Materials";

    [MenuItem("Hollow Wonder/Build Enemy Test Scene")]
    public static void BuildFromMenu()
    {
        bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        if (exists && !EditorUtility.DisplayDialog(
                "Rebuild enemy test scene?",
                ScenePath + " already exists and will be overwritten.\n\nNo other scene or asset is modified.",
                "Rebuild", "Cancel"))
            return;

        Build();
    }

    /// <summary>Entry point for Unity batch mode.</summary>
    public static void BuildFromCommandLine()
    {
        Build();
    }

    static void Build()
    {
        EnsureFolder("Assets/Scenes");

        Material enemyMat = AsylumDemoBuilder.MakePlainMaterial(
            "M_Enemy_Prototype", new Color(0.38f, 0.03f, 0.03f), 0.18f);
        Material planeMat = AsylumDemoBuilder.MakePlainMaterial(
            "M_Test_Plane", new Color(0.55f, 0.55f, 0.55f), 0.05f);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "TestPlane";
        plane.transform.position = Vector3.zero;
        plane.transform.rotation = Quaternion.identity;
        plane.transform.localScale = new Vector3(2f, 1f, 2f); // 20 x 20 m
        plane.GetComponent<MeshRenderer>().sharedMaterial = planeMat;

        var routeGO = new GameObject("PatrolRoute");
        var route = routeGO.AddComponent<EnemyPatrolRoute>();

        Vector3[] points =
        {
            new Vector3(-3f, 0f, -3f),
            new Vector3(-3f, 0f, 3f),
            new Vector3(3f, 0f, 3f),
            new Vector3(3f, 0f, -3f)
        };

        AsylumDemoBuilder.CreateWaypoints(routeGO.transform, route, points);
        AsylumDemoBuilder.CreateEnemyObject(routeGO.transform, route, points[0], enemyMat, 0);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log("EnemyTestBuilder: enemy test scene built at " + ScenePath +
            " (plane, capsule enemy, 4 waypoints; no target, camera or lights)");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int lastSlash = path.LastIndexOf('/');
        string parent = path.Substring(0, lastSlash);
        string leaf = path.Substring(lastSlash + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
            EditorBuildSettings.scenes);
        foreach (var s in scenes)
            if (s.path == path) return;

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

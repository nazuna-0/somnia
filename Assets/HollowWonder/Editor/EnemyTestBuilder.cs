using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Assets/Scenes/EnemyTest.unity: a flat plane, the supplied White Rabbit as the
/// enemy visual with EnemyAI (patrol / chase / return), and four patrol waypoints.
/// The Enemy root keeps its CharacterController and gameplay values; only the red
/// capsule placeholder is replaced. The rabbit's supplied DAE embeds a single Humanoid
/// clip ("Take 001"); Idle/Walk/Run states reuse it with different playback speeds and a
/// small procedural hop accent because no walk/run clips were supplied and no external
/// assets are imported.
/// </summary>
public static class EnemyTestBuilder
{
    const string ScenePath = "Assets/Scenes/EnemyTest.unity";
    const string AnimationsFolder = "Assets/HollowWonder/Animations";
    const string RabbitControllerPath = AnimationsFolder + "/AC_WhiteRabbit.controller";
    const string RabbitModelPath =
        "Assets/Scene 1/assets/PC _ Computer - Alice_ Madness Returns - Non-Playable Characters - White Rabbit/White Rabbit/White Rabbit.dae";
    const string RabbitClipName = "Take 001";
    const float RabbitTargetHeight = 1.70f;

    public const string MissingAnimationsNote =
        "Supplied White Rabbit DAE embeds one Humanoid clip 'Take 001' (4.04 s, 130 muscle curves, mostly head/ear/arm gestures). " +
        "No walk, run or attack clips were supplied. Idle/Walk/Run states reuse 'Take 001' at different speeds with a procedural hop accent (RabbitHopMotion). " +
        "No external assets were imported.";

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
        EnsureFolder("Assets/HollowWonder");
        EnsureFolder(AnimationsFolder);

        ConfigureRabbitImport();
        AnimationClip rabbitClip = LoadRabbitClip();
        AnimatorController controller = BuildRabbitController(rabbitClip);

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
        GameObject enemy = CreateRabbitEnemy(routeGO.transform, route, points[0], controller);

        // Main Camera so the scene is visible when Play is pressed
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.transform.position = new Vector3(0f, 3.2f, -7.5f);
        cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));

        // Directional light for basic visibility
        var lightGO = new GameObject("Directional Light");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.0f;
        light.color = Color.white;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(45f, 45f, 0f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();

        Animator animator = enemy.GetComponentInChildren<Animator>();
        Debug.Log("ENEMYTEST_BUILD|saved=" + ScenePath +
                  "|enemyPos=" + enemy.transform.position.ToString("F2") +
                  "|visual=WhiteRabbit|skinnedMeshes=" + enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length +
                  "|capsuleVisual=" + (enemy.GetComponentInChildren<MeshRenderer>(true) != null &&
                                       enemy.GetComponentInChildren<MeshRenderer>(true).GetComponent<MeshFilter>() != null &&
                                       enemy.GetComponentInChildren<MeshFilter>(true).sharedMesh != null &&
                                       enemy.GetComponentInChildren<MeshFilter>(true).sharedMesh.name == "Capsule") +
                  "|animator=" + (animator != null && animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "none") +
                  "|avatar=" + (animator != null && animator.avatar != null ? animator.avatar.name : "none") +
                  "|clip=" + (rabbitClip != null ? rabbitClip.name + "(" + rabbitClip.length.ToString("F2") + "s)" : "missing") +
                  "|note=" + MissingAnimationsNote);
    }

    static GameObject CreateRabbitEnemy(Transform parent, EnemyPatrolRoute route, Vector3 position, AnimatorController controller)
    {
        var enemy = new GameObject("Enemy");
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = position;

        var cc = enemy.AddComponent<CharacterController>();
        cc.height = 1.7f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.85f, 0f);
        cc.slopeLimit = 45f;
        cc.stepOffset = 0.3f;

        // Visual wrapper carries the procedural hop/lean, keeping the model's Animator at
        // the actual skeleton root so Humanoid retargeting uses the imported Avatar.
        var visual = new GameObject("EnemyVisual");
        visual.transform.SetParent(enemy.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(RabbitModelPath);
        if (model == null)
            throw new System.InvalidOperationException("White Rabbit model not found at " + RabbitModelPath);

        var rabbit = (GameObject)PrefabUtility.InstantiatePrefab(model);
        rabbit.name = "WhiteRabbit";
        rabbit.transform.SetParent(visual.transform, false);
        rabbit.transform.localPosition = Vector3.zero;
        // The DAE is authored Z-up: rotate -90 deg about X so its standing axis becomes +Y.
        rabbit.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        rabbit.transform.localScale = Vector3.one;

        foreach (Collider c in rabbit.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        foreach (Light l in rabbit.GetComponentsInChildren<Light>(true))
            Object.DestroyImmediate(l);
        foreach (Camera c in rabbit.GetComponentsInChildren<Camera>(true))
            Object.DestroyImmediate(c);
        foreach (AudioListener a in rabbit.GetComponentsInChildren<AudioListener>(true))
            Object.DestroyImmediate(a);

        Animator animator = rabbit.GetComponent<Animator>();
        foreach (Animator extra in rabbit.GetComponentsInChildren<Animator>(true))
            if (extra != animator) Object.DestroyImmediate(extra);
        if (animator == null) animator = rabbit.AddComponent<Animator>();
        animator.avatar = LoadRabbitAvatar();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Measure the rotated, unscaled rendered bounds relative to the enemy position.
        Physics.SyncTransforms();
        if (!TryGetRenderedBounds(rabbit, out Bounds rawBounds))
            throw new System.InvalidOperationException("Could not measure White Rabbit skinned geometry.");

        float measuredHeight = Mathf.Max(0.01f, rawBounds.size.y);
        float scale = RabbitTargetHeight / measuredHeight;
        Vector3 relCenter = rawBounds.center - enemy.transform.position;
        // Stand the feet on the floor and centre the body footprint on the CharacterController.
        Vector3 localOffset = new Vector3(-relCenter.x * scale, -rawBounds.min.y * scale + enemy.transform.position.y,
            -relCenter.z * scale);

        rabbit.transform.localScale = Vector3.one * scale;
        rabbit.transform.localPosition = localOffset;
        Physics.SyncTransforms();

        Bounds finalBounds = new Bounds();
        bool hasFinal = false;
        foreach (Renderer r in rabbit.GetComponentsInChildren<Renderer>(true))
        {
            if (!hasFinal) { finalBounds = r.bounds; hasFinal = true; }
            else finalBounds.Encapsulate(r.bounds);
        }

        string materialInfo = "";
        foreach (Renderer r in rabbit.GetComponentsInChildren<Renderer>(true))
        {
            Material mat = r.sharedMaterial;
            materialInfo = (mat != null ? mat.name : "null") + "|shader=" + (mat != null && mat.shader != null ? mat.shader.name : "null") +
                           "|tex=" + (mat != null && mat.HasProperty("_MainTex") && mat.mainTexture != null ? mat.mainTexture.name : "null");
            break;
        }
        Debug.Log("ENEMYTEST_RABBIT|rawHeight=" + measuredHeight.ToString("F3") + "|scale=" + scale.ToString("F5") +
                  "|height=" + finalBounds.size.y.ToString("F3") + "|minY=" + finalBounds.min.y.ToString("F3") +
                  "|rendererBoundsMin=" + finalBounds.min.ToString("F2") + "|rendererBoundsMax=" + finalBounds.max.ToString("F2") +
                  "|iboundsMinYRelEnemy=" + (finalBounds.min.y - enemy.transform.position.y).ToString("F3") +
                  "|skinnedMeshes=" + rabbit.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length +
                  "|bones=" + rabbit.GetComponentsInChildren<Transform>(true).Length +
                  "|material=" + materialInfo +
                  "|avatar=" + (animator.avatar != null ? animator.avatar.name + "(human=" + animator.avatar.isHuman + ",valid=" + animator.avatar.isValid + ")" : "none") +
                  "|controller=" + (controller != null ? controller.name : "none"));

        var hop = visual.AddComponent<RabbitHopMotion>();
        hop.hopHeight = 0.075f;
        hop.hopCadence = 5.5f;
        hop.chaseHopBoost = 1.5f;
        hop.maxLeanDegrees = 5.5f;

        var ai = enemy.AddComponent<EnemyAI>();
        ai.target = null; // resolved from the Player tag at start (EnemyTest has no player by design)
        ai.patrolRoute = route;
        ai.startWaypoint = 0;
        ai.detectionRadius = 7f;
        ai.loseTargetRadius = 12f;
        ai.patrolSpeed = 1.5f;
        ai.chaseSpeed = 3.2f;
        ai.animator = animator;
        hop.ai = ai;

        return enemy;
    }

    static AnimatorController BuildRabbitController(AnimationClip clip)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(RabbitControllerPath) != null)
            AssetDatabase.DeleteAsset(RabbitControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(RabbitControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Running", AnimatorControllerParameterType.Bool);

        AnimatorControllerLayer[] layers = controller.layers;
        AnimatorStateMachine machine = layers[0].stateMachine;

        AnimatorState idle = machine.AddState("Idle", new Vector3(260f, 120f, 0f));
        idle.motion = clip;
        idle.speed = 1.0f;
        idle.writeDefaultValues = true;
        machine.defaultState = idle;

        AnimatorState walk = machine.AddState("Walk", new Vector3(520f, 120f, 0f));
        walk.motion = clip;
        walk.speed = 1.35f;
        walk.writeDefaultValues = true;

        AnimatorState run = machine.AddState("Run", new Vector3(780f, 120f, 0f));
        run.motion = clip;
        run.speed = 1.9f;
        run.writeDefaultValues = true;

        AnimatorStateTransition idleToWalk = idle.AddTransition(walk);
        idleToWalk.name = "Idle -> Walk";
        idleToWalk.hasExitTime = false;
        idleToWalk.hasFixedDuration = true;
        idleToWalk.duration = 0.15f;
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition walkToIdle = walk.AddTransition(idle);
        walkToIdle.name = "Walk -> Idle";
        walkToIdle.hasExitTime = false;
        walkToIdle.hasFixedDuration = true;
        walkToIdle.duration = 0.20f;
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition idleToRun = idle.AddTransition(run);
        idleToRun.name = "Idle -> Run";
        idleToRun.hasExitTime = false;
        idleToRun.hasFixedDuration = true;
        idleToRun.duration = 0.12f;
        idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "Running");
        idleToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition walkToRun = walk.AddTransition(run);
        walkToRun.name = "Walk -> Run";
        walkToRun.hasExitTime = false;
        walkToRun.hasFixedDuration = true;
        walkToRun.duration = 0.15f;
        walkToRun.AddCondition(AnimatorConditionMode.If, 0f, "Running");

        AnimatorStateTransition runToWalk = run.AddTransition(walk);
        runToWalk.name = "Run -> Walk";
        runToWalk.hasExitTime = false;
        runToWalk.hasFixedDuration = true;
        runToWalk.duration = 0.18f;
        runToWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "Running");

        EditorUtility.SetDirty(idle);
        EditorUtility.SetDirty(walk);
        EditorUtility.SetDirty(run);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static void ConfigureRabbitImport()
    {
        var mi = AssetImporter.GetAtPath(RabbitModelPath) as ModelImporter;
        if (mi == null)
        {
            Debug.LogError("ENEMYTEST_RABBIT_IMPORT|missing importer|" + RabbitModelPath);
            return;
        }

        bool dirty = false;
        if (mi.animationType != ModelImporterAnimationType.Human)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            dirty = true;
        }
        if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            dirty = true;
        }
        if (!mi.autoGenerateAvatarMappingIfUnspecified)
        {
            mi.autoGenerateAvatarMappingIfUnspecified = true;
            dirty = true;
        }
        if (!mi.importAnimation)
        {
            mi.importAnimation = true;
            dirty = true;
        }
        if (dirty) mi.SaveAndReimport();

        mi = AssetImporter.GetAtPath(RabbitModelPath) as ModelImporter;
        if (mi == null) return;
        ModelImporterClipAnimation[] source = mi.clipAnimations != null && mi.clipAnimations.Length > 0
            ? mi.clipAnimations
            : mi.defaultClipAnimations;
        if (source == null || source.Length == 0) return;

        var clips = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation src in source)
        {
            if (src.name.StartsWith("__preview__") || src.takeName.StartsWith("__preview__")) continue;
            ModelImporterClipAnimation c = src;
            c.name = RabbitClipName;
            c.loopTime = true;
            c.loopPose = true;
            clips.Add(c);
        }
        if (clips.Count == 0) return;
        mi.clipAnimations = clips.ToArray();
        mi.SaveAndReimport();
    }

    static AnimationClip LoadRabbitClip()
    {
        AnimationClip fallback = null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(RabbitModelPath))
        {
            var clip = obj as AnimationClip;
            if (clip == null || clip.name.StartsWith("__preview__")) continue;
            if (clip.name == RabbitClipName) return clip;
            if (fallback == null) fallback = clip;
        }
        return fallback;
    }

    static Avatar LoadRabbitAvatar()
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(RabbitModelPath))
        {
            if (obj is Avatar avatar) return avatar;
        }
        return null;
    }

    static bool TryGetRenderedBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds(root.transform.position, Vector3.zero);
        bool has = false;
        var temp = new Mesh();
        try
        {
            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                temp.Clear();
                smr.BakeMesh(temp, false);
                Matrix4x4 m = smr.transform.localToWorldMatrix;
                Vector3[] vertices = temp.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 world = m.MultiplyPoint3x4(vertices[i]);
                    if (!has) { bounds = new Bounds(world, Vector3.zero); has = true; }
                    else bounds.Encapsulate(world);
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
        return has;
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
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes)
            if (s.path == path) return;

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

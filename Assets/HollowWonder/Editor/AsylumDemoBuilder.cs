using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the essential demo scene from scratch:
/// three connected rooms, Alice, the player controller and the follow camera.
/// Nothing else in the project is touched.
/// </summary>
public static class AsylumDemoBuilder
{
    const string ScenePath = "Assets/Scenes/AsylumDemo.unity";
    const string BaseFolder = "Assets/HollowWonder";
    const string MaterialFolder = BaseFolder + "/Materials";
    const string AlicePath = "Assets/Models/Unused Alice/UnusedAlice.DAE";
    const string PropFolder = "Assets/Abandoned_Asylum/Prefabs/";

    const string WallTexture =
        "Assets/VintageVictorianWallpapersFree/Textures/Wallpapers/Wallpaper_04_RedGold 1/Wallpaper_04_RedGold_BaseColor.png";
    const string FloorTexture =
        "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/Woodfloor_BC.jpg";
    const string HallWallTexture =
        "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/Wallpaper_BC.jpg";
    const string HallTrimTexture =
        "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/TrimSheet_BC.jpg";
    const string HallCeilingTexture =
        "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures/Plaster_BC.jpg";

    const float WallHeight = 3f;
    const float WallThickness = 0.2f;
    const float DoorHalfWidth = 0.9f;

    // Alice is a teenage girl; the imported DAE is roughly 4.18 m tall at scale 1,
    // so the visual child is resized to this height while the Player root stays at scale 1.
    const float TargetAliceHeight = 1.57f;
    const float PlayerControllerHeight = 1.6f;

    // Inner faces of each room, used to clamp furniture so nothing enters a wall.
    static readonly Vector4 ReceptionBounds = new Vector4(-3.9f, 3.9f, -3.9f, 3.9f);
    static readonly Vector4 WardBounds = new Vector4(-4.9f, 4.9f, 7.1f, 15.9f);
    static readonly Vector4 TreatmentBounds = new Vector4(-3.9f, 3.9f, 19.1f, 26.9f);

    [MenuItem("Hollow Wonder/Build Essential Demo Scene")]
    public static void BuildFromMenu()
    {
        bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        if (exists && !EditorUtility.DisplayDialog(
                "Rebuild demo scene?",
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

    /// <summary>
    /// Read-only check used in batch mode: opens the saved scene and reports
    /// materials, shaders, missing scripts and key player/camera values.
    /// </summary>
    public static void ValidateFromCommandLine()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var shaderCounts = new System.Collections.Generic.Dictionary<string, int>();
        int renderers = 0, nullMaterial = 0, nullShader = 0, missingScripts = 0;
        int gameObjects = 0, colliders = 0, lights = 0, cameras = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                gameObjects++;
                foreach (Component c in t.GetComponents<Component>())
                {
                    if (c == null) missingScripts++;
                }
            }

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                renderers++;
                Material m = r.sharedMaterial;
                if (m == null) { nullMaterial++; continue; }
                if (m.shader == null) { nullShader++; continue; }

                string name = m.shader.name;
                shaderCounts[name] = shaderCounts.TryGetValue(name, out int n) ? n + 1 : 1;
            }

            colliders += root.GetComponentsInChildren<Collider>(true).Length;
            lights += root.GetComponentsInChildren<Light>(true).Length;
            cameras += root.GetComponentsInChildren<Camera>(true).Length;
        }

        Debug.Log(string.Format(
            "VALIDATE|gameObjects={0}|renderers={1}|colliders={2}|lights={3}|cameras={4}|missingScripts={5}|nullMaterial={6}|nullShader={7}",
            gameObjects, renderers, colliders, lights, cameras, missingScripts, nullMaterial, nullShader));

        foreach (var pair in shaderCounts)
        {
            Debug.Log("VALIDATE_SHADER|" + pair.Key + "|" + pair.Value);
        }

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            Debug.Log(string.Format(
                "VALIDATE_PLAYER|pos={0}|scale={1}|ccHeight={2}|ccRadius={3}|ccCenterY={4}",
                player.transform.position, player.transform.localScale,
                cc != null ? cc.height : -1f,
                cc != null ? cc.radius : -1f,
                cc != null ? cc.center.y : -1f));
        }

        GameObject alice = GameObject.Find("AliceVisual");
        if (alice != null)
        {
            Debug.Log(string.Format(
                "VALIDATE_ALICE|scale={0}|localPos={1}",
                alice.transform.localScale, alice.transform.localPosition));
        }

        int hallCeilings = 0, hallRunners = 0, hallSconces = 0, hallDoors = 0;
        int hallHeaders = 0, hallPosters = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Hall_Ceiling": hallCeilings++; break;
                    case "Hall_Runner": hallRunners++; break;
                    case "LampWall": hallSconces++; break;
                    case "Doorway_Header_Room": hallHeaders++; break;
                    case "PosterHuman": hallPosters++; break;
                    case "Door_V1":
                    case "Door_V2":
                    case "Door_V3": hallDoors++; break;
                }
            }
        }

        Debug.Log(string.Format(
            "VALIDATE_HALL|ceilings={0}|runners={1}|sconces={2}|doors={3}|headers={4}|posters={5}",
            hallCeilings, hallRunners, hallSconces, hallDoors, hallHeaders, hallPosters));

        GameObject enemy = GameObject.Find("Enemy");
        if (enemy != null)
        {
            var ai = enemy.GetComponent<EnemyAI>();
            var enemyCC = enemy.GetComponent<CharacterController>();
            var route = ai != null ? ai.patrolRoute : enemy.GetComponentInChildren<EnemyPatrolRoute>();
            var visual = enemy.transform.Find("EnemyVisual");
            var renderer = visual != null ? visual.GetComponent<Renderer>() : null;

            Debug.Log(string.Format(
                "VALIDATE_ENEMY|ai={0}|route={1}|waypoints={2}|detect={3:F0}|lose={4:F0}|patrol={5:F1}|chase={6:F1}|ccHeight={7:F1}|ccRadius={8:F2}|mat={9}|visualBottomY={10:F3}|visualHeight={11:F2}",
                ai != null, route != null, route != null ? route.Count : 0,
                ai != null ? ai.detectionRadius : -1f, ai != null ? ai.loseTargetRadius : -1f,
                ai != null ? ai.patrolSpeed : -1f, ai != null ? ai.chaseSpeed : -1f,
                enemyCC != null ? enemyCC.height : -1f, enemyCC != null ? enemyCC.radius : -1f,
                renderer != null && renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "none",
                renderer != null ? renderer.bounds.min.y : -1f,
                renderer != null ? renderer.bounds.size.y : -1f));

            if (route != null)
            {
                Physics.SyncTransforms();
                for (int i = 0; i < route.Count; i++)
                {
                    Vector3 p = route.GetPoint(i);
                    Collider[] blockers = Physics.OverlapCapsule(
                        p + Vector3.up * 0.35f, p + Vector3.up * 1.35f, 0.34f,
                        ~0, QueryTriggerInteraction.Ignore);
                    var names = new System.Text.StringBuilder();
                    foreach (Collider c in blockers)
                    {
                        if (c.transform == enemy.transform || c.transform.IsChildOf(enemy.transform)) continue;
                        if (names.Length > 0) names.Append(",");
                        names.Append(c.transform.name);
                    }
                    Debug.Log("VALIDATE_WAYPOINT|" + (i + 1) + "|pos=" + p.ToString("F2") +
                        "|blockers=" + (names.Length == 0 ? "none" : names.ToString()));
                }
            }
        }

        Physics.SyncTransforms();
        float[] doorways = { 4f, 7f, 16f, 19f };
        foreach (float z in doorways)
        {
            Collider[] blockers = Physics.OverlapBox(
                new Vector3(0f, 0.9f, z), new Vector3(0.42f, 0.7f, 0.12f),
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var names = new System.Text.StringBuilder();
            foreach (Collider c in blockers)
            {
                if (names.Length > 0) names.Append(",");
                names.Append(c.transform.name);
            }
            Debug.Log("VALIDATE_DOOR|z=" + z.ToString("F0") + "|blockers=" +
                (names.Length == 0 ? "none" : names.ToString()));

            // A 0.3 m radius capsule (the real player) must fit through the frame.
            bool squeeze = Physics.CheckCapsule(
                new Vector3(0f, 0.9f, z), new Vector3(0f, 1.5f, z), 0.3f,
                ~0, QueryTriggerInteraction.Ignore);
            Debug.Log("VALIDATE_DOORPASS|z=" + z.ToString("F0") + "|blocked=" + squeeze);
        }

        // Walk a player-sized capsule down each hall: hall 1 on the centre line,
        // hall 2 west of the console table.
        float[] pathZ = { 5.5f, 17.5f };
        float[] pathX = { 0f, -0.3f };
        for (int p = 0; p < pathZ.Length; p++)
        {
            int blocked = 0, samples = 0;
            var hitNames = new System.Collections.Generic.HashSet<string>();
            for (float z = pathZ[p] - 1.2f; z <= pathZ[p] + 1.2f; z += 0.3f)
            {
                samples++;
                Vector3 a = new Vector3(pathX[p], 0.35f, z);
                Vector3 b = new Vector3(pathX[p], 1.25f, z);
                if (Physics.CheckCapsule(a, b, 0.28f, ~0, QueryTriggerInteraction.Ignore))
                {
                    blocked++;
                    foreach (Collider c in Physics.OverlapCapsule(a, b, 0.28f, ~0,
                        QueryTriggerInteraction.Ignore))
                        hitNames.Add(c.transform.name);
                }
            }
            var names = new System.Text.StringBuilder();
            foreach (string n in hitNames)
            {
                if (names.Length > 0) names.Append(",");
                names.Append(n);
            }
            Debug.Log("VALIDATE_PATH|z=" + pathZ[p].ToString("F1") +
                "|x=" + pathX[p].ToString("F1") + "|blocked=" + blocked + "/" + samples +
                "|hits=" + (names.Length == 0 ? "none" : names.ToString()));
        }
    }

    static void Build()
    {
        EnsureFolders();

        Material wallMat = MakeMaterial("M_Wall_Victorian", WallTexture,
            new Color(0.55f, 0.33f, 0.30f), new Vector2(2f, 1.5f));
        Material floorMat = MakeMaterial("M_Floor_Wood", FloorTexture,
            new Color(0.30f, 0.19f, 0.12f), new Vector2(2f, 2f));
        // The hallway pack ships one trim sheet: dark wood on the top half,
        // plaster in the middle and the damask wallpaper at the bottom.
        Material hallWallMat = MakeMaterial("M_Hall_Wallpaper", HallWallTexture,
            new Color(0.10f, 0.20f, 0.17f), new Vector2(1.6f, 1.05f), Vector2.zero, 0.08f);
        Material hallTrimMat = MakeMaterial("M_Hall_Trim", HallTrimTexture,
            new Color(0.16f, 0.10f, 0.06f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), 0.32f);
        Material hallCeilingMat = MakeMaterial("M_Hall_Ceiling", HallCeilingTexture,
            new Color(0.52f, 0.49f, 0.45f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), 0.05f);
        // Temporary enemy stand-in: a dark red capsule, replaced by a model later.
        Material enemyMat = MakePlainMaterial("M_Enemy_Prototype",
            new Color(0.38f, 0.03f, 0.03f), 0.18f);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- Lighting -------------------------------------------------------
        var lightGO = new GameObject("Directional Light");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.96f, 0.9f);
        lightGO.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.30f, 0.32f);

        // ---- Reception / entrance (x -4..4, z -4..4) ------------------------
        var reception = new GameObject("Room_01_Reception").transform;

        AddBox(reception, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f), floorMat);
        AddWallZ(reception, "Wall_South", -4f, -4f, 4f, wallMat);
        AddWallZ(reception, "Wall_North_L", 4f, -4f, -DoorHalfWidth, wallMat);
        AddWallZ(reception, "Wall_North_R", 4f, DoorHalfWidth, 4f, wallMat);
        AddWallX(reception, "Wall_West", -4f, -4f, 4f, wallMat);
        AddWallX(reception, "Wall_East", 4f, -4f, 4f, wallMat);

        // ---- Corridor 1 (x -1..1, z 4..7) -----------------------------------
        var corridor1 = new GameObject("Corridor_01").transform;

        AddBox(corridor1, "Floor", new Vector3(0f, -0.1f, 5.5f), new Vector3(2f, 0.2f, 3f), floorMat);
        AddWallX(corridor1, "Wall_West", -1f, 4f, 7f, hallWallMat);
        AddWallX(corridor1, "Wall_East", 1f, 4f, 7f, hallWallMat);

        // ---- Patient ward (x -5..5, z 7..16) --------------------------------
        var ward = new GameObject("Room_02_PatientWard").transform;

        AddBox(ward, "Floor", new Vector3(0f, -0.1f, 11.5f), new Vector3(10f, 0.2f, 9f), floorMat);
        AddWallZ(ward, "Wall_South_L", 7f, -5f, -DoorHalfWidth, wallMat);
        AddWallZ(ward, "Wall_South_R", 7f, DoorHalfWidth, 5f, wallMat);
        AddWallZ(ward, "Wall_North_L", 16f, -5f, -DoorHalfWidth, wallMat);
        AddWallZ(ward, "Wall_North_R", 16f, DoorHalfWidth, 5f, wallMat);
        AddWallX(ward, "Wall_West", -5f, 7f, 16f, wallMat);
        AddWallX(ward, "Wall_East", 5f, 7f, 16f, wallMat);

        // ---- Corridor 2 (x -1..1, z 16..19) ---------------------------------
        var corridor2 = new GameObject("Corridor_02").transform;

        AddBox(corridor2, "Floor", new Vector3(0f, -0.1f, 17.5f), new Vector3(2f, 0.2f, 3f), floorMat);
        AddWallX(corridor2, "Wall_West", -1f, 16f, 19f, hallWallMat);
        AddWallX(corridor2, "Wall_East", 1f, 16f, 19f, hallWallMat);

        // ---- Treatment room (x -4..4, z 19..27) -----------------------------
        var treatment = new GameObject("Room_03_TreatmentRoom").transform;

        AddBox(treatment, "Floor", new Vector3(0f, -0.1f, 23f), new Vector3(8f, 0.2f, 8f), floorMat);
        AddWallZ(treatment, "Wall_South_L", 19f, -4f, -DoorHalfWidth, wallMat);
        AddWallZ(treatment, "Wall_South_R", 19f, DoorHalfWidth, 4f, wallMat);
        AddWallZ(treatment, "Wall_North", 27f, -4f, 4f, wallMat);
        AddWallX(treatment, "Wall_West", -4f, 19f, 27f, wallMat);
        AddWallX(treatment, "Wall_East", 4f, 19f, 27f, wallMat);

        // ---- Victorian hallways ---------------------------------------------
        // Both connecting corridors become papered, panelled halls with a ceiling,
        // a runner, candle sconces and framed posters, and real doors at each end.
        DressHallway(corridor1, 4f, 7f, true, false,
            "Door_V1", "Door_V2", wallMat, hallWallMat, hallTrimMat, hallCeilingMat);
        DressHallway(corridor2, 16f, 19f, false, true,
            "Door_V3", "Door_V1", wallMat, hallWallMat, hallTrimMat, hallCeilingMat);

        // ---- Furniture ------------------------------------------------------
        FurnishReception(reception);
        FurnishWard(ward);
        FurnishTreatment(treatment);

        // ---- Enemy prototype ------------------------------------------------
        // Patrols the open centre aisle of the Patient Ward. Detection and chase
        // use Alice, who already carries the Player tag.
        AddEnemy(ward, enemyMat);

        // ---- Player ---------------------------------------------------------
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0f, 0f);
        player.transform.rotation = Quaternion.identity;

        var cc = player.AddComponent<CharacterController>();
        cc.height = PlayerControllerHeight;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, PlayerControllerHeight * 0.5f, 0f);
        cc.slopeLimit = 45f;
        cc.stepOffset = 0.3f;

        var controller = player.AddComponent<PlayerController>();
        controller.speed = 5f;
        controller.turnSpeed = 12f;
        controller.jumpHeight = 1.5f;

        AddAliceVisual(player.transform);
        controller.animator = player.GetComponentInChildren<Animator>();

        // ---- Camera ---------------------------------------------------------
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.AddComponent<Camera>();
        camGO.AddComponent<AudioListener>();
        var tpc = camGO.AddComponent<ThirdPersonCamera>();
        tpc.target = player.transform;
        tpc.heightOffset = 1.45f;
        tpc.distance = 4.2f;
        camGO.transform.position = new Vector3(0f, 2f, -4.5f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log("AsylumDemoBuilder: essential demo scene built at " + ScenePath);
    }

    internal static void AddAliceVisual(Transform player)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(AlicePath);
        if (model == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: Alice model not found at " + AlicePath + ", using a capsule instead.");
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "AliceVisual_MISSING";
            capsule.transform.SetParent(player, false);
            capsule.transform.localScale = Vector3.one * 0.8f;
            capsule.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            Object.DestroyImmediate(capsule.GetComponent<Collider>());
            return;
        }

        var alice = (GameObject)PrefabUtility.InstantiatePrefab(model);
        alice.name = "AliceVisual";
        alice.transform.SetParent(player, false);
        alice.transform.localPosition = Vector3.zero;
        alice.transform.localRotation = Quaternion.identity;
        alice.transform.localScale = Vector3.one;

        // The controller owns collision; the visual must not add its own.
        foreach (Collider c in alice.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);

        // Measure the real skinned vertices (not the renderer's loose bounds) and scale the visual only.
        if (!TryGetRenderedBounds(alice, out Bounds bounds))
        {
            Debug.LogWarning("AsylumDemoBuilder: could not measure Alice, falling back to 0.01 scale.");
            alice.transform.localScale = Vector3.one * 0.0095f;
            return;
        }

        float measuredHeight = bounds.size.y;
        float scale = TargetAliceHeight / Mathf.Max(0.01f, measuredHeight);
        alice.transform.localScale = Vector3.one * scale;
        alice.transform.localPosition = Vector3.zero;

        // Re-measure after scaling; the player root sits exactly on the floor (y = 0),
        // so lifting the visual by -min.y puts the lowest vertex on the floor.
        float feetOffset = 0f;
        if (TryGetRenderedBounds(alice, out Bounds scaledBounds))
        {
            feetOffset = -scaledBounds.min.y;
            alice.transform.localPosition = new Vector3(0f, feetOffset, 0f);
        }

        Debug.Log(string.Format(
            "AsylumDemoBuilder: Alice measured {0:F2} units at scale 1 -> scale {1:F4} -> {2:F2} m tall; lowest vertex {3:F3} m, feet offset {4:F3} m.",
            measuredHeight, scale, measuredHeight * scale,
            TryGetRenderedBounds(alice, out Bounds finalBounds) ? finalBounds.min.y : 0f,
            feetOffset));
    }

    /// <summary>
    /// World-space bounds built from the actually skinned vertices (BakeMesh), so loose
    /// renderer bounds or bone-space offsets cannot push the model off the floor.
    /// </summary>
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
                smr.BakeMesh(temp);

                Matrix4x4 m = smr.transform.localToWorldMatrix;
                Vector3[] vertices = temp.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 world = m.MultiplyPoint3x4(vertices[i]);
                    if (!has) { bounds = new Bounds(world, Vector3.zero); has = true; }
                    else bounds.Encapsulate(world);
                }
            }

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;

                Matrix4x4 m = filter.transform.localToWorldMatrix;
                Vector3[] vertices = filter.sharedMesh.vertices;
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

    static void FurnishReception(Transform room)
    {
        Vector4 b = ReceptionBounds;
        // Bench back is local +Z: yaw -90 puts the back on the west wall, seat facing +X.
        PlaceProp(room, "Bench", new Vector3(-3.75f, 0f, -1.2f), -90f, b);
        // Table is symmetric; keep the long side along the east wall.
        PlaceProp(room, "TableWhite", new Vector3(3.45f, 0f, -1.5f), -90f, b);
        // Chair faces local -Z; yaw -40 aims the seat at the table top.
        PlaceProp(room, "ChairSchool", new Vector3(2.55f, 0f, -0.4f), -40f, b);
        // Cupboard doors are local -Z: yaw -90 turns them to face +X, into the room.
        PlaceProp(room, "Cupboard", new Vector3(-3.3f, 0f, 2.7f), -90f, b);
    }

    static void FurnishWard(Transform room)
    {
        Vector4 b = WardBounds;
        // Bed headboard is local -Z, so yaw 90 / -90 puts each headboard on its side wall.
        PlaceProp(room, "Bed", new Vector3(-3.8f, 0f, 8.6f), 90f, b);
        PlaceProp(room, "Bed", new Vector3(-3.8f, 0f, 12.2f), 90f, b);
        PlaceProp(room, "Bed", new Vector3(3.8f, 0f, 9.8f), -90f, b);
        PlaceProp(room, "Bed", new Vector3(3.8f, 0f, 13.4f), -90f, b);

        // Med rack doors are local -Z: yaw 0 faces -Z, away from the north wall.
        PlaceProp(room, "MedRack", new Vector3(-1.9f, 0f, 15.3f), 0f, b);
        // Low table is symmetric.
        PlaceProp(room, "TableSmall", new Vector3(1.9f, 0f, 15.3f), 180f, b);
        // Cupboard doors local -Z: yaw 90 faces -X, away from the east wall.
        PlaceProp(room, "Cupboard", new Vector3(4.58f, 0f, 7.9f), 90f, b);
        // Wheelchair front is local -Z: yaw -90 rolls it toward the aisle (+X).
        PlaceProp(room, "WheelChair", new Vector3(-2.6f, 0f, 10.4f), -90f, b);
    }

    static void FurnishTreatment(Transform room)
    {
        Vector4 b = TreatmentBounds;
        // Stretcher with the grab handle at local +Z, turned toward the room (+X).
        PlaceProp(room, "MorgueWheelBed", new Vector3(-1.6f, 0f, 23.2f), 90f, b);
        // Instrument trolley is symmetric.
        PlaceProp(room, "SurgeryTable", new Vector3(2.0f, 0f, 20.9f), 0f, b);
        // Wheeled stretcher is symmetric along its length.
        PlaceProp(room, "SurgeryWheelBad", new Vector3(1.9f, 0f, 24.9f), 0f, b);
        // Sheet rack drawers are local -Z: yaw 90 faces -X, away from the east wall.
        PlaceProp(room, "SheetRack", new Vector3(3.62f, 0f, 21.2f), 90f, b);
        // Sink back (+Z, drain side) goes to the west wall with yaw -90, basin faces +X.
        PlaceProp(room, "Sink_V1", new Vector3(-3.4f, 0f, 25.8f), -90f, b);
        // Cupboard doors local -Z: yaw 90 faces -X, away from the east wall.
        PlaceProp(room, "Cupboard", new Vector3(3.4f, 0f, 26.0f), 90f, b);
        // Green case latches are on local +Z: yaw 180 points them at the room entrance (-Z).
        PlaceProp(room, "SmallMetalicCase", new Vector3(2.4f, 0f, 22.2f), 180f, b);
    }

    // ---- Enemy prototype -------------------------------------------------

    static void AddEnemy(Transform parent, Material enemyMat)
    {
        // The rectangle stays in the clear centre aisle: beds start at |x| 2.75,
        // the wheelchair ends at x -2.04, the north furniture starts at z 14.82,
        // and the open south door leaf reaches z 8.14.
        Vector3[] points =
        {
            new Vector3(-1.2f, 0f, 8.7f),
            new Vector3(-1.2f, 0f, 14.0f),
            new Vector3(1.2f, 0f, 14.0f),
            new Vector3(1.2f, 0f, 8.7f)
        };

        var routeGO = new GameObject("PatrolRoute");
        routeGO.transform.SetParent(parent, false);
        var route = routeGO.AddComponent<EnemyPatrolRoute>();
        CreateWaypoints(routeGO.transform, route, points);

        CreateEnemyObject(parent, route, points[0], enemyMat, 0);

        Debug.Log(string.Format(
            "ENEMY|pos=({0:F2},{1:F2},{2:F2})|waypoints={3}|detect={4:F0}|lose={5:F0}|patrolSpeed={6:F1}|chaseSpeed={7:F1}|visual=capsule",
            points[0].x, points[0].y, points[0].z, route.Count,
            7f, 12f, 1.5f, 3.2f));
    }

    internal static void CreateWaypoints(Transform parent, EnemyPatrolRoute route, Vector3[] points)
    {
        for (int i = 0; i < points.Length; i++)
        {
            var waypoint = new GameObject("Waypoint_" + (i + 1).ToString("00"));
            waypoint.transform.SetParent(parent, false);
            waypoint.transform.position = points[i];
            route.waypoints.Add(waypoint.transform);
        }
    }

    internal static GameObject CreateEnemyObject(Transform parent, EnemyPatrolRoute route,
        Vector3 position, Material enemyMat, int startWaypoint)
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

        var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "EnemyVisual";
        visual.transform.SetParent(enemy.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        visual.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.GetComponent<MeshRenderer>().sharedMaterial = enemyMat;

        var ai = enemy.AddComponent<EnemyAI>();
        ai.target = null; // resolved from the Player tag at start
        ai.patrolRoute = route;
        ai.startWaypoint = startWaypoint;
        ai.detectionRadius = 7f;
        ai.loseTargetRadius = 12f;
        ai.patrolSpeed = 1.5f;
        ai.chaseSpeed = 3.2f;

        return enemy;
    }



    // ---- Victorian hallway dressing --------------------------------------

    static void DressHallway(Transform corridor, float zMin, float zMax,
        bool withBench, bool withConsole, string southDoor, string northDoor,
        Material roomMat, Material hallMat, Material trimMat, Material ceilingMat)
    {
        float zc = (zMin + zMax) * 0.5f;
        float len = zMax - zMin;
        var hallBounds = new Vector4(-0.9f, 0.9f, zMin + 0.02f, zMax - 0.02f);

        // Ceiling and cornice turn the open corridor into a hall. The slab top is
        // flush with the 3 m wall tops so it cannot be seen from the open rooms.
        AddBox(corridor, "Hall_Ceiling", new Vector3(0f, 2.95f, zc),
            new Vector3(2.0f, 0.1f, len), ceilingMat);
        AddBox(corridor, "Hall_Cornice_West", new Vector3(-0.865f, 2.9f, zc),
            new Vector3(0.07f, 0.18f, len), trimMat);
        AddBox(corridor, "Hall_Cornice_East", new Vector3(0.865f, 2.9f, zc),
            new Vector3(0.07f, 0.18f, len), trimMat);
        AddBox(corridor, "Hall_Cornice_South", new Vector3(0f, 2.9f, zMin + 0.035f),
            new Vector3(1.8f, 0.18f, 0.07f), trimMat);
        AddBox(corridor, "Hall_Cornice_North", new Vector3(0f, 2.9f, zMax - 0.035f),
            new Vector3(1.8f, 0.18f, 0.07f), trimMat);

        DressWainscot(corridor, -1, zMin, zMax, trimMat);
        DressWainscot(corridor, 1, zMin, zMax, trimMat);

        AddRunner(corridor, zc, len);

        // The door casing faces the hall; the leaf swings into the room.
        AddDoorway(corridor, zMin, 0f, southDoor, roomMat, hallMat, trimMat);
        AddDoorway(corridor, zMax, 180f, northDoor, roomMat, hallMat, trimMat);

        AddSconce(corridor, 0.9f, zc - 1.05f);
        AddSconce(corridor, 0.9f, zc + 1.05f);

        AddWallProp(corridor, "PosterHuman", -0.9f, zc, 2.02f, -90f, false);

        if (withBench)
        {
            // Back clear of the skirting so the bench rests against the panelling.
            PlaceProp(corridor, "Bench", new Vector3(-0.68f, 0f, zc), -90f, hallBounds);
        }

        if (withConsole)
        {
            PlaceProp(corridor, "TableSmall", new Vector3(0.505f, 0f, zc), 90f, hallBounds);
        }

        Debug.Log(string.Format(
            "HALLWAY|z={0:F1}..{1:F1}|bench={2}|console={3}|doors={4},{5}",
            zMin, zMax, withBench, withConsole, southDoor, northDoor));
    }

    static void DressWainscot(Transform corridor, int side, float zMin, float zMax, Material trimMat)
    {
        float zc = (zMin + zMax) * 0.5f;
        float len = zMax - zMin;
        float wall = 0.9f * side;
        string suffix = side < 0 ? "West" : "East";

        // Dado panel from the skirting to the chair rail.
        AddBox(corridor, "Hall_Wainscot_" + suffix,
            new Vector3(wall - 0.0175f * side, 0.605f, zc),
            new Vector3(0.035f, 0.89f, len - 0.16f), trimMat);
        AddBox(corridor, "Hall_Skirting_" + suffix,
            new Vector3(wall - 0.0275f * side, 0.08f, zc),
            new Vector3(0.055f, 0.16f, len - 0.06f), trimMat);
        AddBox(corridor, "Hall_Rail_" + suffix,
            new Vector3(wall - 0.0375f * side, 1.085f, zc),
            new Vector3(0.075f, 0.07f, len - 0.04f), trimMat);

        // Vertical stiles break the long panel into bays.
        for (int i = -1; i <= 1; i++)
        {
            AddBox(corridor, "Hall_Stile_" + suffix,
                new Vector3(wall - 0.035f * side, 0.605f, zc + i * 0.92f),
                new Vector3(0.03f, 0.89f, 0.07f), trimMat);
        }
    }

    static void AddRunner(Transform corridor, float zc, float len)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "Carpet.prefab");
        if (asset == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: missing Carpet prefab");
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = "Hall_Runner";
        go.transform.SetParent(corridor, false);
        go.transform.position = new Vector3(0f, 0.005f, zc);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(0.3f, 1f, (len - 0.3f) / 2.944f);

        if (TryGetPropBounds(go, out Bounds b))
        {
            Debug.Log(string.Format(
                "RUNNER|pos=({0:F2},{1:F2},{2:F2})|x[{3:F2},{4:F2}] z[{5:F2},{6:F2}]",
                go.transform.position.x, go.transform.position.y, go.transform.position.z,
                b.min.x, b.max.x, b.min.z, b.max.z));
        }
    }

    static void AddDoorway(Transform corridor, float wallZ, float yaw, string doorPrefab,
        Material roomMat, Material hallMat, Material trimMat)
    {
        // The structural opening is 1.8 m wide; fill the sides and head so the
        // existing 1.27 m door frame fits like a real door reveal. Each filler is
        // split down the middle of the wall so it is room paper on one face and
        // hall paper on the other.
        float roomHalfZ = wallZ + (yaw < 90f ? -0.05f : 0.05f);
        float hallHalfZ = wallZ + (yaw < 90f ? 0.05f : -0.05f);

        for (int i = -1; i <= 1; i += 2)
        {
            string side = i < 0 ? "West" : "East";
            var x = new Vector3(0.767f * i, 1.11f, 0f);
            AddBox(corridor, "Doorway_Fill_" + side + "_Room",
                new Vector3(x.x, x.y, roomHalfZ), new Vector3(0.266f, 2.22f, 0.1f), roomMat);
            AddBox(corridor, "Doorway_Fill_" + side + "_Hall",
                new Vector3(x.x, x.y, hallHalfZ), new Vector3(0.266f, 2.22f, 0.1f), hallMat);
        }

        AddBox(corridor, "Doorway_Header_Room", new Vector3(0f, 2.6f, roomHalfZ),
            new Vector3(1.8f, 0.8f, 0.1f), roomMat);
        AddBox(corridor, "Doorway_Header_Hall", new Vector3(0f, 2.6f, hallHalfZ),
            new Vector3(1.8f, 0.8f, 0.1f), hallMat);
        AddBox(corridor, "Doorway_Threshold", new Vector3(0f, 0.0125f, wallZ),
            new Vector3(1.8f, 0.025f, 0.26f), trimMat);

        string path = PropFolder + doorPrefab + ".prefab";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: missing door " + path);
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = doorPrefab;
        go.transform.SetParent(corridor, false);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.position = new Vector3(0f, 0.016f, wallZ);

        Transform leaf = go.transform.Find("Door");
        if (leaf != null) leaf.localRotation = Quaternion.Euler(0f, -90f, 0f);

        if (TryGetPropBounds(go, out Bounds b))
        {
            Debug.Log(string.Format(
                "DOOR|{0}|z={1:F1}|yaw={2:F0}|leaf={3}|x[{4:F2},{5:F2}] z[{6:F2},{7:F2}]",
                doorPrefab, wallZ, yaw, leaf != null ? "open" : "missing",
                b.min.x, b.max.x, b.min.z, b.max.z));
        }
    }

    static void AddSconce(Transform corridor, float wallX, float z)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "LampWall.prefab");
        if (asset == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: missing LampWall prefab");
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = "LampWall";
        go.transform.SetParent(corridor, false);
        go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        go.transform.position = new Vector3(wallX, 1.9f, z);

        if (TryGetPropBounds(go, out Bounds b))
        {
            go.transform.position += new Vector3(wallX - b.max.x, 1.9f - b.center.y, 0f);
        }

        // The prefab light sits inside the back plate; move it out to the candle
        // so the sconce actually lights the hall.
        foreach (Light l in go.GetComponentsInChildren<Light>(true))
        {
            l.transform.position = new Vector3(wallX - 0.24f, 2.06f, z);
            l.range = 3.6f;
            l.intensity = 1.0f;
            l.shadows = LightShadows.None;
        }

        if (TryGetPropBounds(go, out Bounds final))
        {
            Debug.Log(string.Format(
                "SCONCE|z={0:F1}|x[{1:F2},{2:F2}] y[{3:F2},{4:F2}]",
                z, final.min.x, final.max.x, final.min.y, final.max.y));
        }
    }

    static void AddWallProp(Transform parent, string prefabName, float wallX, float z,
        float centerY, float yaw, bool eastWall)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + prefabName + ".prefab");
        if (asset == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: missing wall prop " + prefabName);
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = prefabName;
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.position = new Vector3(wallX, centerY, z);

        if (!TryGetPropBounds(go, out Bounds b))
        {
            Debug.LogWarning("AsylumDemoBuilder: no renderer bounds for " + prefabName);
            return;
        }

        float shiftX = eastWall ? wallX - b.max.x : wallX - b.min.x;
        go.transform.position += new Vector3(shiftX, centerY - b.center.y, 0f);

        if (TryGetPropBounds(go, out Bounds f))
        {
            Debug.Log(string.Format(
                "WALLPROP|{0}|yaw={1:F0}|x[{2:F2},{3:F2}] y[{4:F2},{5:F2}] z[{6:F2},{7:F2}]",
                prefabName, yaw, f.min.x, f.max.x, f.min.y, f.max.y, f.min.z, f.max.z));
        }
    }

    /// <summary>
    /// Instances an existing prefab, snaps it onto the floor, clamps it inside the room
    /// and logs its measured footprint so placement can be verified in the build log.
    /// </summary>
    static void PlaceProp(Transform parent, string prefabName, Vector3 position, float yaw, Vector4 roomBounds)
    {
        string path = PropFolder + prefabName + ".prefab";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogWarning("AsylumDemoBuilder: missing prop " + path);
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = prefabName;
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.position = position;

        if (!TryGetPropBounds(go, out Bounds bounds))
        {
            Debug.LogWarning("AsylumDemoBuilder: no renderer bounds for " + prefabName);
            return;
        }

        // Sit on the floor.
        position.y -= bounds.min.y;
        go.transform.position = position;

        // Keep the whole footprint inside the room's inner walls.
        if (TryGetPropBounds(go, out Bounds clamped))
        {
            float minX = roomBounds.x, maxX = roomBounds.y, minZ = roomBounds.z, maxZ = roomBounds.w;
            Vector3 shift = Vector3.zero;
            if (clamped.min.x < minX) shift.x += minX - clamped.min.x;
            if (clamped.max.x > maxX) shift.x -= clamped.max.x - maxX;
            if (clamped.min.z < minZ) shift.z += minZ - clamped.min.z;
            if (clamped.max.z > maxZ) shift.z -= clamped.max.z - maxZ;

            if (shift != Vector3.zero)
            {
                position += shift;
                go.transform.position = position;
            }
        }

        if (TryGetPropBounds(go, out Bounds finalBounds))
        {
            Debug.Log(string.Format(
                "PROP|{0}|yaw={1:F0}|size=({2:F2},{3:F2},{4:F2})|pos=({5:F2},{6:F2},{7:F2})|x[{8:F2},{9:F2}] z[{10:F2},{11:F2}]",
                prefabName, yaw, finalBounds.size.x, finalBounds.size.y, finalBounds.size.z,
                position.x, position.y, position.z,
                finalBounds.min.x, finalBounds.max.x, finalBounds.min.z, finalBounds.max.z));
        }
    }

    static bool TryGetPropBounds(GameObject go, out Bounds bounds)
    {
        bounds = new Bounds(go.transform.position, Vector3.zero);
        bool has = false;

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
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

    static void AddWallZ(Transform parent, string name, float z, float xMin, float xMax, Material mat)
    {
        AddBox(parent, name, new Vector3((xMin + xMax) * 0.5f, WallHeight * 0.5f, z),
            new Vector3(xMax - xMin, WallHeight, WallThickness), mat);
    }

    static void AddWallX(Transform parent, string name, float x, float zMin, float zMax, Material mat)
    {
        AddBox(parent, name, new Vector3(x, WallHeight * 0.5f, (zMin + zMax) * 0.5f),
            new Vector3(WallThickness, WallHeight, zMax - zMin), mat);
    }

    static GameObject AddBox(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;

        var renderer = go.GetComponent<MeshRenderer>();
        if (mat != null) renderer.sharedMaterial = mat;

        return go;
    }

    static Material MakeMaterial(string name, string texturePath, Color fallbackColor, Vector2 tiling,
        Vector2 offset = default(Vector2), float smoothness = 0.15f)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = false;

        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = name;
            created = true;
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        mat.mainTexture = tex;
        mat.mainTextureScale = tiling;
        mat.mainTextureOffset = offset;
        mat.color = tex != null ? Color.white : fallbackColor;
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);

        if (created) AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    internal static Material MakePlainMaterial(string name, Color color, float smoothness)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = false;

        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = name;
            created = true;
        }

        mat.mainTexture = null;
        mat.color = color;
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);

        if (created) AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void EnsureFolders()
    {
        EnsureFolder("Assets/HollowWonder");
        EnsureFolder(BaseFolder + "/Scripts");
        EnsureFolder(BaseFolder + "/Animations");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Scenes");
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

    static void AddSceneToBuildSettings(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes)
            if (s.path == path) return;

        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

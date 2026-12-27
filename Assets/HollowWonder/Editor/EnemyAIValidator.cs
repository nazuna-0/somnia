using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch-mode checks for the prototype enemy. Patrol is simulated in EnemyTest;
/// chase and wall blocking are simulated in AsylumDemo with Alice moved in
/// memory only. The scenes are never saved by this class.
/// </summary>
public static class EnemyAIValidator
{
    const string TestScenePath = "Assets/Scenes/EnemyTest.unity";
    const string AsylumScenePath = "Assets/Scenes/AsylumDemo.unity";
    const float Step = 0.02f;

    static int failures;

    static void Check(bool condition, string message)
    {
        if (condition) return;
        failures++;
        Debug.LogError("ENEMYTEST_VALIDATE_FAIL|" + message);
    }

    public static void ValidateFromCommandLine()
    {
        failures = 0;
        ValidateTestScene();
        ValidateChaseAndWalls();
        Debug.Log("ENEMYTEST_VALIDATE_RESULT|" + (failures == 0 ? "PASS" : "FAIL") + "|failures=" + failures);
    }

    static void ValidateTestScene()
    {
        Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
        Physics.SyncTransforms();

        var roots = new System.Text.StringBuilder();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (roots.Length > 0) roots.Append(",");
            roots.Append(root.name);
        }

        int renderers = Object.FindObjectsOfType<Renderer>().Length;
        int colliders = Object.FindObjectsOfType<Collider>().Length;
        int lights = Object.FindObjectsOfType<Light>().Length;
        int cameras = Object.FindObjectsOfType<Camera>().Length;

        GameObject enemy = GameObject.Find("Enemy");
        var route = Object.FindObjectOfType<EnemyPatrolRoute>();
        var ai = enemy != null ? enemy.GetComponent<EnemyAI>() : null;
        var cc = enemy != null ? enemy.GetComponent<CharacterController>() : null;

        Debug.Log("TEST_CONTENT|roots=" + roots + "|waypoints=" +
            (route != null ? route.Count : 0) + "|renderers=" + renderers +
            "|colliders=" + colliders + "|lights=" + lights + "|cameras=" + cameras);

        Check(enemy != null, "Enemy root missing");
        Check(ai != null, "missing EnemyAI");
        Check(cc != null, "Enemy CharacterController missing");
        if (enemy == null || ai == null) return;

        // ---- White Rabbit visual replaces the red capsule placeholder ----------
        Transform enemyVisual = enemy.transform.Find("EnemyVisual");
        Check(enemyVisual != null, "EnemyVisual wrapper missing on Enemy");

        SkinnedMeshRenderer[] skinned = enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        MeshRenderer[] plainRenderers = enemy.GetComponentsInChildren<MeshRenderer>(true);
        Collider[] enemyColliders = enemy.GetComponentsInChildren<Collider>(true);
        Animator animator = enemy.GetComponentInChildren<Animator>(true);
        RabbitHopMotion hop = enemy.GetComponentInChildren<RabbitHopMotion>(true);

        Check(skinned.Length >= 1, "White Rabbit SkinnedMeshRenderer missing");
        Check(plainRenderers.Length == 0, "Capsule placeholder MeshRenderer still present under Enemy: " + plainRenderers.Length);
        Check(enemyColliders.Length == 1 && enemyColliders[0] == cc, "Unexpected colliders under Enemy: " + enemyColliders.Length);
        Check(animator != null, "Animator missing on White Rabbit visual");
        Check(animator != null && animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid,
            "White Rabbit Animator has no valid Humanoid Avatar");
        Check(animator != null && animator.runtimeAnimatorController != null &&
              animator.runtimeAnimatorController.name == "AC_WhiteRabbit",
            "White Rabbit Animator Controller AC_WhiteRabbit not assigned");
        Check(animator != null && !animator.applyRootMotion, "White Rabbit Animator should not apply root motion");
        Check(ai.animator == animator, "EnemyAI.animator not wired to the White Rabbit Animator");
        Check(hop != null && hop.ai == ai, "RabbitHopMotion missing or not wired to EnemyAI");

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            var names = new HashSet<string>();
            foreach (AnimatorControllerParameter p in animator.parameters)
                names.Add(p.name + ":" + p.type);
            Check(names.Contains("Speed:Float"), "AC_WhiteRabbit Speed float parameter missing");
            Check(names.Contains("Running:Bool"), "AC_WhiteRabbit Running bool parameter missing");
            var states = animator.runtimeAnimatorController.animationClips;
            string clipInfo = "";
            foreach (AnimationClip clip in states)
                clipInfo += clip.name + "(" + clip.length.ToString("F2") + "s) ";
            Debug.Log("TEST_RABBIT_ANIMATOR|controller=" + animator.runtimeAnimatorController.name +
                      "|avatar=" + (animator.avatar != null ? animator.avatar.name + ":human=" + animator.avatar.isHuman : "null") +
                      "|params=" + string.Join(",", names) + "|clips=" + clipInfo);
        }

        if (skinned.Length > 0)
        {
            // SkinnedMeshRenderer.bounds can be stale after scaling in edit mode, so bake the
            // rendered geometry (same method the builder used to fit the rabbit) for the check.
            Bounds b = new Bounds(enemy.transform.position, Vector3.zero);
            bool hasBounds = false;
            var tempMesh = new Mesh();
            try
            {
                foreach (SkinnedMeshRenderer smr in skinned)
                {
                    if (smr.sharedMesh == null) continue;
                    tempMesh.Clear();
                    smr.BakeMesh(tempMesh, false);
                    Matrix4x4 m = smr.transform.localToWorldMatrix;
                    Vector3[] verts = tempMesh.vertices;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 world = m.MultiplyPoint3x4(verts[i]);
                        if (!hasBounds) { b = new Bounds(world, Vector3.zero); hasBounds = true; }
                        else b.Encapsulate(world);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(tempMesh);
            }
            Check(hasBounds, "White Rabbit skinned mesh produced no bounds");
            float feetRel = b.min.y - enemy.transform.position.y;
            Check(b.size.y > 1.40f && b.size.y < 2.00f, "White Rabbit rendered height out of range: " + b.size.y);
            Check(Mathf.Abs(feetRel) < 0.18f, "White Rabbit feet not on the floor: relMinY=" + feetRel);
            SkinnedMeshRenderer main = skinned[0];
            Material mat = main.sharedMaterial;
            Check(main.sharedMesh != null && main.sharedMesh.name.ToLowerInvariant().Contains("whiterabbit"),
                "White Rabbit mesh name unexpected: " + (main.sharedMesh != null ? main.sharedMesh.name : "null"));
            Check(mat != null && mat.shader != null && mat.shader.name == "Standard",
                "White Rabbit material/shader unexpected: " + (mat != null && mat.shader != null ? mat.shader.name : "null"));
            Check(mat != null && mat.HasProperty("_MainTex") && mat.mainTexture != null,
                "White Rabbit diffuse texture not applied");
            Debug.Log("TEST_RABBIT_VISUAL|skinnedMeshes=" + skinned.Length +
                      "|bones=" + enemy.GetComponentsInChildren<Transform>(true).Length +
                      "|height=" + b.size.y.ToString("F3") +
                      "|minY=" + b.min.y.ToString("F3") +
                      "|mesh=" + (main.sharedMesh != null ? main.sharedMesh.name : "null") +
                      "|material=" + (mat != null ? mat.name : "null") +
                      "|shader=" + (mat != null && mat.shader != null ? mat.shader.name : "null") +
                      "|texture=" + (mat != null && mat.HasProperty("_MainTex") && mat.mainTexture != null ? mat.mainTexture.name : "null"));
        }

        if (cc != null)
        {
            Check(Mathf.Abs(cc.height - 1.7f) < 0.01f, "Enemy CharacterController height changed: " + cc.height);
            Check(Mathf.Abs(cc.radius - 0.35f) < 0.01f, "Enemy CharacterController radius changed: " + cc.radius);
            Check(Mathf.Abs(cc.center.y - 0.85f) < 0.01f, "Enemy CharacterController center changed: " + cc.center);
        }

        Check(route != null && route.Count == 4, "Patrol route should still have 4 waypoints");
        Check(Mathf.Abs(ai.detectionRadius - 7f) < 0.01f, "Enemy detection radius changed: " + ai.detectionRadius);
        Check(Mathf.Abs(ai.loseTargetRadius - 12f) < 0.01f, "Enemy lose target radius changed: " + ai.loseTargetRadius);
        Check(Mathf.Abs(ai.patrolSpeed - 1.5f) < 0.01f, "Enemy patrol speed changed: " + ai.patrolSpeed);
        Check(Mathf.Abs(ai.chaseSpeed - 3.2f) < 0.01f, "Enemy chase speed changed: " + ai.chaseSpeed);

        Vector3 start = enemy.transform.position;
        int lastLap = 0;
        float maxDistanceFromCentre = 0f;

        for (int i = 0; i < 4500; i++) // 90 simulated seconds
        {
            ai.Step(Step);
            lastLap = ai.LapsCompleted;
            Vector3 p = enemy.transform.position;
            maxDistanceFromCentre = Mathf.Max(maxDistanceFromCentre,
                new Vector2(p.x, p.z).magnitude);

            if (i % 500 == 0)
            {
                Debug.Log(string.Format(
                    "TEST_PATROL_TICK|t={0:F0}|state={1}|wp={2}|laps={3}|pos=({4:F2},{5:F2})",
                    (i + 1) * Step, ai.CurrentState, ai.CurrentWaypointIndex + 1,
                    ai.LapsCompleted, p.x, p.z));
            }
        }

        Vector3 end = enemy.transform.position;
        bool onPlane = Mathf.Abs(end.x) < 10f && Mathf.Abs(end.z) < 10f;
        Debug.Log(string.Format(
            "TEST_PATROL|start=({0:F2},{1:F2})|end=({2:F2},{3:F2})|laps={4}|wp={5}|state={6}|onPlane={7}|maxRadius={8:F2}",
            start.x, start.z, end.x, end.z, lastLap, ai.CurrentWaypointIndex + 1,
            ai.CurrentState, onPlane, maxDistanceFromCentre));
        Check(onPlane, "Patrolling rabbit left the plane: " + end);
        Check(lastLap >= 1, "Patrolling rabbit did not complete a lap in 90 s: laps=" + lastLap);
        Check(lastLap > 0 && ai.CurrentState == EnemyAI.State.Patrol, "Rabbit FSM left Patrol without a target: " + ai.CurrentState);

        // Patrol and chase must still be distinguishable for the animator drive parameters:
        // Speed is derived from CurrentSpeed and Running is set only while Chase is active.
        Debug.Log("TEST_RABBIT_FSM|state=" + ai.CurrentState + "|speed=" + ai.CurrentSpeed.ToString("F2") +
                  "|hasAnimator=" + (ai.animator != null) +
                  "|speedParam=" + ai.animatorSpeedParameter + "|runningParam=" + ai.animatorRunningParameter);
    }

    static void ValidateChaseAndWalls()
    {
        Scene scene = EditorSceneManager.OpenScene(AsylumScenePath, OpenSceneMode.Single);

        GameObject enemy = GameObject.Find("Enemy");
        GameObject player = GameObject.Find("Player");
        var ai = enemy != null ? enemy.GetComponent<EnemyAI>() : null;

        if (ai == null || player == null)
        {
            Debug.LogError("TEST_CHASE|missing EnemyAI or Player");
            return;
        }

        // Clear centre aisle, three metres apart and in direct line of sight.
        enemy.transform.position = new Vector3(0f, 0.05f, 12f);
        player.transform.position = new Vector3(0f, 0f, 9f);
        Physics.SyncTransforms();

        ai.logStateChanges = true;
        ai.Step(Step); // resolve the Player tag and run the first sense check

        float closest = float.MaxValue;
        bool sawChase = false;
        bool sawLineOfSight = false;

        for (int i = 0; i < 300; i++) // 6 seconds
        {
            ai.Step(Step);
            Vector3 flat = player.transform.position - enemy.transform.position;
            flat.y = 0f;
            closest = Mathf.Min(closest, flat.magnitude);
            if (ai.CurrentState == EnemyAI.State.Chase) sawChase = true;
            if (ai.HasLineOfSightToTarget) sawLineOfSight = true;
        }

        Vector3 enemyPos = enemy.transform.position;
        Debug.Log(string.Format(
            "TEST_CHASE|chase={0}|los={1}|closest={2:F2}|endState={3}|enemy=({4:F2},{5:F2})",
            sawChase, sawLineOfSight, closest, ai.CurrentState, enemyPos.x, enemyPos.z));
        Check(sawChase, "Enemy did not enter Chase with clear line of sight");
        Check(sawLineOfSight, "Enemy never had line of sight in open aisle");
        Check(closest < 1.6f, "Enemy did not approach player while chasing: closest=" + closest);

        // Teleport Alice into Reception: walls now sit between them. This shows
        // line of sight is blocked, but she is still reachable through the two
        // open doorways, so the enemy may legitimately chase through the halls.
        player.transform.position = new Vector3(0f, 0f, 0f);
        Physics.SyncTransforms();

        bool losBehindWall = true;
        for (int i = 0; i < 30; i++)
        {
            ai.Step(Step);
            if (i == 10) losBehindWall = ai.HasLineOfSightToTarget;
        }

        Debug.Log("TEST_LOS|losBehindWall=" + losBehindWall);
        Check(!losBehindWall, "Line of sight was not blocked by walls");

        // ---- Temporary full-width wall inside the ward ------------------
        // Alice stands 3 m behind it. The enemy can acquire her first, then the
        // collider appears; a CharacterController must stop at the wall.
        enemy.transform.position = new Vector3(0f, 0.05f, 10f);
        player.transform.position = new Vector3(0f, 0f, 13f);
        Physics.SyncTransforms();

        for (int i = 0; i < 10; i++) ai.Step(Step);

        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "TEST_TemporaryWall";
        wall.transform.position = new Vector3(0f, 1.5f, 11.5f);
        wall.transform.localScale = new Vector3(10f, 3f, 0.2f);
        Physics.SyncTransforms();

        float maxZ = float.MinValue;
        bool sawBlockedLos = true;
        bool sawReturn = false, returnedToPatrol = false;
        for (int i = 0; i < 450; i++)
        {
            ai.Step(Step);
            maxZ = Mathf.Max(maxZ, enemy.transform.position.z);
            if (i == 20) sawBlockedLos = !ai.HasLineOfSightToTarget;
            if (ai.CurrentState == EnemyAI.State.Return) sawReturn = true;
            if (sawReturn && ai.CurrentState == EnemyAI.State.Patrol) returnedToPatrol = true;
        }

        Vector3 blockedPos = enemy.transform.position;
        bool blockedByWall = maxZ < 11.2f;
        Debug.Log(string.Format(
            "TEST_WALLBLOCK|blocked={0}|losBlocked={1}|maxZ={2:F2}|endState={3}|enemy=({4:F2},{5:F2})",
            blockedByWall, sawBlockedLos, maxZ, ai.CurrentState, blockedPos.x, blockedPos.z));
        Check(blockedByWall, "Enemy walked through the temporary wall: maxZ=" + maxZ);
        Check(sawBlockedLos, "Line of sight was not blocked by the temporary wall");
        Debug.Log("TEST_RETURN|sawReturn=" + sawReturn + "|returnedToPatrol=" + returnedToPatrol);
        Check(sawReturn, "Enemy did not enter Return after losing sight behind the wall");
        Check(returnedToPatrol, "Enemy did not resume Patrol after returning");

        Object.DestroyImmediate(wall);
        Physics.SyncTransforms();

        // ---- Direct CharacterController collision checks -----------------
        // Bed on the west side of the aisle: its east face is at x -2.75, so a
        // 0.35 m radius controller must stop around x -2.40.
        var cc = enemy.GetComponent<CharacterController>();
        enemy.transform.position = new Vector3(0f, 0.05f, 12.2f);
        Physics.SyncTransforms();
        for (int i = 0; i < 80; i++) cc.Move(Vector3.left * (3f * Step));
        float bedStopX = enemy.transform.position.x;

        // East ward wall inner face is at x 4.9; expected stop near x 4.55.
        enemy.transform.position = new Vector3(0f, 0.05f, 12.2f);
        Physics.SyncTransforms();
        for (int i = 0; i < 120; i++) cc.Move(Vector3.right * (3f * Step));
        float wallStopX = enemy.transform.position.x;

        Debug.Log(string.Format(
            "TEST_COLLISION|bedStopX={0:F2}|wallStopX={1:F2}|bedBlocked={2}|wallBlocked={3}",
            bedStopX, wallStopX, bedStopX > -2.6f, wallStopX < 4.7f));
        Check(bedStopX > -2.6f, "Enemy CharacterController did not stop at bed: x=" + bedStopX);
        Check(wallStopX < 4.7f, "Enemy CharacterController did not stop at east wall: x=" + wallStopX);
    }
}

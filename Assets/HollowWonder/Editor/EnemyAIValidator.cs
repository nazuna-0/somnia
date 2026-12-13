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

    public static void ValidateFromCommandLine()
    {
        ValidateTestScene();
        ValidateChaseAndWalls();
    }

    static void ValidateTestScene()
    {
        Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);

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

        Debug.Log("TEST_CONTENT|roots=" + roots + "|waypoints=" +
            (route != null ? route.Count : 0) + "|renderers=" + renderers +
            "|colliders=" + colliders + "|lights=" + lights + "|cameras=" + cameras);

        if (ai == null)
        {
            Debug.LogError("TEST_PATROL|missing EnemyAI");
            return;
        }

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
        for (int i = 0; i < 300; i++)
        {
            ai.Step(Step);
            maxZ = Mathf.Max(maxZ, enemy.transform.position.z);
            if (i == 20) sawBlockedLos = !ai.HasLineOfSightToTarget;
        }

        Vector3 blockedPos = enemy.transform.position;
        bool blockedByWall = maxZ < 11.2f;
        Debug.Log(string.Format(
            "TEST_WALLBLOCK|blocked={0}|losBlocked={1}|maxZ={2:F2}|endState={3}|enemy=({4:F2},{5:F2})",
            blockedByWall, sawBlockedLos, maxZ, ai.CurrentState, blockedPos.x, blockedPos.z));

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
    }
}

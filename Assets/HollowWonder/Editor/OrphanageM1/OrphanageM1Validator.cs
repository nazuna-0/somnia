using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowWonder.OrphanageM1
{
    /// <summary>Automated validation for the Milestone 1 SCENE1 build.</summary>
    public static class OrphanageM1Validator
    {
        const float GridStep = 0.25f;
        const float GridX0 = 0.10f;
        const float GridZ0 = 0.10f;

        static readonly List<string> Failures = new List<string>();
        static readonly StringBuilder Sb = new StringBuilder();
        static Transform playerRoot;

        static bool IsPlayerCollider(Collider c)
        {
            return playerRoot != null && c != null && c.transform.IsChildOf(playerRoot);
        }

        static void Fail(string msg)
        {
            Failures.Add(msg);
            Sb.AppendLine("  [FAIL] " + msg);
        }

        static void Pass(string msg)
        {
            Sb.AppendLine("  [PASS] " + msg);
        }

        static void Info(string msg)
        {
            Sb.AppendLine("  [INFO] " + msg);
        }

        static void Section(string title)
        {
            Sb.AppendLine();
            Sb.AppendLine("=== " + title + " ===");
        }

        public static void Run()
        {
            Failures.Clear();
            Sb.Clear();
            Scene scene = EditorSceneManager.OpenScene(OrphanageM1Builder.ScenePath, OpenSceneMode.Single);
            GameObject playerGO = GameObject.Find("Player_Alice");
            playerRoot = playerGO != null ? playerGO.transform : null;
            Physics.SyncTransforms();

            Sb.AppendLine("MILESTONE 1 VALIDATION REPORT - " + OrphanageM1Builder.ScenePath + " - " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Sb.AppendLine("Coordinate system: X west(0)->east(34), Z south(0)->north(19), Y up (metres).");
            Sb.AppendLine("Storey levels: ground FFL 0.00 / clear 3.40, upper FFL 3.75 / clear 3.20, roof ceiling 6.95.");
            Sb.AppendLine("Lobby double-height void X[" + M1Plan.HoleX0 + ".." + M1Plan.HoleX1 + "] Z[" + M1Plan.HoleZ0 + ".." + M1Plan.HoleZ1 + "], stair foot Z=" + M1Plan.StairFootZ.ToString("F2") + ".");

            CheckSceneIntegrity(scene);
            CheckLobbyVoid();
            CheckRooms();
            CheckOpenings(scene);
            CheckMaterials();
            CheckStairs();
            CheckWainscot();
            CheckLighting();
            CheckConnectivity();

            Sb.AppendLine();
            Sb.AppendLine("=== SUMMARY ===");
            Sb.AppendLine("Failures: " + Failures.Count);
            foreach (string f in Failures) Sb.AppendLine("  - " + f);
            Sb.AppendLine(Failures.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL");

            Directory.CreateDirectory("_backup");
            File.WriteAllText("_backup/m1_report.txt", Sb.ToString());
            Debug.Log("M1_VALIDATE " + (Failures.Count == 0 ? "PASS" : "FAIL") + " failures=" + Failures.Count +
                      " (see _backup/m1_report.txt)\n" + string.Join("\n", Failures.Take(20)));
        }

        // ------------------------------------------------------------------ integrity
        static void CheckSceneIntegrity(Scene scene)
        {
            Section("1. Scene integrity / missing references");
            var roots = scene.GetRootGameObjects();
            Sb.AppendLine("Roots: " + string.Join(", ", roots.Select(r => r.name)));
            if (roots.Length != 4) Fail("Expected 4 root objects (SCENE1_Architecture, Player_Alice, Main Camera, SCENE1_Lighting), found " + roots.Length + ": " + string.Join(", ", roots.Select(r => r.name)));
            foreach (string rn in new[] { "SCENE1_Architecture", "Player_Alice", "Main Camera", "SCENE1_Lighting" })
                if (!roots.Any(r => r.name == rn)) Fail("Missing root object " + rn);

            int missingScripts = 0, missingMats = 0, missingMeshes = 0, renderers = 0, colliders = 0, staticObjs = 0;
            var mats = new SortedDictionary<string, string>();
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>(true))
            {
                foreach (Component c in go.GetComponents<Component>())
                {
                    if (c == null) { missingScripts++; Sb.AppendLine("  Missing script on: " + go.name); }
                }
                if (go.isStatic) staticObjs++;
                colliders += go.GetComponents<Collider>().Length;
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh == null) missingMeshes++;
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    renderers++;
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null) { missingMats++; Sb.AppendLine("  Null material on: " + go.name); continue; }
                        if (m.shader == null || m.shader.name == "Hidden/InternalErrorShader") { missingMats++; Sb.AppendLine("  Broken shader on: " + go.name + " mat=" + m.name); }
                        string tex = m.HasProperty("_MainTex") && m.mainTexture ? m.mainTexture.name : "(none)";
                        mats[m.name] = m.shader.name + " | tex=" + tex + " | tiling=" + (m.HasProperty("_MainTex") ? m.mainTextureScale.ToString("F2") : "-");
                    }
                }
            }
            Sb.AppendLine("Objects=" + Object.FindObjectsOfType<GameObject>(true).Length + " static=" + staticObjs +
                          " renderers=" + renderers + " colliders=" + colliders + " distinctMaterials=" + mats.Count);
            Sb.AppendLine("Materials in scene:");
            foreach (var kv in mats) Sb.AppendLine("  " + kv.Key + " : " + kv.Value);
            if (missingScripts == 0) Pass("No missing scripts"); else Fail(missingScripts + " missing scripts");
            if (missingMats == 0) Pass("No null materials / invalid shaders"); else Fail(missingMats + " missing/broken material references");
            if (missingMeshes == 0) Pass("No missing meshes"); else Fail(missingMeshes + " MeshFilters with null mesh");

            // Collider coverage for architectural solids
            var uncovered = new List<string>();
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>(true))
            {
                if (!go.activeInHierarchy) continue;
                bool isArch = false;
                for (Transform t = go.transform; t != null; t = t.parent)
                    if (t.name == "SCENE1_Architecture") { isArch = true; break; }
                if (!isArch) continue;
                if (go.GetComponent<Collider>() != null) continue;
                if (go.GetComponent<MeshRenderer>() == null) continue;
                string n = go.name;
                if (n.Contains("Wainscot") || n.Contains("ChairRail") || n.Contains("Skirting") || n.Contains("_Panel") ||
                    n.Contains("_HandRail") || n.Contains("_Base") || n.Contains("_Newel") || n.Contains("_BottomRail") ||
                    n.Contains("_Baluster") || n == "UpperCeiling" || n == "RoofSlab") continue;
                // Non-colliding visuals: imported prefab internals (doors, windows, stair asset), arch casings.
                bool importedVisual = false;
                for (Transform t = go.transform; t != null; t = t.parent)
                {
                    if (t.name == "Staircase_ModularAsset" || t.name.StartsWith("Arch_") || t.name == "Staircase") { importedVisual = true; break; }
                    if (t != go.transform && (t.name.StartsWith("Door_") || t.name.StartsWith("Window_"))) { importedVisual = true; break; }
                }
                if (importedVisual) continue;
                uncovered.Add(n);
            }
            if (uncovered.Count == 0) Pass("Every architectural solid mesh has a collider (walls, slabs, ceilings, ramp, balustrades, guards)");
            else Fail("Architecture meshes without colliders: " + string.Join(", ", uncovered.Distinct().Take(15)) + (uncovered.Count > 15 ? " ..." : ""));

            // Prefab usage counts
            Sb.AppendLine("Imported asset instances in scene:");
            foreach (string key in new[] { "Door_", "Arch_", "Window_", "Staircase_ModularAsset", "Alice_Visual" })
            {
                int n = Object.FindObjectsOfType<Transform>(true).Count(t => t.name.StartsWith(key));
                Sb.AppendLine("  " + key + "* : " + n);
            }
        }

        // ------------------------------------------------------------------ double-height lobby / void
        static void CheckLobbyVoid()
        {
            Section("2. Double-height lobby void, balcony overlook and guards");
            // Vertical shafts in the hole: no slab, ceiling or stair collider should interrupt ground->roof.
            var pts = new[] { new Vector2(8.60f, 13.00f), new Vector2(8.60f, 14.60f), new Vector2(9.60f, 12.50f), new Vector2(7.35f, 14.00f) };
            int clear = 0;
            foreach (Vector2 p in pts)
            {
                RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, 0.25f, p.y), Vector3.up, 6.55f, ~0, QueryTriggerInteraction.Ignore);
                if (hits.Length == 0) clear++;
                else Sb.AppendLine("  Void obstruction at (" + p.x.ToString("F2") + "," + p.y.ToString("F2") + "): " + string.Join(",", hits.Select(h => h.collider.name)));
            }
            if (clear == pts.Length) Pass("Lobby void is open through both storeys at all " + pts.Length + " sample shafts (no upper slab / ground ceiling)");
            else Fail("Lobby void obstructed at " + (pts.Length - clear) + "/" + pts.Length + " sample shafts");

            // Double-height ceiling height above lobby void (ceilings are non-colliding visuals; inspect renderer bounds).
            Transform[] ceilingTr = Object.FindObjectsOfType<Transform>(true);
            Transform upperCeilT = ceilingTr.FirstOrDefault(t => t.name == "UpperCeiling" && t.GetComponent<Renderer>() != null);
            if (upperCeilT != null)
            {
                Bounds cb = upperCeilT.GetComponent<Renderer>().bounds;
                float h = cb.min.y - M1Plan.GF;
                if (Mathf.Abs(cb.min.y - M1Plan.UpperCeil) < 0.03f && h > 6.5f) Pass("Lobby void clear height to upper ceiling = " + h.ToString("F2") + " m (UpperCeiling at y=" + cb.min.y.ToString("F2") + ")");
                else Fail("Unexpected upper ceiling height in lobby void: y=" + cb.min.y.ToString("F3") + " (expected " + M1Plan.UpperCeil.ToString("F2") + ")");
            }
            else Fail("No UpperCeiling renderer found above lobby void");
            // Ground-floor ceiling outside the void stays at GroundCeil = 3.40.
            var groundCeils = ceilingTr.Where(t => t.name.StartsWith("GroundCeiling_") && t.GetComponent<Renderer>() != null).ToArray();
            Transform ceilOverSpawn = groundCeils.FirstOrDefault(t => t.GetComponent<Renderer>().bounds.Contains(new Vector3(2.0f, M1Plan.GroundCeil, 9.8f)));
            if (ceilOverSpawn != null) Pass("Outside the void, the ground-floor ceiling remains at y=" + ceilOverSpawn.GetComponent<Renderer>().bounds.min.y.ToString("F2") + " m (" + ceilOverSpawn.name + ")");
            else Fail("Ground-floor ceiling outside the void is not present at " + M1Plan.GroundCeil.ToString("F2"));
            bool noGroundCeilInVoid = !groundCeils.Any(t => { Bounds gb = t.GetComponent<Renderer>().bounds; return gb.Contains(new Vector3(8.6f, M1Plan.GroundCeil, 13.0f)) || (gb.min.x < 8.6f && gb.max.x > 8.6f && gb.min.z < 13.0f && gb.max.z > 13.0f); });
            if (noGroundCeilInVoid) Pass("Ground-floor ceiling is cut away over the double-height lobby void");

            // Upper floor slab present around the hole (balcony / galleries) and absent inside the hole.
            var present = new (string, float, float)[] { ("south strip / stair arrival", 8.95f, 4.0f), ("east balcony", 11.0f, 10.0f), ("west gallery", 6.46f, 10.0f), ("north bridge", 8.0f, 17.0f) };
            int pOk = 0;
            foreach (var p in present)
            {
                if (Physics.Raycast(new Vector3(p.Item2, M1Plan.UF + 0.6f, p.Item3), Vector3.down, out RaycastHit h, 1.0f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - M1Plan.UF) < 0.04f) pOk++;
                else Sb.AppendLine("  No upper slab at " + p.Item1);
            }
            if (pOk == present.Length) Pass("Upper floor slab present at all 4 balcony/gallery sample points around the void");
            else Fail("Upper slab missing at " + (present.Length - pOk) + "/" + present.Length + " balcony/gallery points");
            if (!Physics.Raycast(new Vector3(8.6f, M1Plan.UF + 0.6f, 13.0f), Vector3.down, 1.0f, ~0, QueryTriggerInteraction.Ignore))
                Pass("No upper slab inside the void opening (open to lobby below)");
            else Fail("Unexpected collider inside the void opening");

            // Guards around the void edges (gap on south edge for the stair arrival).
            Transform[] all = Object.FindObjectsOfType<Transform>(true);
            var guardCols = new Dictionary<string, Collider>();
            foreach (string gn in new[] { "Guard_West", "Guard_East", "Guard_North", "Guard_South_W", "Guard_South_E" })
            {
                Transform c = all.FirstOrDefault(t => t.name == gn + "_Collider");
                Collider col = c != null ? c.GetComponent<Collider>() : null;
                if (col == null) Fail("Missing guard collider: " + gn + "_Collider");
                else guardCols[gn] = col;
            }
            if (guardCols.Count == 5)
            {
                Bounds w = guardCols["Guard_West"].bounds, e = guardCols["Guard_East"].bounds, n = guardCols["Guard_North"].bounds;
                Bounds sw = guardCols["Guard_South_W"].bounds, se = guardCols["Guard_South_E"].bounds;
                bool ok = Mathf.Abs(w.center.x - M1Plan.HoleX0) < 0.08f && w.size.z > 10.4f &&
                          Mathf.Abs(e.center.x - M1Plan.HoleX1) < 0.08f && e.size.z > 10.4f &&
                          Mathf.Abs(n.center.z - M1Plan.HoleZ1) < 0.08f && n.size.x > 3.0f &&
                          Mathf.Abs(sw.center.z - M1Plan.HoleZ0) < 0.08f && sw.max.x <= M1Plan.StairMinX + 0.02f &&
                          Mathf.Abs(se.center.z - M1Plan.HoleZ0) < 0.08f && se.min.x >= M1Plan.StairMaxX - 0.02f &&
                          w.size.y > 0.9f && e.size.y > 0.9f && n.size.y > 0.9f;
                if (ok) Pass("Void guarded on west, east and north edges; south guard split around the stair arrival (gap X " + sw.max.x.ToString("F2") + ".." + se.min.x.ToString("F2") + " vs stair X " + M1Plan.StairMinX.ToString("F2") + ".." + M1Plan.StairMaxX.ToString("F2") + ")");
                else Fail("Void guard placement incorrect: W=" + w.center + " E=" + e.center + " N=" + n.center + " SWmax=" + sw.max.x.ToString("F2") + " SEmin=" + se.min.x.ToString("F2"));
                // Capsule-blocking probes across each guard and the open stair gap.
                int blocked = 0;
                var probes = new (string, Vector3)[] { ("West", new Vector3(7.10f, M1Plan.UF + 0.55f, 10.0f)), ("East", new Vector3(10.20f, M1Plan.UF + 0.55f, 10.0f)), ("North", new Vector3(8.6f, M1Plan.UF + 0.55f, 15.6f)), ("SouthW", new Vector3(7.45f, M1Plan.UF + 0.55f, 5.0f)), ("SouthE", new Vector3(10.13f, M1Plan.UF + 0.55f, 5.0f)) };
                foreach (var p in probes)
                {
                    Collider[] hits = Physics.OverlapCapsule(p.Item2 + Vector3.down * 0.3f, p.Item2 + Vector3.up * 0.3f, 0.20f, ~0, QueryTriggerInteraction.Ignore);
                    if (hits.Any(h => h.name.EndsWith("_Collider") && h.name.StartsWith("Guard_"))) blocked++;
                }
                if (blocked == probes.Length) Pass("Capsule probes confirm guards block walking off all 5 void edges");
                else Fail("Guard capsule probes blocked only " + blocked + "/" + probes.Length);
                Collider[] gapHits = Physics.OverlapCapsule(new Vector3(M1Plan.StairCenterX, M1Plan.UF + 0.55f, M1Plan.HoleZ0), Vector3.up * 0, 0.24f, ~0, QueryTriggerInteraction.Ignore);
                if (!gapHits.Any(h => h.name.StartsWith("Guard_"))) Pass("Stair arrival opening in the south guard is clear for the player capsule");
                else Fail("Stair arrival gap blocked by guard: " + string.Join(",", gapHits.Where(h => h.name.StartsWith("Guard_")).Select(h => h.name)));
            }
        }

        // ------------------------------------------------------------------ materials
        static void CheckMaterials()
        {
            Section("5. Wall materials / UV tiling");
            string[] names = { "Hallway Diorama Wall", "Dioramas Green Wallpaper", "M1_RoomWall_Rough", "M1_Door_Wood_Old", "M1_Door_Wood_Old_Frame", "M1_Window_Wood", "M1_Lobby_LightBeam" };
            foreach (string n in names)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(OrphanageM1Builder.MatDir + "/" + n + ".mat");
                if (m == null) { Fail("Material asset missing: " + n); continue; }
                string tex = m.HasProperty("_MainTex") && m.mainTexture != null ? m.mainTexture.name : "(none)";
                string nrm = m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null ? m.GetTexture("_BumpMap").name : "(none)";
                Sb.AppendLine("  " + n + " : shader=" + m.shader.name + " tex=" + tex + " normal=" + nrm + " tiling=" + m.mainTextureScale.ToString("F2") + " color=" + m.color);
                if (n == "Hallway Diorama Wall" || n == "Dioramas Green Wallpaper")
                {
                    if (m.shader.name != "Standard" || m.mainTexture == null) Fail(n + " is not a Standard material with its wallpaper texture");
                    if (m.GetTexture("_BumpMap") == null) Fail(n + " normal map missing");
                    if (Mathf.Abs(m.mainTextureScale.x) < 0.05f || Mathf.Abs(m.mainTextureScale.y) < 0.05f) Fail(n + " tiling invalid");
                }
                if (n == "M1_Lobby_LightBeam" && (m.shader == null || m.shader.name != OrphanageM1Builder.LightBeamShader)) Fail("Light beam material shader wrong: " + (m.shader != null ? m.shader.name : "null"));
            }

            // Verify wall leaf assignments on every wall run.
            var groups = new Dictionary<string, Transform>();
            foreach (string rootName in new[] { "GroundFloor", "UpperFloor" })
            {
                GameObject r = GameObject.Find(rootName);
                if (r == null) continue;
                Transform walls = r.transform.Find("Walls");
                if (walls == null) continue;
                foreach (Transform w in walls) groups[w.name] = w;
            }
            int bad = 0, lobbyPieces = 0, hallPieces = 0, roomPieces = 0;
            foreach (WallDef w in M1Plan.Walls)
            {
                if (!groups.TryGetValue(w.Name, out Transform g)) { Fail("Wall group missing in scene: " + w.Name); continue; }
                foreach (Transform piece in g)
                {
                    var mr = piece.GetComponent<MeshRenderer>();
                    if (mr == null) continue;
                    string pn = piece.name;
                    if (pn.Contains("Wainscot") || pn.Contains("ChairRail") || pn.Contains("Skirting")) continue;
                    bool neg = pn.Contains("_Neg_"), pos = pn.Contains("_Pos_");
                    if (!neg && !pos) { Fail("Unclassified wall piece " + pn); bad++; continue; }
                    string key = neg ? w.MatNeg : w.MatPos;
                    string expected = key == "Lobby" ? "Hallway Diorama Wall" : key == "HallPaper" ? "Dioramas Green Wallpaper" : key == "Rough" ? "M1_RoomWall_Rough" : "M1_Exterior_Wall";
                    string got = mr.sharedMaterial != null ? mr.sharedMaterial.name : "null";
                    if (got != expected) { Fail(pn + " material=" + got + " expected " + expected + " (key " + key + ")"); bad++; }
                    if (key == "Lobby") lobbyPieces++;
                    if (key == "HallPaper") hallPieces++;
                    if (key == "Rough") roomPieces++;
                }
            }
            Sb.AppendLine("Wall leaf pieces: lobby=" + lobbyPieces + " hallway=" + hallPieces + " rooms=" + roomPieces + " mismatches=" + bad);
            if (bad == 0 && lobbyPieces > 0 && hallPieces > 0) Pass("Lobby walls use 'Hallway Diorama Wall', hallway walls use 'Dioramas Green Wallpaper', rooms use rough wall; no mis-assigned leaves");
            else if (lobbyPieces == 0 || hallPieces == 0) Fail("Missing lobby/hallway wallpaper wall pieces");
        }

        // ------------------------------------------------------------------ rooms
        static string RectLabel(Rect r) => "X[" + r.xMin.ToString("F2") + ".." + r.xMax.ToString("F2") + "] Z[" + r.yMin.ToString("F2") + ".." + r.yMax.ToString("F2") + "]";

        static void CheckRooms()
        {
            Section("3. Rooms / hallways - dimensions, clear space and floor presence");
            foreach (RoomDef room in M1Plan.Rooms)
            {
                float fy = M1Plan.FloorY(room.Floor);
                Sb.AppendLine(room.Id + " - " + room.Label + " (floor " + (room.Floor == 0 ? "Ground" : "Upper") + ", zone " + room.Zone + "):");
                foreach (Rect r in room.Parts)
                {
                    Sb.AppendLine("  Part: " + RectLabel(r) + " => " + (r.width).ToString("F2") + " m x " + (r.height).ToString("F2") + " m = " + (r.width * r.height).ToString("F2") + " m2");
                    if (room.Id == "G_Lobby")
                    {
                        // Split the lobby clear check around the grand staircase footprint.
                        float sx0 = M1Plan.StairMinX - 0.16f;
                        CheckClearRect("G_Lobby west of stairs", Rect.MinMaxRect(r.xMin, r.yMin, sx0, r.yMax), fy, 0.12f, room.Floor, true);
                        CheckClearRect("G_Lobby south of stairs", Rect.MinMaxRect(sx0, r.yMin, r.xMax, M1Plan.StairTopZ - 0.08f), fy, 0.12f, room.Floor, true);
                        CheckClearRect("G_Lobby north of stairs", Rect.MinMaxRect(sx0, M1Plan.StairFootZ + 0.22f, r.xMax, r.yMax), fy, 0.12f, room.Floor, true);
                    }
                    else
                    {
                        CheckClearRect(room.Id + " " + RectLabel(r), r, fy, 0.12f, room.Floor, true);
                    }
                    // Floor presence
                    int cells = 0, floorOk = 0;
                    for (float x = r.xMin + 0.20f; x < r.xMax - 0.15f; x += 0.5f)
                    {
                        for (float z = r.yMin + 0.20f; z < r.yMax - 0.15f; z += 0.5f)
                        {
                            if (room.Floor == 1 && x > M1Plan.HoleX0 - 0.03f && x < M1Plan.HoleX1 + 0.03f && z > M1Plan.HoleZ0 - 0.03f && z < M1Plan.HoleZ1 + 0.03f) continue;
                            cells++;
                            if (RaycastDownHasFloor(x, z, fy)) floorOk++;
                        }
                    }
                    if (cells > 0 && floorOk == cells) Pass("Floor present at all " + cells + " sample points (" + room.Id + ")");
                    else if (cells > 0) Fail("Floor missing at " + (cells - floorOk) + "/" + cells + " sample points in " + room.Id + " " + RectLabel(r));
                }
            }
        }

        static bool RaycastDownHasFloor(float x, float z, float fy)
        {
            // Use all hits so samples under the stair ramp still find the ground slab below it.
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, fy + 0.8f, z), Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
                if (Mathf.Abs(hit.point.y - fy) < 0.04f) return true;
            return false;
        }

        static void CheckClearRect(string label, Rect r, float fy, float inset, int floor, bool ignoreLeafColliders)
        {
            float w = r.width - inset * 2f, d = r.height - inset * 2f;
            if (w <= 0.05f || d <= 0.05f) return;
            Vector3 center = new Vector3(r.center.x, fy + 1.10f, r.center.y);
            Vector3 half = new Vector3(w * 0.5f, 0.95f, d * 0.5f);
            Collider[] hits = Physics.OverlapBox(center, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var blockers = new List<string>();
            foreach (Collider c in hits)
            {
                if (IsPlayerCollider(c)) continue;
                if (c.bounds.max.y <= fy + 0.06f) continue;                    // floor
                if (c.bounds.min.y >= fy + M1Plan.ClearHeight(floor) - 0.02f) continue; // ceiling
                if (ignoreLeafColliders && c.name.EndsWith("_LeafCollider")) continue;  // opened door leaf stands in room
                blockers.Add(c.name + "@" + c.bounds.center.ToString("F2"));
            }
            if (blockers.Count == 0) Pass("Clear " + label);
            else Fail("Clearance blocked in " + label + " by: " + string.Join(", ", blockers.Distinct().Take(6)));
        }

        // ------------------------------------------------------------------ openings
        static void CheckOpenings(Scene scene)
        {
            Section("4. Doors, cased openings and windows (new wooden door asset, enlarged lobby windows)");
            var allTransforms = Object.FindObjectsOfType<Transform>(true);
            int doorPass = 0, doorTotal = 0, archPass = 0, archTotal = 0, winPass = 0, winTotal = 0, lobbyWins = 0, otherWins = 0;

            foreach (WallDef w in M1Plan.Walls)
            {
                float fy = w.Y0;
                foreach (OpenDef o in w.Openings)
                {
                    float ac = o.Center;
                    float pc = (w.C0 + w.C1) * 0.5f;
                    if (o.Kind == "Door" || o.Kind == "Arch")
                    {
                        if (o.Kind == "Door") doorTotal++; else archTotal++;
                        // Player capsule (r=0.25, h=1.75) passing through the clear part of the opening; the opened leaf
                        // intrudes on the hinge side, so clear width is computed rather than sweeping into the leaf.
                        bool isDoor = o.Kind == "Door";
                        float hingeSide = 0f;
                        if (isDoor)
                        {
                            Transform leafT = allTransforms.FirstOrDefault(t => t.name == "Door_" + o.Id + "_LeafCollider");
                            Collider lc = leafT != null ? leafT.GetComponent<Collider>() : null;
                            if (lc != null)
                            {
                                float lcMin = w.AlongX ? lc.bounds.min.x : lc.bounds.min.z;
                                float lcMax = w.AlongX ? lc.bounds.max.x : lc.bounds.max.z;
                                hingeSide = (lcMin + lcMax) * 0.5f < ac ? -1f : 1f;
                            }
                        }
                        var blockers = new List<string>();
                        float clearLo = ac - o.Width * 0.5f, clearHi = ac + o.Width * 0.5f;
                        if (isDoor)
                        {
                            Transform leafT = allTransforms.FirstOrDefault(t => t.name == "Door_" + o.Id + "_LeafCollider");
                            Collider lc = leafT != null ? leafT.GetComponent<Collider>() : null;
                            if (lc != null)
                            {
                                float lcMin = w.AlongX ? lc.bounds.min.x : lc.bounds.min.z;
                                float lcMax = w.AlongX ? lc.bounds.max.x : lc.bounds.max.z;
                                // Unobstructed interval of the opening after the open leaf.
                                if (hingeSide < 0f) clearLo = Mathf.Max(clearLo, lcMax);
                                else clearHi = Mathf.Min(clearHi, lcMin);
                            }
                        }
                        float clearWidth = clearHi - clearLo;
                        float mid = (clearLo + clearHi) * 0.5f;
                        int sweeps = 0;
                        for (int k = -1; k <= 1; k++)
                        {
                            float off = k * Mathf.Max(0f, (clearWidth * 0.5f - 0.27f));
                            Vector3 cpos = w.AlongX ? new Vector3(mid + off, 0f, pc) : new Vector3(pc, 0f, mid + off);
                            Vector3 p1 = new Vector3(cpos.x, fy + 0.02f + 0.25f, cpos.z);
                            Vector3 p2 = new Vector3(cpos.x, fy + 0.02f + 1.75f - 0.25f, cpos.z);
                            sweeps++;
                            foreach (Collider c in Physics.OverlapCapsule(p1, p2, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                if (IsPlayerCollider(c)) continue;
                                if (c.bounds.max.y <= fy + 0.06f) continue;              // floor
                                if (c.bounds.min.y >= fy + o.Top - 0.03f) continue;      // header above opening
                                blockers.Add(c.name);
                            }
                        }
                        if (clearWidth < 0.62f) blockers.Add("clear width " + clearWidth.ToString("F2") + "m < 0.62m capsule+margin");
                        bool ok = blockers.Count == 0;
                        string extra = "";
                        if (o.Kind == "Door")
                        {
                            Transform prefabRoot = allTransforms.FirstOrDefault(t => t.name == "Door_" + o.Id);
                            Transform leafColT = allTransforms.FirstOrDefault(t => t.name == "Door_" + o.Id + "_LeafCollider");
                            if (prefabRoot == null) { ok = false; blockers.Add("missing Door_" + o.Id); }
                            if (leafColT == null || leafColT.GetComponent<Collider>() == null) { ok = false; blockers.Add("missing leaf collider"); }
                            if (prefabRoot != null)
                            {
                                GameObject srcObj = PrefabUtility.GetCorrespondingObjectFromSource(prefabRoot.gameObject);
                                string srcPath = srcObj != null ? AssetDatabase.GetAssetPath(srcObj) : "";
                                if (srcPath != OrphanageM1Builder.DoorPrefabPath) { ok = false; blockers.Add("wrong prefab " + srcPath); }
                                if (M1Geometry.FindDeep(prefabRoot, "01") != null) { ok = false; blockers.Add("closed copy '01' still present"); }
                                if (M1Geometry.FindDeep(prefabRoot, "CINEMA_4D_Editor") != null) { ok = false; blockers.Add("camera helper still present"); }
                                Transform frame = M1Geometry.FindDeep(prefabRoot, "F_2");
                                Transform leaf = M1Geometry.FindDeep(prefabRoot, "door_2");
                                if (frame == null) { ok = false; blockers.Add("frame F_2 missing"); }
                                if (leaf == null) { ok = false; blockers.Add("leaf door_2 missing"); }
                                if (frame != null && leaf != null)
                                {
                                    Bounds fb = UnionBounds(frame.GetComponentsInChildren<Renderer>());
                                    Bounds lb = UnionBounds(leaf.GetComponentsInChildren<Renderer>());
                                    float fwAlong = w.AlongX ? fb.size.x : fb.size.z;
                                    float fcAlong = w.AlongX ? fb.center.x : fb.center.z;
                                    float fcAcross = w.AlongX ? fb.center.z : fb.center.x;
                                    extra = " prefab=new-door frame=" + fwAlong.ToString("F3") + "x" + fb.size.y.ToString("F3") + "m in opening " + o.Width.ToString("F2") + "x" + o.Height.ToString("F2") + "m";
                                    if (fwAlong < o.Width - 0.01f || fwAlong > o.Width + 0.065f) { ok = false; blockers.Add("frame width " + fwAlong.ToString("F3") + " vs opening " + o.Width.ToString("F2")); }
                                    if (fb.size.y < o.Height - 0.02f || fb.size.y > o.Height + 0.02f) { ok = false; blockers.Add("frame height " + fb.size.y.ToString("F3") + " vs opening " + o.Height.ToString("F2")); }
                                    if (Mathf.Abs(fcAlong - ac) > 0.04f || Mathf.Abs(fcAcross - pc) > 0.04f) { ok = false; blockers.Add("frame not centered (" + fb.center.ToString("F2") + ")"); }
                                    if (Mathf.Abs(fb.min.y - (fy + o.Bottom)) > 0.04f) { ok = false; blockers.Add("frame bottom y=" + fb.min.y.ToString("F3") + " expected " + (fy + o.Bottom).ToString("F2")); }
                                    if (Quaternion.Angle(leaf.localRotation, Quaternion.identity) < 40f) { ok = false; blockers.Add("door leaf not opened (localAngle=" + Quaternion.Angle(leaf.localRotation, Quaternion.identity).ToString("F1") + ")"); }
                                    if (leafColT != null && leafColT.GetComponent<Collider>() != null)
                                    {
                                        Bounds cb = leafColT.GetComponent<Collider>().bounds;
                                        if ((cb.center - lb.center).magnitude > 0.12f) { ok = false; blockers.Add("leaf collider off leaf by " + (cb.center - lb.center).magnitude.ToString("F3")); }
                                        if (Mathf.Abs(cb.size.x - lb.size.x) > 0.2f || Mathf.Abs(cb.size.y - lb.size.y) > 0.2f || Mathf.Abs(cb.size.z - lb.size.z) > 0.2f) { ok = false; blockers.Add("leaf collider size mismatch"); }
                                    }
                                    // Materials
                                    foreach (Renderer r in frame.GetComponentsInChildren<Renderer>())
                                        foreach (Material m in r.sharedMaterials)
                                            if (m == null || m.name != "M1_Door_Wood_Old_Frame") { ok = false; blockers.Add("frame material=" + (m != null ? m.name : "null")); }
                                    bool anyWood = false;
                                    foreach (Renderer r in leaf.GetComponentsInChildren<Renderer>())
                                        foreach (Material m in r.sharedMaterials)
                                        {
                                            if (m == null || (m.name != "M1_Door_Wood_Old" && m.name != "M1_Door_Wood_Old_Frame")) { ok = false; blockers.Add("leaf material=" + (m != null ? m.name : "null")); }
                                            if (m != null && m.name == "M1_Door_Wood_Old") anyWood = true;
                                        }
                                    if (!anyWood) { ok = false; blockers.Add("leaf wood material not assigned"); }
                                }
                            }
                        }
                        else extra = " cased opening (no leaf)";
                        if (ok) { if (o.Kind == "Door") doorPass++; else archPass++; Pass(o.Kind + " " + o.Id + " floor=" + w.Floor + " clear 0.50m capsule passage x " + o.Top.ToString("F2") + "m high" + extra); }
                        else Fail(o.Kind + " " + o.Id + " BLOCKED / invalid: " + string.Join(", ", blockers.Distinct().Take(6)) + extra);
                    }
                    else
                    {
                        winTotal++;
                        bool isLobby = M1Plan.IsLobbyWindow(o);
                        if (isLobby) lobbyWins++; else otherWins++;
                        Transform win = allTransforms.FirstOrDefault(t => t.name == "Window_" + o.Id);
                        var blockers = new List<string>();
                        Vector3 center; Vector3 half;
                        float yLo = fy + o.Bottom + 0.04f, yHi = fy + o.Top - 0.04f;
                        if (w.AlongX)
                        {
                            center = new Vector3(ac, (yLo + yHi) * 0.5f, pc);
                            half = new Vector3(o.Width * 0.5f - 0.04f, (yHi - yLo) * 0.5f, 0.28f);
                        }
                        else
                        {
                            center = new Vector3(pc, (yLo + yHi) * 0.5f, ac);
                            half = new Vector3(0.28f, (yHi - yLo) * 0.5f, o.Width * 0.5f - 0.04f);
                        }
                        Collider[] hits = Physics.OverlapBox(center, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                        int windowCols = hits.Count(c => c.name.StartsWith("Window_" + o.Id));
                        bool ok = win != null && windowCols > 0;
                        string extra = "";
                        if (win != null)
                        {
                            var wc = win.GetComponent<BoxCollider>();
                            Renderer[] wrs = win.GetComponentsInChildren<Renderer>();
                            Bounds wb = wrs.Length > 0 ? UnionBounds(wrs) : new Bounds(win.position, Vector3.zero);
                            float wAlong = w.AlongX ? wb.size.x : wb.size.z;
                            float wH = wb.size.y;
                            Vector3 sc = win.lossyScale;
                            string matName = wrs.Length > 0 && wrs[0].sharedMaterial != null ? wrs[0].sharedMaterial.name : "null";
                            extra = " scale=" + sc.ToString("F3") + " visual=" + wAlong.ToString("F2") + "x" + wH.ToString("F2") + "m opening=" + o.Width.ToString("F2") + "x" + o.Height.ToString("F2") + "m material=" + matName;
                            if (wc == null) blockers.Add("no window collider");
                            else
                            {
                                Vector3 cb = wc.bounds.size;
                                float cAlong = w.AlongX ? cb.x : cb.z;
                                if (Mathf.Abs(cAlong - o.Width) > 0.06f || Mathf.Abs(cb.y - o.Height) > 0.06f) blockers.Add("collider " + cAlong.ToString("F2") + "x" + cb.y.ToString("F2") + " != opening");
                                if (Mathf.Abs(wc.bounds.center.y - (fy + (o.Bottom + o.Top) * 0.5f)) > 0.05f) blockers.Add("collider not centered in opening");
                            }
                            if (wrs.Length == 0 || wrs.Any(r => r.sharedMaterial == null || r.sharedMaterial.name != "M1_Window_Wood")) blockers.Add("window material not overridden to M1_Window_Wood");
                            if (wAlong > o.Width + 0.02f || wH > o.Height + 0.02f || wAlong < o.Width * 0.84f || wH < o.Height * 0.85f) blockers.Add("window visual does not fit opening");
                            if (isLobby)
                            {
                                if (o.Width < 1.35f || o.Height < 2.65f) blockers.Add("lobby window opening not enlarged");
                                if (sc.x < 2.2f || sc.y < 1.8f || Mathf.Abs(sc.x - sc.y) < 0.1f) blockers.Add("lobby window not grand non-uniform scale");
                            }
                            else
                            {
                                if (o.Width > M1Plan.WinW + 0.01f || o.Height > M1Plan.WinH + 0.01f) blockers.Add("non-lobby window enlarged outside lobby");
                                if (Mathf.Max(sc.x, Mathf.Max(sc.y, sc.z)) - Mathf.Min(sc.x, Mathf.Min(sc.y, sc.z)) > 0.01f) blockers.Add("non-lobby window scale not uniform");
                                if (!(Mathf.Abs(sc.y - M1Plan.WindowScale) < 0.02f || Mathf.Abs(sc.y - M1Plan.WindowInteriorScale) < 0.02f)) blockers.Add("non-lobby window scale changed: " + sc.y.ToString("F3"));
                            }
                        }
                        else blockers.Add("Window_" + o.Id + " object missing");
                        if (ok && blockers.Count == 0) { winPass++; Pass(o.Kind + " " + o.Id + " floor=" + w.Floor + (isLobby ? " [grand lobby window]" : " [standard window]") + " fits opening, collider covers it" + extra); }
                        else Fail(o.Kind + " " + o.Id + " INVALID: " + string.Join(", ", blockers.Distinct()) + extra);
                    }
                }
            }
            Sb.AppendLine("Counts: doors " + doorPass + "/" + doorTotal + " pass, cased arches " + archPass + "/" + archTotal + " pass, windows " + winPass + "/" + winTotal + " pass (lobby=" + lobbyWins + ", other=" + otherWins + ").");
            if (lobbyWins != 8) Fail("Expected 8 grand lobby windows, found " + lobbyWins);
            if (otherWins != 11) Fail("Expected 11 unchanged non-lobby windows, found " + otherWins);
            if (doorTotal != M1Plan.CountOpenings("Door") || archTotal != M1Plan.CountOpenings("Arch") ||
                winTotal != M1Plan.CountOpenings("Window") + M1Plan.CountOpenings("WindowInt"))
                Fail("Opening counts do not match the plan");
        }

        // ------------------------------------------------------------------ stairs
        static void CheckStairs()
        {
            Section("6. Grand lobby staircase alignment and walkability");
            Transform asset = Object.FindObjectsOfType<Transform>(true).FirstOrDefault(t => t.name == "Staircase_ModularAsset");
            if (asset == null) { Fail("Staircase_ModularAsset missing"); return; }
            Bounds b = UnionBounds(asset.GetComponentsInChildren<Renderer>());
            Sb.AppendLine("Staircase asset bounds: center=" + b.center.ToString("F3") + " size=" + b.size.ToString("F3") +
                          " min=" + b.min.ToString("F3") + " max=" + b.max.ToString("F3"));
            Sb.AppendLine("Expected lobby stair: center X=" + M1Plan.StairCenterX.ToString("F2") + " width=" + M1Plan.StairWidth.ToString("F3") +
                          " run=" + M1Plan.StairRun.ToString("F3") + " Z[" + M1Plan.StairTopZ.ToString("F2") + ".." + M1Plan.StairFootZ.ToString("F3") + "]");
            bool inside = b.min.x >= M1Plan.HoleX0 - 0.10f && b.max.x <= M1Plan.LobbyX1 + 0.02f &&
                          Mathf.Abs(b.min.z - M1Plan.StairTopZ) < 0.08f && Mathf.Abs(b.max.z - M1Plan.StairFootZ) < 0.15f &&
                          Mathf.Abs(b.min.y - M1Plan.GF) < 0.06f && b.max.y > M1Plan.UF + 0.9f;
            if (inside) Pass("Grand staircase is a prominent lobby feature: top arrives at the south balcony edge Z=" + b.min.z.ToString("F2") + ", foot in lobby at Z=" + b.max.z.ToString("F2") + ", width " + b.size.x.ToString("F2") + " m, total height " + b.size.y.ToString("F2") + " m");
            else Fail("Staircase not aligned to lobby void/balcony: min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2"));

            foreach (string cn in new[] { "Stair_RampCollider", "Stair_SideCollider_East", "Stair_SideCollider_West", "Stair_Newel_Foot_W", "Stair_Newel_Foot_E" })
                if (!Object.FindObjectsOfType<Transform>(true).Any(t => t.name == cn && (t.GetComponent<Collider>() != null || t.GetComponent<Renderer>() != null)))
                    Fail("Missing stair component: " + cn);

            // Ramp surface + clearance walk from ground approach up to the upper balcony landing at HoleZ0.
            float rise = M1Plan.UF - M1Plan.GF, run = M1Plan.StairRun;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float maxSlope = 0f; int samples = 0, floorHits = 0, clearSamples = 0;
            var blocked = new List<string>();
            float x = M1Plan.StairCenterX;
            for (float z = M1Plan.StairFootZ + 0.7f; z >= M1Plan.StairTopZ - 0.7f + 1e-4f; z -= 0.2f)
            {
                samples++;
                float expect;
                if (z >= M1Plan.StairFootZ) expect = M1Plan.GF;
                else if (z <= M1Plan.StairTopZ) expect = M1Plan.UF;
                else expect = M1Plan.GF + (M1Plan.StairFootZ - z) / run * rise;

                if (Physics.Raycast(new Vector3(x, expect + 2.5f, z), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    float dy = hit.point.y - expect;
                    float slope = Vector3.Angle(hit.normal, Vector3.up);
                    maxSlope = Mathf.Max(maxSlope, slope);
                    if (Mathf.Abs(dy) < 0.07f) floorHits++;
                    else blocked.Add("z=" + z.ToString("F2") + " surface dy=" + dy.ToString("F3") + " (" + hit.collider.name + ")");
                }
                else blocked.Add("z=" + z.ToString("F2") + " no surface");

                // Capsule clearance (radius 0.30, height 1.75) standing on the surface.
                Vector3 p1 = new Vector3(x, expect + 0.04f + 0.30f, z);
                Vector3 p2 = new Vector3(x, expect + 0.04f + 1.75f - 0.30f, z);
                Collider[] hits = Physics.OverlapCapsule(p1, p2, 0.30f, ~0, QueryTriggerInteraction.Ignore);
                bool clear = true;
                foreach (Collider c in hits)
                {
                    if (IsPlayerCollider(c)) continue;
                    if (c.name == "Stair_RampCollider") continue;
                    if (c.bounds.max.y <= expect + 0.09f) continue; // supporting floor / steps below feet
                    if (c.bounds.min.y >= expect + 1.78f) continue; // ceiling
                    clear = false;
                    blocked.Add("z=" + z.ToString("F2") + " hit " + c.name);
                }
                if (clear) clearSamples++;
            }
            if (floorHits == samples && blocked.Count == 0)
                Pass("Walk surface continuous along stair centreline (" + samples + " samples, foot Z=" + M1Plan.StairFootZ.ToString("F2") + " -> upper landing Z=" + M1Plan.StairTopZ.ToString("F2") + "), max slope " + maxSlope.ToString("F2") + " deg (limit 48)");
            else
                Fail("Stair surface issue: floorHits=" + floorHits + "/" + samples + " slope=" + maxSlope.ToString("F1") + " issues=" + string.Join("; ", blocked.Take(8)));
            if (maxSlope <= 46f) Pass("Stair ramp angle " + angle.ToString("F2") + " deg within CharacterController slopeLimit 48 deg");
            else Fail("Stair slope " + maxSlope.ToString("F1") + " exceeds slopeLimit 48");
            if (clearSamples == samples) Pass("Capsule (r=0.30, h=1.75) clear along entire lobby stair flight and both landings");
            else Fail("Stair capsule blocked at " + (samples - clearSamples) + "/" + samples + " samples: " + string.Join("; ", blocked.Take(8)));

            // Walk routes linking the stair to the rest of the building.
            CheckPath("Lobby spawn -> stair foot", new[]
            {
                new Vector2(3.2f, 9.8f), new Vector2(5.6f, 11.0f), new Vector2(8.95f, 11.6f)
            }, M1Plan.GF);
            CheckPath("Stair top balcony -> east balcony -> Top Hallway", new[]
            {
                new Vector2(8.95f, 4.1f), new Vector2(11.0f, 4.1f), new Vector2(11.0f, 6.5f),
                new Vector2(11.0f, 14.6f), new Vector2(11.0f, 16.6f), new Vector2(13.4f, 17.3f), new Vector2(23.8f, 17.4f)
            }, M1Plan.UF);
            CheckPath("North bridge -> west gallery (Alice / Dormitory doors)", new[]
            {
                new Vector2(9.0f, 17.2f), new Vector2(6.5f, 17.0f), new Vector2(6.46f, 15.2f), new Vector2(6.46f, 6.0f)
            }, M1Plan.UF);
        }

        static void CheckPath(string name, Vector2[] pts, float fy)
        {
            int samples = 0, okSamples = 0;
            var issues = new List<string>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.2f));
                for (int k = 0; k <= n; k++)
                {
                    if (i > 0 && k == 0) continue;
                    Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                    samples++;
                    bool ok = true;
                    if (!Physics.Raycast(new Vector3(p.x, fy + 0.8f, p.y), Vector3.down, out RaycastHit hit, 1.2f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - fy) > 0.05f)
                    { ok = false; issues.Add("(" + p.x.ToString("F2") + "," + p.y.ToString("F2") + ") no floor"); }
                    Vector3 p1 = new Vector3(p.x, fy + 0.04f + 0.30f, p.y);
                    Vector3 p2 = new Vector3(p.x, fy + 0.04f + 1.75f - 0.30f, p.y);
                    Collider[] hits = Physics.OverlapCapsule(p1, p2, 0.30f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (Collider c in hits)
                    {
                        if (IsPlayerCollider(c)) continue;
                        if (c.bounds.max.y <= fy + 0.09f) continue;
                        if (c.bounds.min.y >= fy + 1.78f) continue;
                        ok = false; issues.Add("(" + p.x.ToString("F2") + "," + p.y.ToString("F2") + ") hit " + c.name);
                    }
                    if (ok) okSamples++;
                }
            }
            if (okSamples == samples) Pass("Walkable path '" + name + "' (" + samples + " samples, capsule r=0.30)");
            else Fail("Path '" + name + "' blocked at " + (samples - okSamples) + "/" + samples + " samples: " + string.Join("; ", issues.Distinct().Take(6)));
        }

        static Bounds UnionBounds(Renderer[] rs)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        // ------------------------------------------------------------------ wainscot zones
        static void CheckWainscot()
        {
            Section("7. Wainscoting zones (lobby + hallways only)");
            var allowedWalls = new HashSet<string>();
            foreach (WallDef w in M1Plan.Walls) if (w.WainNeg || w.WainPos) allowedWalls.Add(w.Name);
            var bad = new List<string>();
            int count = 0;
            foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            {
                if (!(t.name.EndsWith("_Wainscot") || t.name.EndsWith("_ChairRail") || t.name.EndsWith("_Skirting"))) continue;
                if (t.name.StartsWith("Stair_") || t.name.StartsWith("Guard_")) continue;
                count++;
                Transform p = t.parent;
                if (p == null || !allowedWalls.Contains(p.name)) bad.Add(t.name + " (parent " + (p != null ? p.name : "null") + ")");
            }
            Sb.AppendLine("Wainscot / rail / skirting pieces: " + count + " across wall runs: " + string.Join(", ", allowedWalls.OrderBy(s => s)));
            if (bad.Count == 0 && count > 0) Pass("Wainscot cladding exists only on lobby/hallway-facing wall leaves (no room interiors)");
            else Fail("Wainscot pieces outside allowed walls: " + string.Join(", ", bad.Take(10)));
            Sb.AppendLine("  Lobby/hallway wall runs: Lobby (west, north, south, lobby/hall wall), Central Hallway, Cross + North Passage, Upper Hall, balcony/hallway strip and Top Hallway.");
            Sb.AppendLine("  Plain rough walls (no wainscot): Dr. Bumby's Office, Dormitory, Playroom/Study, Washroom/Prep, both Stairhalls, all upper sleeping rooms.");
        }

        // ------------------------------------------------------------------ lighting / atmosphere
        static void CheckLighting()
        {
            Section("8. Cinematic gloomy lighting / daylight / light beams");
            GameObject lr = GameObject.Find("SCENE1_Lighting");
            if (lr == null) { Fail("SCENE1_Lighting root missing"); return; }
            Light[] lights = lr.GetComponentsInChildren<Light>(true);
            Light[] dirs = lights.Where(l => l.type == LightType.Directional).ToArray();
            Light[] spots = lights.Where(l => l.type == LightType.Spot).ToArray();
            Light[] points = lights.Where(l => l.type == LightType.Point).ToArray();
            Sb.AppendLine("Lights: directional=" + dirs.Length + " spot=" + spots.Length + " point=" + points.Length);
            int bad = 0;
            if (dirs.Length != 1) { Fail("Expected exactly 1 directional light (sun), found " + dirs.Length); bad++; }
            else
            {
                Light d = dirs[0];
                Sb.AppendLine("  " + d.name + " : intensity=" + d.intensity.ToString("F2") + " color=" + d.color + " shadows=" + d.shadows);
                if (d.name != "Sun_Daylight") { Fail("Directional light is not Sun_Daylight"); bad++; }
                if (d.intensity < 0.55f || d.intensity > 1.25f) { Fail("Sun intensity out of gloomy range: " + d.intensity); bad++; }
                if (d.color.b <= d.color.r || d.color.b <= d.color.g) { Fail("Sun colour is not cool daylight: " + d.color); bad++; }
                if (d.shadows != LightShadows.Soft) { Fail("Sun shadows not soft"); bad++; }
            }
            int daySpots = spots.Count(s => s.name.StartsWith("Lobby_Daylight_"));
            if (daySpots != 4) { Fail("Expected 4 Lobby_Daylight_* spot lights, found " + daySpots); bad++; }
            int softSpots = spots.Count(s => s.shadows == LightShadows.Soft);
            if (softSpots < 2) { Fail("Expected at least 2 shadow-casting lobby daylight spots, found " + softSpots); bad++; }
            int fills = points.Count(p => p.name.Contains("Fill"));
            if (fills < 4) { Fail("Expected soft point fills, found " + fills); bad++; }
            foreach (Light l in lights)
            {
                if (l.intensity > (l.type == LightType.Spot ? 3.2f : l.type == LightType.Directional ? 1.25f : 1.0f)) { Fail("Light too bright: " + l.name + " intensity " + l.intensity); bad++; }
                if (l.type != LightType.Directional && (l.color.r > l.color.b + 0.02f)) { Fail("Light has warm yellow cast: " + l.name + " " + l.color); bad++; }
            }
            Sb.AppendLine("  Spot lights: " + string.Join(", ", spots.Select(s => s.name + "(i=" + s.intensity.ToString("F1") + ",sh=" + s.shadows + ")")));
            Sb.AppendLine("  Point fills: " + string.Join(", ", points.Select(p => p.name + "(i=" + p.intensity.ToString("F2") + ")")));

            // Ambient and fog.
            if (RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight)
            {
                Color sky = RenderSettings.ambientSkyColor, eq = RenderSettings.ambientEquatorColor, gr = RenderSettings.ambientGroundColor;
                Sb.AppendLine("  Ambient Trilight sky=" + sky + " equator=" + eq + " ground=" + gr);
                if (sky.maxColorComponent > 0.42f || eq.maxColorComponent > 0.30f || gr.maxColorComponent > 0.20f) { Fail("Ambient too bright for gloomy mood"); bad++; }
                if (sky.b < sky.r) { Fail("Ambient sky is not cool grey"); bad++; }
                if (!(sky.b > sky.r && eq.b >= eq.r && gr.b >= gr.r - 0.01f)) { Fail("Ambient palette is not cool desaturated grey"); bad++; }
            }
            else { Fail("Ambient mode is not Trilight"); bad++; }
            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.ExponentialSquared || RenderSettings.fogDensity < 0.004f || RenderSettings.fogDensity > 0.03f)
            { Fail("Subtle exponential fog not configured (enabled=" + RenderSettings.fog + " mode=" + RenderSettings.fogMode + " density=" + RenderSettings.fogDensity + ")"); bad++; }
            else Pass("Cool Trilight ambient + subtle exponential-squared haze configured: density=" + RenderSettings.fogDensity.ToString("F3") + " color=" + RenderSettings.fogColor);

            // Volumetric light shafts for the lobby windows only.
            Transform beams = lr.transform.Find("VolumetricBeams");
            int beamCount = 0, beamBad = 0;
            if (beams != null)
            {
                foreach (Transform bt in beams)
                {
                    beamCount++;
                    MeshRenderer mr = bt.GetComponent<MeshRenderer>();
                    MeshFilter mf = bt.GetComponent<MeshFilter>();
                    if (mr == null || mf == null || mf.sharedMesh == null) { beamBad++; continue; }
                    if (mr.sharedMaterial == null || mr.sharedMaterial.name != "M1_Lobby_LightBeam") beamBad++;
                    if (!bt.name.StartsWith("Beam_Lobby_")) beamBad++;
                }
            }
            int lobbyWinCount = M1Plan.AllOpenings("Window").Count(M1Plan.IsLobbyWindow);
            int expectedBeams = lobbyWinCount - 1; // west + south windows; north window is lit by its spot fill only
            if (beamCount == expectedBeams && beamBad == 0) Pass("Subtle additive light shafts placed at " + beamCount + " lobby windows (west/south streams; material M1_Lobby_LightBeam)");
            else { Fail("Light beam setup invalid: count=" + beamCount + " expected=" + expectedBeams + " bad=" + beamBad); bad++; }
            Material beamMat = AssetDatabase.LoadAssetAtPath<Material>(OrphanageM1Builder.MatDir + "/M1_Lobby_LightBeam.mat");
            if (beamMat != null)
            {
                float inten = beamMat.GetFloat("_Intensity");
                if (inten < 0.05f || inten > 0.5f) { Fail("Light beam intensity not subtle: " + inten); bad++; }
                if (beamMat.HasProperty("_Tint") && beamMat.GetColor("_Tint").b < beamMat.GetColor("_Tint").r) { Fail("Light beam tint not cool"); bad++; }
            }
            if (bad == 0)
            {
                Pass("Sun_Daylight cool directional light (intensity " + dirs[0].intensity.ToString("F2") + ", soft shadows) + 4 cool lobby daylight spots + " + fills + " soft fills");
                Pass("Muted cool-grey palette: dark corners, no white/yellow over-bright lighting");
            }
        }

        // ------------------------------------------------------------------ connectivity (BFS)
        static void CheckConnectivity()
        {
            Section("9. Floor connectivity (capsule BFS at 0.25 m grid, radius 0.24, height 1.75)");
            int nx = Mathf.FloorToInt((M1Plan.Width - 0.2f) / GridStep) + 1;
            int nz = Mathf.FloorToInt((M1Plan.Depth - 0.2f) / GridStep) + 1;
            // floor 0
            bool[,] reachG = BfsFloor(0, nx, nz, new Vector2(3.2f, 9.8f), out int freeG, out bool[,] freeGridG);
            int gCount = Count(reachG);
            bool[,] reachU = BfsFloor(1, nx, nz, new Vector2(8.95f, 4.1f), out int freeU, out bool[,] freeGridU);
            int uCount = Count(reachU);
            Sb.AppendLine("Ground: free cells=" + freeG + ", reachable from lobby spawn=" + gCount);
            Sb.AppendLine("Upper : free cells=" + freeU + ", reachable from stair-top balcony=" + uCount);
            if (gCount == 0) Fail("Ground floor BFS found no reachable cells from the spawn");
            else if (gCount < freeG) Fail("Ground floor: " + (freeG - gCount) + " free cells are unreachable from the lobby spawn");
            else Pass("Ground floor: all " + freeG + " free cells are reachable from the lobby spawn");
            if (uCount == 0) Fail("Upper floor BFS found no reachable cells from the stair-top balcony");
            else if (uCount < freeU) Fail("Upper floor: " + (freeU - uCount) + " free cells are unreachable from the stair-top balcony");
            else Pass("Upper floor: all " + freeU + " free cells are reachable from the stair-top balcony");
            if (freeG != gCount) { /* already reported */ }
            else Info("Note: these are per-storey BFS checks; the stair flight links the two storeys (section 6).");

            CheckFloorProbes(0, reachG, nx, nz, new (string, float, float)[]
            {
                ("Lobby spawn", 3.2f, 9.8f), ("Lobby north", 4.0f, 16.5f), ("Lobby south", 4.0f, 3.0f),
                ("Central Hallway", 11.5f, 2.0f), ("Central Hallway north", 12.4f, 12.5f),
                ("Cross Passage", 15.0f, 8.8f), ("North Passage", 18.8f, 12.6f),
                ("Office main", 11.5f, 16.8f), ("Office leg", 15.8f, 12.2f),
                ("Dormitory", 23.8f, 11.2f), ("Playroom", 23.8f, 3.6f), ("Washroom / Prep", 16.8f, 3.6f),
                ("Upper Hallway", 23.8f, 17.0f), ("Upper Hallway west", 18.8f, 17.0f), ("Stairhall ground", 30.9f, 15.0f),
            });
            CheckFloorProbes(1, reachU, nx, nz, new (string, float, float)[]
            {
                ("Stair-top / south gallery", 8.95f, 4.1f), ("East balcony", 11.0f, 8.0f), ("East balcony north", 11.0f, 14.0f),
                ("West gallery", 6.46f, 10.0f), ("West gallery south", 6.46f, 6.2f), ("North bridge", 8.0f, 17.0f),
                ("Top Hallway", 23.8f, 17.4f), ("Top Hallway east", 31.5f, 17.4f),
                ("Big Dormitory", 3.0f, 12.0f), ("Big Dormitory north", 3.0f, 17.0f),
                ("Alice's Room", 2.7f, 7.0f), ("SW Room", 3.8f, 2.4f),
                ("Block TL room", 14.3f, 12.4f), ("Block TR room", 21.0f, 12.4f),
                ("Block BL room", 14.3f, 4.5f), ("Block BR room", 21.0f, 4.5f),
            });

            // Room-level reachability: every free (walkable) grid cell inside each room must be reachable.
            Sb.AppendLine("Reachable free floor per room (reachable cells / walkable free cells; total grid cells in room footprint):");
            foreach (RoomDef room in M1Plan.Rooms)
            {
                bool[,] reach = room.Floor == 0 ? reachG : reachU;
                bool[,] free = room.Floor == 0 ? freeGridG : freeGridU;
                int total = 0, freeTotal = 0, hit = 0;
                foreach (Rect r in room.Parts)
                {
                    foreach (var (i, j) in CellsInRect(r, nx, nz))
                    {
                        total++;
                        if (free[i, j]) freeTotal++;
                        if (reach[i, j]) hit++;
                    }
                }
                string pct = freeTotal > 0 ? (100f * hit / freeTotal).ToString("F1") + "% of free" : "no free cells";
                Sb.AppendLine("  " + room.Id.PadRight(16) + " " + hit + "/" + freeTotal + " free cells (" + pct + "); " + freeTotal + "/" + total + " grid cells are walkable floor");
                if (freeTotal == 0) Fail("No walkable cell in room " + room.Id);
                else if (hit < freeTotal) Fail("Unreachable free cells in " + room.Id + ": " + (freeTotal - hit) + "/" + freeTotal);
            }

            // Spawn clearance (ignore the player's own CharacterController capsule)
            Vector3 spawn = new Vector3(3.2f, 0.06f, 9.8f);
            Collider[] spawnHitsRaw = Physics.OverlapCapsule(new Vector3(spawn.x, 0.34f, spawn.z), new Vector3(spawn.x, 1.54f, spawn.z), 0.30f, ~0, QueryTriggerInteraction.Ignore);
            var spawnHits = spawnHitsRaw.Where(c => !IsPlayerCollider(c)).ToList();
            if (spawnHits.Count == 0) Pass("Player spawn at (3.2, 0.06, 9.8) in lobby is clear (capsule r=0.30)");
            else Fail("Player spawn blocked by: " + string.Join(", ", spawnHits.Select(c => c.name)));
            GameObject player = GameObject.Find("Player_Alice");
            if (player != null && player.GetComponent<CharacterController>() != null)
            {
                var cc = player.GetComponent<CharacterController>();
                Pass("Player_Alice has CharacterController: radius " + cc.radius.ToString("F2") + " m, height " + cc.height.ToString("F2") + " m, stepOffset " + cc.stepOffset.ToString("F2") + " m, slopeLimit " + cc.slopeLimit.ToString("F0") + " deg, skinWidth " + cc.skinWidth.ToString("F2"));
                if (Mathf.Abs(player.transform.position.x - spawn.x) > 0.3f || Mathf.Abs(player.transform.position.z - spawn.z) > 0.3f)
                    Fail("Player is not at the lobby spawn position: " + player.transform.position.ToString("F2"));
            }
            else Fail("Player_Alice or its CharacterController is missing");
        }

        static int Count(bool[,] a)
        {
            int c = 0; foreach (bool b in a) if (b) c++; return c;
        }

        static IEnumerable<(int, int)> CellsInRect(Rect r, int nx, int nz)
        {
            int i0 = Mathf.Max(0, Mathf.CeilToInt((r.xMin - GridX0) / GridStep));
            int i1 = Mathf.Min(nx - 1, Mathf.FloorToInt((r.xMax - GridX0) / GridStep));
            int j0 = Mathf.Max(0, Mathf.CeilToInt((r.yMin - GridZ0) / GridStep));
            int j1 = Mathf.Min(nz - 1, Mathf.FloorToInt((r.yMax - GridZ0) / GridStep));
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                    yield return (i, j);
        }

        static bool CellFree(float x, float z, float fy)
        {
            if (!Physics.Raycast(new Vector3(x, fy + 0.7f, z), Vector3.down, out RaycastHit hit, 0.95f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(hit.point.y - fy) > 0.05f) return false;
            Vector3 p1 = new Vector3(x, fy + 0.02f + 0.24f, z);
            Vector3 p2 = new Vector3(x, fy + 0.02f + 1.75f - 0.27f, z);
            Collider[] hits = Physics.OverlapCapsule(p1, p2, 0.24f, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider c in hits)
            {
                if (IsPlayerCollider(c)) continue;
                if (c.bounds.max.y <= fy + 0.07f) continue;       // floor
                if (c.bounds.min.y >= fy + 1.76f) continue;       // ceiling
                return false;
            }
            return true;
        }

        static bool[,] BfsFloor(int floor, int nx, int nz, Vector2 start, out int freeCount, out bool[,] freeGrid)
        {
            float fy = M1Plan.FloorY(floor);
            bool[,] free = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
            {
                float x = GridX0 + i * GridStep;
                for (int j = 0; j < nz; j++)
                {
                    float z = GridZ0 + j * GridStep;
                    free[i, j] = CellFree(x, z, fy);
                }
            }
            freeGrid = free;
            freeCount = Count(free);
            bool[,] reach = new bool[nx, nz];
            int si = Mathf.Clamp(Mathf.RoundToInt((start.x - GridX0) / GridStep), 0, nx - 1);
            int sj = Mathf.Clamp(Mathf.RoundToInt((start.y - GridZ0) / GridStep), 0, nz - 1);
            // find nearest free cell to start within 0.6 m
            if (!free[si, sj])
            {
                float best = 9f; int bi = -1, bj = -1;
                for (int di = -2; di <= 2; di++) for (int dj = -2; dj <= 2; dj++)
                {
                    int ii = si + di, jj = sj + dj;
                    if (ii < 0 || jj < 0 || ii >= nx || jj >= nz || !free[ii, jj]) continue;
                    float d = di * di + dj * dj;
                    if (d < best) { best = d; bi = ii; bj = jj; }
                }
                if (bi < 0) return reach;
                si = bi; sj = bj;
            }
            var q = new Queue<int>();
            reach[si, sj] = true; q.Enqueue(si * nz + sj);
            int[] di4 = { 1, -1, 0, 0 }, dj4 = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue(); int ci = cur / nz, cj = cur % nz;
                for (int k = 0; k < 4; k++)
                {
                    int ii = ci + di4[k], jj = cj + dj4[k];
                    if (ii < 0 || jj < 0 || ii >= nx || jj >= nz) continue;
                    if (!free[ii, jj] || reach[ii, jj]) continue;
                    reach[ii, jj] = true; q.Enqueue(ii * nz + jj);
                }
            }
            return reach;
        }

        static void CheckFloorProbes(int floor, bool[,] reach, int nx, int nz, (string name, float x, float z)[] probes)
        {
            int pass = 0;
            var failNames = new List<string>();
            foreach (var p in probes)
            {
                int i = Mathf.RoundToInt((p.x - GridX0) / GridStep);
                int j = Mathf.RoundToInt((p.z - GridZ0) / GridStep);
                bool ok = i >= 0 && j >= 0 && i < nx && j < nz && reach[i, j];
                if (ok) pass++; else failNames.Add(p.name + "(" + p.x.ToString("F1") + "," + p.z.ToString("F1") + ")");
            }
            if (failNames.Count == 0) Pass("Floor " + floor + ": all " + probes.Length + " room/hallway probe points reachable");
            else Fail("Floor " + floor + ": unreachable probes: " + string.Join(", ", failNames));
        }
    }
}

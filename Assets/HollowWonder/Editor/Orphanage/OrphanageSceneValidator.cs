using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>Read-only structural checks for Scene 1, runnable from batch mode.</summary>
    public static class OrphanageSceneValidator
    {
        static readonly List<string> failures = new List<string>();
        static readonly List<string> notes = new List<string>();

        static void Check(bool condition, string message)
        {
            if (!condition)
            {
                failures.Add(message);
                Debug.LogError("ORPHANAGE_VALIDATE_FAIL|" + message);
            }
        }

        static void Note(string message)
        {
            notes.Add(message);
            Debug.Log("ORPHANAGE_VALIDATE|" + message);
        }

        public static void ValidateFromCommandLine()
        {
            failures.Clear();
            notes.Clear();

            Check(File.Exists(OrphanageLayout.ScenePath), "Scene file missing: " + OrphanageLayout.ScenePath);
            if (!File.Exists(OrphanageLayout.ScenePath))
            {
                Debug.LogError("ORPHANAGE_VALIDATE_RESULT|FAIL|failures=1");
                return;
            }

            var scene = EditorSceneManager.OpenScene(OrphanageLayout.ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();

            // ---- Core hierarchy -------------------------------------------------
            GameObject architecture = GameObject.Find("Architecture");
            GameObject player = GameObject.Find("Player");
            GameObject cameraGO = GameObject.Find("Main Camera");
            GameObject lighting = GameObject.Find("Lighting_Temporary");
            Check(architecture != null, "Architecture root missing");
            Check(player != null, "Player root missing");
            Check(cameraGO != null, "Main Camera missing");
            Check(lighting != null, "Lighting_Temporary root missing");
            Note("roots=" + scene.GetRootGameObjects().Length);

            if (architecture != null)
            {
                foreach (string child in new[]
                         {
                             "Shell", "MainHall", "Staircase", "GroundRooms", "GroundCorridor",
                             "UpperRooms", "UpperLandingAndCorridor", "Doors", "Windows"
                         })
                    Check(architecture.transform.Find(child) != null, "Architecture child missing: " + child);

                Check(architecture.transform.Find("Furniture") == null, "Unexpected Furniture group under Architecture");
            }

            // ---- Missing scripts / materials / shaders ---------------------------
            int gameObjects = 0, missingScripts = 0, renderers = 0, nullMat = 0, nullShader = 0;
            int colliders = 0, lights = 0, cameras = 0, audioListeners = 0;
            var shaderNames = new HashSet<string>();
            var forbidden = new List<string>();
            foreach (string word in new[]
                     {
                         "sofa", "bed_", "bed-", "table", "chair_", "chair-", "cabinet", "bookshelf", " rug", "_rug",
                         "curtain", "lamp", "chandelier", "painting", "wardrobe", "dresser", "furniture", "desk_"
                     })
                forbidden.Add(word);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    gameObjects++;
                    foreach (Component c in t.GetComponents<Component>())
                        if (c == null) missingScripts++;

                    string lower = t.name.ToLowerInvariant();
                    foreach (string word in forbidden)
                    {
                        if (lower.Contains(word))
                        {
                            Check(false, "Possible furniture/clutter object found: " + t.name);
                            break;
                        }
                    }
                }

                foreach (Renderer rend in root.GetComponentsInChildren<Renderer>(true))
                {
                    renderers++;
                    if (rend.sharedMaterial == null) { nullMat++; continue; }
                    if (rend.sharedMaterial.shader == null) { nullShader++; continue; }
                    shaderNames.Add(rend.sharedMaterial.shader.name);
                }

                colliders += root.GetComponentsInChildren<Collider>(true).Length;
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    lights++;
                    if (lighting == null || !l.transform.IsChildOf(lighting.transform))
                        Check(false, "Light outside Lighting_Temporary: " + l.name);
                }
                cameras += root.GetComponentsInChildren<Camera>(true).Length;
                audioListeners += root.GetComponentsInChildren<AudioListener>(true).Length;
            }

            Check(missingScripts == 0, "Missing scripts: " + missingScripts);
            Check(nullMat == 0, "Renderers with null material: " + nullMat);
            Check(nullShader == 0, "Materials with null shader: " + nullShader);
            Check(cameras == 1, "Expected exactly one camera, found " + cameras);
            Check(audioListeners == 1, "Expected exactly one AudioListener, found " + audioListeners);
            Check(lights == 21, "Expected 21 temporary lights (1 directional key + 20 dim fills), found " + lights);
            Note("objects=" + gameObjects + " renderers=" + renderers + " colliders=" + colliders +
                 " lightsUnderTemporary=" + lights + " shaders=[" + string.Join(",", shaderNames) + "]");

            // ---- Player, controller, camera --------------------------------------
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                var pc = player.GetComponent<PlayerController>();
                Check(cc != null, "Player CharacterController missing");
                Check(pc != null, "Player PlayerController missing");
                Check(player.CompareTag("Player"), "Player tag not set");
                if (cc != null)
                {
                    Check(Mathf.Abs(cc.height - 1.65f) < 0.01f, "CharacterController height unexpected: " + cc.height);
                    Check(Mathf.Abs(cc.radius - 0.29f) < 0.01f, "CharacterController radius unexpected: " + cc.radius);
                    Check(cc.center.y > 0.7f && cc.center.y < 0.95f, "CharacterController center unexpected: " + cc.center);
                }
                if (pc != null)
                {
                    Check(pc.walkByDefault, "PlayerController.walkByDefault must be true in Scene 1");
                    Check(Mathf.Abs(pc.walkSpeed - 2.1f) < 0.01f, "walkSpeed unexpected: " + pc.walkSpeed);
                    Check(Mathf.Abs(pc.runSpeed - 5.0f) < 0.01f, "runSpeed unexpected: " + pc.runSpeed);
                    Check(pc.animator != null, "PlayerController.animator not assigned");
                    Check(pc.animator != null && pc.animator.runtimeAnimatorController != null,
                        "Alice Animator Controller not assigned");
                    if (pc.animator != null && pc.animator.runtimeAnimatorController != null)
                    {
                        var names = new HashSet<string>();
                        foreach (var p in pc.animator.parameters) names.Add(p.name);
                        Check(names.Contains("Speed") && names.Contains("Running") && names.Contains("Grounded") && names.Contains("Jump"),
                            "Animator parameters missing");
                        Check(pc.animator.avatar != null && pc.animator.avatar.isHuman && pc.animator.avatar.isValid,
                            "Alice Animator Avatar missing or not a valid Humanoid");
                        Check(!pc.animator.applyRootMotion, "Alice Animator should not apply root motion");
                        CheckAliceController(pc.animator);
                    }
                }
                var doorManager = player.GetComponent<InteractiveDoorManager>();
                Check(doorManager != null, "InteractiveDoorManager missing on Player");
                if (doorManager != null)
                {
                    Check(doorManager.searchRadius > 2f && doorManager.searchRadius < 4f,
                        "Door manager searchRadius unexpected: " + doorManager.searchRadius);
                    Check(doorManager.interactKey == Key.E, "Door manager interactKey is not E");
                }
                Vector3 delta = player.transform.position - OrphanageLayout.SpawnPosition;
                Check(delta.magnitude < 0.25f, "Player not at spawn: " + player.transform.position);
                Note("player=" + player.transform.position.ToString("F2") + " yaw=" + player.transform.eulerAngles.y.ToString("F1") +
                     " walk=" + (pc != null ? pc.walkSpeed : -1f) + " run=" + (pc != null ? pc.runSpeed : -1f));

                Transform alice = player.transform.Find("AliceVisual");
                Check(alice != null, "AliceVisual child missing under Player");
                if (alice != null)
                {
                    bool hasBounds = false;
                    Bounds b = new Bounds(alice.position, Vector3.zero);
                    foreach (Renderer ar in alice.GetComponentsInChildren<Renderer>(true))
                    {
                        if (ar is ParticleSystemRenderer) continue;
                        if (!hasBounds) { b = ar.bounds; hasBounds = true; }
                        else b.Encapsulate(ar.bounds);
                    }
                    Check(hasBounds, "AliceVisual has no renderers");
                    Note("aliceRendererBounds|h=" + b.size.y.ToString("F3") + "|minY=" + b.min.y.ToString("F3") +
                         "|x=[" + b.min.x.ToString("F2") + "," + b.max.x.ToString("F2") + "]|z=[" +
                         b.min.z.ToString("F2") + "," + b.max.z.ToString("F2") + "]");
                    Check(b.size.y > 1.35f && b.size.y < 1.95f, "Alice rendered height out of range: " + b.size.y);
                    Check(Mathf.Abs(b.min.y) < 0.16f, "Alice feet not near floor: " + b.min.y);
                    Check(alice.GetComponentsInChildren<Collider>(true).Length == 0, "Alice visual still has colliders");
                    var allAnimators = alice.GetComponentsInChildren<Animator>(true);
                    Check(allAnimators.Length == 1, "Expected one Animator on AliceVisual, found " + allAnimators.Length);
                }
            }

            if (cameraGO != null && player != null)
            {
                var cam = cameraGO.GetComponent<Camera>();
                var tpc = cameraGO.GetComponent<ThirdPersonCamera>();
                Check(cam != null, "Camera component missing");
                Check(tpc != null, "ThirdPersonCamera component missing");
                if (tpc != null)
                {
                    Check(tpc.target == player.transform, "Camera target not Player");
                    Check(tpc.distance > 2.5f && tpc.distance < 6f, "Camera distance unexpected: " + tpc.distance);
                }
                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(player.transform.position + Vector3.up * 1.1f);
                    Check(vp.z > 0f && vp.x > 0.15f && vp.x < 0.85f && vp.y > 0.1f && vp.y < 0.95f,
                        "Player not initially framed by camera: " + vp);
                    Note("camera=" + cameraGO.transform.position.ToString("F2") + " fwd=" + cameraGO.transform.forward.ToString("F2"));
                }
            }

            // ---- Floors and ceilings ---------------------------------------------
            CheckFloor("MainHall", -5.0f, -2.0f, 1.2f, 0f, 0.08f);
            CheckFloor("MainHall_NW", -5.0f, 4.5f, 1.2f, 0f, 0.08f);
            CheckFloor("GroundCorridor_W", 1.6f, 0f, 1.2f, 0f, 0.08f);
            CheckFloor("GroundCorridor_E", 9.8f, 0f, 1.2f, 0f, 0.08f);
            CheckFloor("Parlour", 4.2f, -4.6f, 1.2f, 0f, 0.08f);
            CheckFloor("Refectory", 7.2f, -4.6f, 1.2f, 0f, 0.08f);
            CheckFloor("Kitchen", 4.2f, 4.6f, 1.2f, 0f, 0.08f);
            CheckFloor("Washroom", 7.2f, 4.6f, 1.2f, 0f, 0.08f);
            CheckFloor("Landing", -0.8f, 0.5f, 4.5f, 3.85f, 0.08f);
            CheckFloor("UpperCorridor_W", 1.6f, 0.5f, 4.5f, 3.85f, 0.08f);
            CheckFloor("UpperCorridor_E", 9.8f, 0.5f, 4.5f, 3.85f, 0.08f);
            CheckFloor("Infirmary", 4.2f, -4.6f, 4.5f, 3.85f, 0.08f);
            CheckFloor("Matron", 7.2f, -4.6f, 4.5f, 3.85f, 0.08f);
            CheckFloor("GirlsDormitory", 4.2f, 4.8f, 4.5f, 3.85f, 0.08f);
            CheckFloor("BoysDormitory", 7.2f, 4.8f, 4.5f, 3.85f, 0.08f);

            CheckCeiling("MainHall", -5.5f, 0f, 2.0f, 5.5f);
            CheckCeiling("Parlour", 4.2f, -4.6f, 1.2f, 3.30f);
            CheckCeiling("Refectory", 7.2f, -4.6f, 1.2f, 3.30f);
            CheckCeiling("Kitchen", 4.2f, 4.6f, 1.2f, 3.30f);
            CheckCeiling("Washroom", 7.2f, 4.6f, 1.2f, 3.30f);
            CheckCeiling("GroundCorridor", 6.0f, 0f, 1.2f, 3.30f);
            CheckCeiling("Infirmary", 4.2f, -4.6f, 4.6f, 6.9f);
            CheckCeiling("Matron", 7.2f, -4.6f, 4.6f, 6.9f);
            CheckCeiling("GirlsDormitory", 4.2f, 4.8f, 4.6f, 6.9f);
            CheckCeiling("BoysDormitory", 7.2f, 4.8f, 4.6f, 6.9f);
            CheckCeiling("UpperCorridor", 6.0f, 0.5f, 4.6f, 6.9f);

            // ---- Walls block movement at the perimeter ----------------------------
            CheckWallHit("Hall_WestWall", new Vector3(-8f, 1f, -4f), Vector3.left, 4.0f);
            CheckWallHit("Hall_NorthWall", new Vector3(-8f, 1f, 4f), Vector3.forward, 5.0f);
            CheckWallHit("Parlour_SouthWall", new Vector3(4.2f, 1f, -4.6f), Vector3.back, 4.2f);
            CheckWallHit("Refectory_EastWall", new Vector3(9.5f, 1f, -4.6f), Vector3.right, 3.2f);
            CheckWallHit("Kitchen_NorthWall", new Vector3(4.2f, 1f, 4.6f), Vector3.forward, 4.2f);
            CheckWallHit("Washroom_EastWall", new Vector3(9.5f, 5.5f, 4.6f), Vector3.right, 3.2f);

            // ---- Interactive doors and main entrance ------------------------------
            InteractiveDoor[] doors = UnityEngine.Object.FindObjectsOfType<InteractiveDoor>();
            Check(doors.Length == 12, "Expected 12 interactive door leaves, found " + doors.Length);
            int pairedLeaves = 0;
            foreach (InteractiveDoor door in doors)
            {
                Check(!string.IsNullOrEmpty(door.doorName), "InteractiveDoor has no doorName on " + door.name);
                Check(door.hinge != null && door.hinge == door.transform, "InteractiveDoor hinge not on itself: " + door.name);
                Check(door.openPrompt == "E to open", "Open prompt unexpected on " + door.name + ": '" + door.openPrompt + "'");
                Check(door.closePrompt == "E to close", "Close prompt unexpected on " + door.name + ": '" + door.closePrompt + "'");
                Check(Mathf.Abs(door.openAngle) > 30f, "Door open angle too small on " + door.name + ": " + door.openAngle);
                Check(door.openSeconds > 0.1f && door.closeSeconds > 0.1f,
                    "Door animation timings invalid on " + door.name);
                Check(!door.startsOpen, "Door should start closed: " + door.doorName);
                Check(door.GetComponentInChildren<BoxCollider>(true) != null, "Door leaf collider missing: " + door.name);
                if (door.pairedDoor != null) pairedLeaves++;
            }
            Check(pairedLeaves == 4, "Expected 4 paired double-door leaves (hall + entrance), found " + pairedLeaves);

            var doorNames = new HashSet<string>();
            foreach (InteractiveDoor door in doors) doorNames.Add(door.doorName);
            foreach (string expectedDoor in new[]
                     {
                         "MainEntrance_North", "MainEntrance_South",
                         "MainHallDouble_North", "MainHallDouble_South",
                         "Ground_Parlour", "Ground_Refectory", "Ground_Kitchen", "Ground_Washroom",
                         "Upper_Infirmary", "Upper_Matron", "Upper_Girls", "Upper_Boys"
                     })
                Check(doorNames.Contains(expectedDoor), "Interactive door missing: " + expectedDoor);

            GameObject mainHallGO = GameObject.Find("MainHall");
            Transform entrancePortal = mainHallGO != null ? mainHallGO.transform.Find("GrandEntrance_Portal") : null;
            Check(entrancePortal != null, "GrandEntrance_Portal missing under MainHall");
            if (entrancePortal != null)
            {
                foreach (string part in new[]
                         {
                             "Threshold_Stone", "Fanlight_Glass", "Entablature_Cornice", "Pediment_Rake_North",
                             "Pediment_Rake_South", "Pediment_Roundel", "Pilaster_South_Shaft", "Pilaster_North_Shaft",
                             "EntrancePorch"
                         })
                    Check(entrancePortal.Find(part) != null, "Main entrance part missing: " + part);
                Transform porch = entrancePortal.Find("EntrancePorch");
                if (porch != null)
                    Check(porch.Find("Porch_Floor") != null && porch.Find("Porch_RearWall") != null,
                        "Entrance porch floor/rear wall missing");
            }
            Note("doors=" + doors.Length + "|pairedLeaves=" + pairedLeaves + "|mainEntrancePortal=" + (entrancePortal != null));

            // Closed leaves must physically block their doorways before E is pressed.
            CheckBlocked("Door_Ground_Parlour_Closed", new Vector3(3.01f, 0.6f, -0.6f), new Vector3(3.01f, 0.6f, -1.8f), 0.25f, "Door_Ground_Parlour_Leaf");
            CheckBlocked("Door_Upper_Girls_Closed", new Vector3(3.01f, 4.45f, 1.4f), new Vector3(3.01f, 4.45f, 2.6f), 0.25f, "Door_Upper_Girls_Leaf");
            CheckBlocked("MainHallDouble_Closed", new Vector3(-0.6f, 0.6f, 0f), new Vector3(0.8f, 0.6f, 0f), 0.25f, "MainHallDouble");
            CheckBlocked("MainEntrance_Closed", new Vector3(-10.6f, 0.6f, 0f), new Vector3(-12.3f, 0.6f, 0f), 0.25f, "MainEntrance");

            // Open every leaf in memory (the scene is never saved here) so the passage
            // checks prove every room and the grand entrance are walkable through open doors.
            SetAllDoorsOpen(true);
            foreach (InteractiveDoor door in doors)
                Check(door.IsOpen && door.OpenAmount > 0.99f, "Door did not open immediately in validation: " + door.doorName);

            // ---- Door and opening passages ---------------------------------------
            const float pr = 0.25f;
            CheckPassage("Door_Ground_Parlour", new Vector3(3.01f, 0.6f, -0.55f), new Vector3(3.01f, 0.6f, -2.1f), pr);
            CheckPassage("Door_Ground_Refectory", new Vector3(9.25f, 0.6f, -0.55f), new Vector3(9.25f, 0.6f, -2.1f), pr);
            CheckPassage("Door_Ground_Kitchen", new Vector3(3.01f, 0.6f, 0.55f), new Vector3(3.01f, 0.6f, 2.1f), pr);
            CheckPassage("Door_Ground_Washroom", new Vector3(9.25f, 0.6f, 0.55f), new Vector3(9.25f, 0.6f, 2.1f), pr);
            CheckPassage("Opening_MainHall_Ground", new Vector3(-0.9f, 1.0f, 0f), new Vector3(1.6f, 1.0f, 0f), pr);
            CheckPassage("Opening_MainEntrance", new Vector3(-10.7f, 0.6f, 0f), new Vector3(-12.8f, 0.6f, 0f), pr);
            CheckPassage("Opening_Landing_Upper", new Vector3(-0.9f, 4.75f, 0.5f), new Vector3(1.5f, 4.75f, 0.5f), pr);
            CheckPassage("Door_Upper_Infirmary", new Vector3(3.01f, 4.45f, -0.3f), new Vector3(3.01f, 4.45f, -1.85f), pr);
            CheckPassage("Door_Upper_Matron", new Vector3(9.25f, 4.45f, -0.3f), new Vector3(9.25f, 4.45f, -1.85f), pr);
            CheckPassage("Door_Upper_Girls", new Vector3(3.01f, 4.45f, 1.3f), new Vector3(3.01f, 4.45f, 2.85f), pr);
            CheckPassage("Door_Upper_Boys", new Vector3(9.25f, 4.45f, 1.3f), new Vector3(9.25f, 4.45f, 2.85f), pr);

            // Corridor walk paths must stay clear along their full length.
            CheckPassage("GroundCorridor_Full", new Vector3(0.6f, 0.6f, 0f), new Vector3(11.0f, 0.6f, 0f), pr);
            CheckPassage("UpperCorridor_Full", new Vector3(0.6f, 4.45f, 0.5f), new Vector3(11.0f, 4.45f, 0.5f), pr);

            SetAllDoorsOpen(false);
            foreach (InteractiveDoor door in doors)
                Check(!door.IsOpen && door.OpenAmount < 0.01f, "Door did not return to closed after validation: " + door.doorName);
            Physics.SyncTransforms();

            // ---- Stair collider profile ------------------------------------------
            float prevH = float.NaN;
            float maxJump = 0f;
            float stairEndH = float.NaN;
            bool stairMonotonic = true;
            for (float z = -6.5f; z <= 1.0f + 0.001f; z += 0.05f)
            {
                float hitY;
                bool hit = TryFloorHit(new Vector3(-0.92f, 4.5f, z), out hitY);
                if (!hit) { Check(false, "Stair profile gap at z=" + z.ToString("F2")); break; }
                if (!float.IsNaN(prevH))
                {
                    float jump = Mathf.Abs(hitY - prevH);
                    if (jump > maxJump) maxJump = jump;
                    if (hitY < prevH - 0.02f) stairMonotonic = false;
                }
                prevH = hitY;
                if (z > -0.28f && float.IsNaN(stairEndH)) stairEndH = hitY;
            }
            Note("stairProfile|maxStepJunction=" + maxJump.ToString("F3") + "|monotonic=" + stairMonotonic +
                 "|landingY=" + stairEndH.ToString("F3"));
            Check(maxJump < 0.06f, "Stair ramp has a discontinuity larger than 6 cm: " + maxJump);
            Check(stairMonotonic, "Stair ramp profile is not monotonic");
            Check(!float.IsNaN(stairEndH) && Mathf.Abs(stairEndH - 3.85f) < 0.06f, "Stair top does not meet landing: " + stairEndH);

            // Stair guards: rays toward the open side must hit colliders above the steps and the landing.
            CheckGuard("StairGuard_MidFlight", new Vector3(-0.92f, 2.6f, -3.2f), Vector3.left, 1.2f);
            CheckGuard("LandingGuard_West", new Vector3(-0.8f, 4.6f, 0.5f), Vector3.left, 1.3f);
            CheckGuard("LandingGuard_North", new Vector3(-0.8f, 4.6f, 0.6f), Vector3.forward, 0.9f);

            // ---- Windows have blocking glass colliders ----------------------------
            Transform windows = architecture != null ? architecture.transform.Find("Windows") : null;
            if (windows != null)
            {
                int windowCount = windows.childCount;
                Check(windowCount == 18, "Expected 18 windows (4 hall + 7 ground + 7 upper), found " + windowCount);
                int hallWindows = 0;
                foreach (Transform w in windows)
                {
                    if (w.name.StartsWith("Win_Hall_")) hallWindows++;
                    Transform collider = w.Find(w.name + "_Collider");
                    Check(collider != null && collider.GetComponent<Collider>() != null, "Window collider missing: " + w.name);
                }
                Check(hallWindows == 4, "Expected 4 surviving tall hall windows, found " + hallWindows);
                foreach (string kept in new[] { "Win_Hall_South", "Win_Hall_North", "Win_Hall_West_South", "Win_Hall_West_North" })
                    Check(windows.Find(kept) != null, "Surviving hall window missing: " + kept);
                Note("windows=" + windowCount + "|hallWindows=" + hallWindows);
            }

            // ---- Temporary lighting root and dark palette -----------------------
            if (lighting != null)
            {
                int tempLights = lighting.GetComponentsInChildren<Light>(true).Length;
                Check(tempLights == lights, "All lights must be parented under Lighting_Temporary");
                int directional = 0, spotLights = 0, pointLights = 0;
                foreach (Light l in lighting.GetComponentsInChildren<Light>(true))
                {
                    Color c = l.color;
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    Check(max <= 0.88f, "Light too bright/white: " + l.name + " color=" + c);
                    Check(c.b >= c.r - 0.06f, "Light has warm/yellow cast: " + l.name + " color=" + c);
                    if (l.type == LightType.Directional)
                    {
                        directional++;
                        Check(l.intensity >= 0.15f && l.intensity <= 0.65f, "Directional key intensity out of range: " + l.intensity);
                        Check(l.shadows != LightShadows.None && l.shadowStrength >= 0.75f,
                            "Directional key shadows not deep: " + l.shadowStrength);
                    }
                    else if (l.type == LightType.Spot)
                    {
                        spotLights++;
                        Check(l.intensity > 0.1f && l.intensity <= 4.0f, "Spot light intensity out of range: " + l.name + " = " + l.intensity);
                        Check(l.shadows != LightShadows.None && l.shadowStrength >= 0.70f,
                            "Spot light shadows not deep: " + l.shadowStrength);
                    }
                    else if (l.type == LightType.Point)
                    {
                        pointLights++;
                        Check(l.intensity > 0.1f && l.intensity <= 1.05f, "Point fill intensity out of dim range: " + l.name + " = " + l.intensity);
                    }
                }
                Check(directional == 1, "Expected 1 directional key light, found " + directional);
                Check(spotLights == 4, "Expected 4 daylight spot beams, found " + spotLights);
                Check(pointLights == 16, "Expected 16 dim point fills, found " + pointLights);
                Note("temporaryLights=" + tempLights + "|directional=" + directional + "|spot=" + spotLights + "|point=" + pointLights);
            }

            // Ambient / fog must stay cold and dark (no bright white/yellow defaults).
            Check(RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight, "Ambient mode should be Trilight");
            Color sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
            Check(MaxChannel(sky) <= 0.27f && MaxChannel(equator) <= 0.16f && MaxChannel(ground) <= 0.12f,
                "Ambient light too bright: sky=" + sky + " equator=" + equator + " ground=" + ground);
            Check(sky.b > sky.r && equator.b >= equator.r && ground.b >= ground.r, "Ambient palette should be cold grey-blue");
            Check(RenderSettings.skybox == null, "Skybox should be disabled for the indoor dark mood");
            Check(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear, "Cold linear fog should be enabled");
            Check(MaxChannel(RenderSettings.fogColor) <= 0.10f, "Fog colour too bright: " + RenderSettings.fogColor);
            Check(RenderSettings.fogStartDistance >= 4f && RenderSettings.fogEndDistance <= 50f && RenderSettings.fogEndDistance > RenderSettings.fogStartDistance,
                "Fog distance unexpected: " + RenderSettings.fogStartDistance + ".." + RenderSettings.fogEndDistance);
            Note("ambient|sky=" + sky + "|equator=" + equator + "|ground=" + ground + "|fog=" + RenderSettings.fogColor +
                 "|fogRange=" + RenderSettings.fogStartDistance.ToString("F0") + ".." + RenderSettings.fogEndDistance.ToString("F0"));

            // ---- Build settings ---------------------------------------------------
            Check(EditorBuildSettings.scenes.Length > 0 &&
                  EditorBuildSettings.scenes[0].path == OrphanageLayout.ScenePath &&
                  EditorBuildSettings.scenes[0].enabled,
                "Scene1_Orphanage is not the first enabled Build Settings scene");

            // ---- Preserved scenes untouched ---------------------------------------
            string hashFile = "_backup/scene1_prebuild/preserved_scene_hashes.txt";
            if (File.Exists(hashFile))
            {
                foreach (string line in File.ReadAllLines(hashFile))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    int split = line.IndexOf("  ", StringComparison.Ordinal);
                    if (split < 0) continue;
                    string expected = line.Substring(0, split).Trim();
                    string file = line.Substring(split + 2).Trim();
                    string fileName = Path.GetFileName(file);
                    if (string.Equals(fileName, "EnemyTest.unity", StringComparison.OrdinalIgnoreCase))
                    {
                        // EnemyTest is intentionally rebuilt to replace the red capsule with the white
                        // rabbit; its contents are verified by EnemyAIValidator instead of this hash.
                        Note("preservedHash|EnemyTest.unity|INTENTIONALLY_REBUILT(rabbit)");
                        continue;
                    }
                    if (!File.Exists(file)) { Check(false, "Preserved scene missing: " + file); continue; }
                    string actual = Sha256(file);
                    Check(string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase),
                        "Preserved scene changed: " + Path.GetFileName(file));
                    Note("preservedHash|" + Path.GetFileName(file) + "|" + (expected.Equals(actual, StringComparison.OrdinalIgnoreCase) ? "OK" : "CHANGED"));
                }
            }
            else
            {
                Check(false, "Preserved hash baseline not found: " + hashFile);
            }

            Debug.Log("ORPHANAGE_VALIDATE_RESULT|" + (failures.Count == 0 ? "PASS" : "FAIL") + "|failures=" + failures.Count);
        }

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        static bool TryFloorHit(Vector3 from, out float hitY)
        {
            hitY = float.NaN;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in hits)
            {
                // Stair sampling wants the highest surface below the ray origin.
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best)) return false;
            hitY = best;
            return true;
        }

        static void CheckFloor(string label, float x, float z, float fromY, float expectedY, float tolerance)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, fromY, z), Vector3.down, fromY + 1f, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            foreach (RaycastHit h in hits)
            {
                if (Mathf.Abs(h.point.y - expectedY) <= tolerance)
                {
                    found = true;
                    break;
                }
            }
            Check(found, "No floor collider at " + label + " expected y=" + expectedY);
        }

        static void CheckCeiling(string label, float x, float z, float fromY, float minHitY)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, fromY, z), Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in hits)
                if (h.point.y > best) best = h.point.y;
            Check(!float.IsNegativeInfinity(best) && best >= minHitY, "No ceiling/soffit collider above " + label + " best=" + best);
        }

        static void CheckWallHit(string label, Vector3 from, Vector3 dir, float maxDistance)
        {
            RaycastHit[] hits = Physics.RaycastAll(from, dir, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            foreach (RaycastHit h in hits)
                if (h.collider != null && !h.collider.name.StartsWith("Player")) { found = true; break; }
            Check(found, "No wall collider within " + maxDistance + " m for " + label);
        }

        static float MaxChannel(Color c)
        {
            return Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        }

        static void CheckAliceController(Animator animator)
        {
            var controller = animator.runtimeAnimatorController as AnimatorController;
            if (controller == null)
            {
                Check(false, "Alice runtime controller is not an AnimatorController");
                return;
            }
            Check(controller.name == "AC_AliceLondon", "Alice controller name unexpected: " + controller.name);

            AnimatorState loco = null, jump = null;
            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                foreach (ChildAnimatorState child in layer.stateMachine.states)
                {
                    if (child.state.name == "Locomotion") loco = child.state;
                    else if (child.state.name == "Jump") jump = child.state;
                }
            }
            Check(loco != null, "Alice controller missing Locomotion state");
            Check(jump != null, "Alice controller missing Jump state");

            if (loco != null)
            {
                var tree = loco.motion as BlendTree;
                Check(tree != null, "Locomotion state should drive a BlendTree");
                if (tree != null)
                {
                    Check(tree.blendType == BlendTreeType.Simple1D, "Locomotion BlendTree should be Simple1D");
                    Check(tree.blendParameter == "Speed", "Locomotion blend parameter unexpected: " + tree.blendParameter);
                    ChildMotion[] children = tree.children;
                    Check(children.Length == 3, "Expected idle/walk/run children in Locomotion tree, found " + children.Length);
                    if (children.Length == 3)
                    {
                        Check(Mathf.Abs(children[0].threshold) < 0.001f, "Idle threshold should be 0");
                        Check(Mathf.Abs(children[1].threshold - 0.42f) < 0.02f, "Walk threshold should match walk/run speed ratio 0.42: " + children[1].threshold);
                        Check(Mathf.Abs(children[2].threshold - 1.0f) < 0.02f, "Run threshold should be 1.0");
                        AnimationClip idleClip = children[0].motion as AnimationClip;
                        AnimationClip walkClip = children[1].motion as AnimationClip;
                        AnimationClip runClip = children[2].motion as AnimationClip;
                        Check(idleClip != null && idleClip.length <= 0.2f, "Idle clip should be the sampled standing pose");
                        Check(walkClip != null && walkClip.length > 1.0f, "Walk clip missing or too short");
                        Check(runClip != null && runClip.length > 1.5f, "Run clip missing or too short");
                        Check(idleClip == null || AnimationUtility.GetCurveBindings(idleClip).Length >= 100,
                            "Idle pose clip lost the sampled humanoid curves");
                        var clipNames = new StringBuilder();
                        foreach (Motion m in new Motion[] { idleClip, walkClip, runClip })
                            clipNames.Append(m != null ? m.name + "(" + ((AnimationClip)m).length.ToString("F2") + "s)," : "null,");
                        Note("aliceLocomotion|clips=" + clipNames + "|thresholds=" + children[0].threshold.ToString("F2") + "," +
                             children[1].threshold.ToString("F2") + "," + children[2].threshold.ToString("F2"));
                    }
                }
            }

            if (jump != null)
            {
                AnimationClip jumpClip = jump.motion as AnimationClip;
                Check(jumpClip != null && jumpClip.length > 1.0f, "Jump state has no usable clip");
                Note("aliceJump|clip=" + (jumpClip != null ? jumpClip.name + "(" + jumpClip.length.ToString("F2") + "s)" : "null"));
            }

            int triggers = 0, groundedConds = 0;
            AnimatorStateTransition[] locoOut = loco != null ? loco.transitions : new AnimatorStateTransition[0];
            foreach (AnimatorStateTransition t in locoOut)
            {
                if (t.destinationState != jump) continue;
                foreach (AnimatorCondition c in t.conditions)
                    if (c.parameter == "Jump" && c.mode == AnimatorConditionMode.If) triggers++;
            }
            AnimatorStateTransition[] jumpOut = jump != null ? jump.transitions : new AnimatorStateTransition[0];
            foreach (AnimatorStateTransition t in jumpOut)
            {
                if (t.destinationState != loco) continue;
                foreach (AnimatorCondition c in t.conditions)
                    if (c.parameter == "Grounded" && c.mode == AnimatorConditionMode.If) groundedConds++;
            }
            Check(triggers >= 1, "Locomotion -> Jump transition with Jump trigger missing");
            Check(groundedConds >= 1, "Jump -> Locomotion transition on Grounded missing");
        }

        static void SetAllDoorsOpen(bool open)
        {
            foreach (InteractiveDoor door in UnityEngine.Object.FindObjectsOfType<InteractiveDoor>())
                door.SetOpenImmediate(open);
            Physics.SyncTransforms();
        }

        static void CheckBlocked(string label, Vector3 from, Vector3 to, float radius, string expectedColliderFragment)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return;
            dir /= dist;
            RaycastHit[] hits = Physics.SphereCastAll(from, radius, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            string hitNames = "";
            foreach (RaycastHit h in hits)
            {
                if (h.collider == null || h.collider.name.StartsWith("Player")) continue;
                hitNames += h.collider.name + "@" + h.distance.ToString("F2") + ",";
                if (h.collider.name.Contains(expectedColliderFragment)) found = true;
            }
            Check(found, "Closed door did not block " + label + " (wanted '" + expectedColliderFragment + "', hits=" + hitNames + ")");
        }

        static void CheckPassage(string label, Vector3 from, Vector3 to, float radius)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return;
            dir /= dist;
            RaycastHit hit;
            bool blocked = Physics.SphereCast(from, radius, dir, out hit, dist, ~0, QueryTriggerInteraction.Ignore);
            if (blocked)
                Check(false, "Passage blocked: " + label + " by " + hit.collider.name + " at " + hit.point.ToString("F2"));
        }

        static void CheckGuard(string label, Vector3 from, Vector3 dir, float maxDistance)
        {
            RaycastHit[] hits = Physics.RaycastAll(from, dir, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            foreach (RaycastHit h in hits)
                if (h.collider != null && h.collider.name.ToLowerInvariant().Contains("guard")) { found = true; break; }
            Check(found, "Guard collider not found: " + label);
        }
    }
}

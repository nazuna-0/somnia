using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HollowWonder.OrphanageEditor.OrphanageLayout;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>Builds Scene 1, the walkable two-storey Victorian orphanage, from scratch.</summary>
    public static class OrphanageSceneBuilder
    {
        struct TempFill
        {
            public string name;
            public Vector3 pos;
            public float intensity, range;
            public Color color;
            public bool shadows;
            public float shadowStrength;
        }

        [MenuItem("Hollow Wonder/Scene 1/Rebuild Orphanage Scene")]
        public static void BuildFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OrphanageLayout.ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild Scene 1?",
                    OrphanageLayout.ScenePath + " already exists and will be overwritten.\n" +
                    "Other scenes are not modified. The existing Build Settings order is preserved except that Scene 1 becomes first.",
                    "Rebuild", "Cancel"))
                return;
            Build();
        }

        public static void BuildFromCommandLine()
        {
            Build();
        }

        static void Build()
        {
            OrphanageMaterials.EnsureFolders();
            // Reimport the humanoid sources before anything is instantiated: reimporting Alice.DAE while
            // its prefab instance is already parented under Player resets that instance's overrides.
            AliceAnimatorBuilder.ConfigureAliceAssetImport();
            OrphanageGeometry.Begin();

            OrphanageMaterials mats = OrphanageMaterials.Create();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureRenderSettings();

            Transform architecture = OrphanageArchitectureBuilder.Build(mats);
            AddTemporaryLighting();

            var player = CreatePlayer(out PlayerController playerController);
            var aliceVisual = CreateAliceVisual(player.transform, out Animator animator, out AnimatorController controllerAsset);
            playerController.animator = animator;

            CreateCamera(player.transform);

            OrphanageGeometry.End();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, OrphanageLayout.ScenePath);
            AddSceneFirstInBuildSettings(OrphanageLayout.ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("ORPHANAGE_BUILD|saved=" + OrphanageLayout.ScenePath +
                      "|architecture=" + architecture.name +
                      "|animator=" + (controllerAsset != null ? controllerAsset.name : "none") +
                      "|aliceHeightTarget=" + OrphanageLayout.AliceTargetHeight.ToString("F2") +
                      "|spawn=" + OrphanageLayout.SpawnPosition.ToString("F2") +
                      "|animationStatus=HUMANOID_RETARGETED|" + AliceAnimatorBuilder.MissingClipsNote);
        }

        static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = null;

            // Cold grey-blue tri-light ambient: softly lifted so the enlarged hall and corridors
            // stay readable, while the lower equator/ground bounce keeps shadowed corners moody.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.185f, 0.210f, 0.258f);
            RenderSettings.ambientEquatorColor = new Color(0.098f, 0.112f, 0.140f);
            RenderSettings.ambientGroundColor = new Color(0.045f, 0.051f, 0.065f);

            // Thin cold haze gives distance down the hall and corridors (kept grey-blue, never bright).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.032f, 0.040f, 0.054f);
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 46f;

            RenderSettings.reflectionIntensity = 0.14f;
        }

        static void AddTemporaryLighting()
        {
            // Every temporary light (and the soft hall window beams) lives under this single root
            // so final lighting can replace it by deleting one hierarchy object. Palette stays
            // muted cold grey-blue; no pure white or yellow light sources.
            Transform root = new GameObject("Lighting_Temporary").transform;

            // Soft overcast daylight key. The walls and window frames cast soft window-shaped
            // pools and sash shadows across the lobby floor while the dim ambient keeps contrast.
            var keyGO = new GameObject("TEMP_Window_Daylight");
            keyGO.transform.SetParent(root, false);
            var key = keyGO.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.58f, 0.67f, 0.82f);
            key.intensity = 0.58f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.82f;
            key.shadowBias = 0.05f;
            key.shadowNormalBias = 0.4f;
            key.shadowNearPlane = 0.2f;
            keyGO.transform.rotation = Quaternion.Euler(42f, 34f, 0f);

            // Main Hall: four soft daylight spot beams just inside the surviving tall windows,
            // angled down into the lobby, plus restrained high/low cold fills. Spot beams carry
            // soft shadows so they pick out the stair, doors and window reveals without a glare.
            var spots = new[]
            {
                new TempSpot
                {
                    name = "TEMP_MainHall_Daylight_South",
                    pos = new Vector3(HallSouthNorthWindowX, 3.35f, ExteriorSouthWallCenterZ + 0.32f),
                    target = new Vector3(HallSouthNorthWindowX + 1.0f, 0.35f, -1.8f),
                    intensity = 2.35f, range = 15.0f, angle = 74f, innerAngle = 34f,
                    color = new Color(0.60f, 0.70f, 0.86f)
                },
                new TempSpot
                {
                    name = "TEMP_MainHall_Daylight_North",
                    pos = new Vector3(HallSouthNorthWindowX, 3.35f, ExteriorNorthWallCenterZ - 0.32f),
                    target = new Vector3(HallSouthNorthWindowX + 1.0f, 0.35f, 1.8f),
                    intensity = 2.25f, range = 15.0f, angle = 74f, innerAngle = 34f,
                    color = new Color(0.60f, 0.70f, 0.86f)
                },
                new TempSpot
                {
                    name = "TEMP_MainHall_Daylight_WestSouth",
                    pos = new Vector3(ExteriorWestWallCenterX + 0.48f, 3.35f, -HallWestWindowZ),
                    target = new Vector3(-5.2f, 0.35f, -HallWestWindowZ + 0.5f),
                    intensity = 2.35f, range = 15.5f, angle = 74f, innerAngle = 34f,
                    color = new Color(0.59f, 0.69f, 0.86f)
                },
                new TempSpot
                {
                    name = "TEMP_MainHall_Daylight_WestNorth",
                    pos = new Vector3(ExteriorWestWallCenterX + 0.48f, 3.35f, HallWestWindowZ),
                    target = new Vector3(-5.2f, 0.35f, HallWestWindowZ - 0.5f),
                    intensity = 2.25f, range = 15.5f, angle = 74f, innerAngle = 34f,
                    color = new Color(0.59f, 0.69f, 0.86f)
                }
            };

            var fills = new[]
            {
                // Main Hall restraint fills: cold mid fill, slightly brighter high fill and a
                // quiet neutral low bounce near the floor so the enlarged lobby is never murky.
                new TempFill { name = "TEMP_MainHall_HighFill", pos = new Vector3(-6.0f, 5.9f, 0.0f), intensity = 0.88f, range = 20.0f, color = new Color(0.56f, 0.64f, 0.79f), shadows = true, shadowStrength = 0.84f },
                new TempFill { name = "TEMP_MainHall_LowFill", pos = new Vector3(-5.2f, 2.3f, -1.6f), intensity = 0.46f, range = 12.0f, color = new Color(0.50f, 0.49f, 0.50f) },
                new TempFill { name = "TEMP_MainHall_StairFill", pos = new Vector3(-2.1f, 4.6f, -2.2f), intensity = 0.60f, range = 9.5f, color = new Color(0.53f, 0.62f, 0.79f) },

                // Ground corridor: cooler and slightly darker than the lobby, still readable end to end.
                new TempFill { name = "TEMP_GroundCorridor_West", pos = new Vector3(3.0f, 2.75f, 0.0f), intensity = 0.66f, range = 10.5f, color = new Color(0.54f, 0.61f, 0.76f) },
                new TempFill { name = "TEMP_GroundCorridor_East", pos = new Vector3(10.0f, 2.75f, 0.0f), intensity = 0.72f, range = 11.5f, color = new Color(0.50f, 0.59f, 0.78f) },

                // Ground rooms: one dim cold spill near each exterior window.
                new TempFill { name = "TEMP_Parlour_Window", pos = new Vector3(GroundRoomDoorLeftX, 2.25f, -6.9f), intensity = 0.86f, range = 11.0f, color = new Color(0.51f, 0.60f, 0.77f) },
                new TempFill { name = "TEMP_Refectory_Window", pos = new Vector3(GroundRoomDoorRightX + 0.9f, 2.30f, -5.2f), intensity = 0.88f, range = 11.0f, color = new Color(0.49f, 0.59f, 0.77f) },
                new TempFill { name = "TEMP_Kitchen_Window", pos = new Vector3(GroundRoomDoorLeftX, 2.25f, 6.9f), intensity = 0.84f, range = 11.0f, color = new Color(0.51f, 0.61f, 0.75f) },
                new TempFill { name = "TEMP_Washroom_Window", pos = new Vector3(GroundRoomDoorRightX + 0.9f, 2.30f, 5.2f), intensity = 0.84f, range = 11.0f, color = new Color(0.51f, 0.62f, 0.78f) },

                // Upper corridor / landing: kept dimmer than the lobby for atmosphere.
                new TempFill { name = "TEMP_UpperLanding", pos = new Vector3(-0.1f, 6.20f, 0.50f), intensity = 0.48f, range = 8.0f, color = new Color(0.53f, 0.60f, 0.75f) },
                new TempFill { name = "TEMP_UpperCorridor_West", pos = new Vector3(2.9f, 6.25f, 0.5f), intensity = 0.62f, range = 10.5f, color = new Color(0.54f, 0.61f, 0.76f) },
                new TempFill { name = "TEMP_UpperCorridor_East", pos = new Vector3(10.0f, 6.25f, 0.5f), intensity = 0.70f, range = 11.5f, color = new Color(0.50f, 0.59f, 0.78f) },

                // Upper rooms: one dim cold spill near each exterior window.
                new TempFill { name = "TEMP_Infirmary_Window", pos = new Vector3(UpperRoomDoorLeftX, 6.10f, -6.9f), intensity = 0.82f, range = 11.0f, color = new Color(0.51f, 0.61f, 0.78f) },
                new TempFill { name = "TEMP_Matron_Window", pos = new Vector3(UpperRoomDoorRightX + 0.9f, 6.10f, -5.2f), intensity = 0.82f, range = 11.0f, color = new Color(0.55f, 0.59f, 0.73f) },
                new TempFill { name = "TEMP_GirlsDormitory_Window", pos = new Vector3(UpperRoomDoorLeftX, 6.10f, 6.9f), intensity = 0.82f, range = 11.0f, color = new Color(0.54f, 0.59f, 0.74f) },
                new TempFill { name = "TEMP_BoysDormitory_Window", pos = new Vector3(UpperRoomDoorRightX + 0.9f, 6.10f, 5.2f), intensity = 0.84f, range = 11.0f, color = new Color(0.49f, 0.59f, 0.77f) }
            };

            foreach (TempSpot s in spots)
            {
                var go = new GameObject(s.name);
                go.transform.SetParent(root, false);
                go.transform.position = s.pos;
                go.transform.rotation = Quaternion.LookRotation((s.target - s.pos).normalized, Vector3.up);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = s.color;
                l.intensity = s.intensity;
                l.range = s.range;
                l.spotAngle = s.angle;
                l.innerSpotAngle = s.innerAngle;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.72f;
                l.shadowBias = 0.04f;
                l.shadowNormalBias = 0.35f;
                l.shadowNearPlane = 0.2f;
                l.renderMode = LightRenderMode.ForcePixel;
            }

            foreach (TempFill f in fills)
            {
                var go = new GameObject(f.name);
                go.transform.SetParent(root, false);
                go.transform.position = f.pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = f.color;
                l.intensity = f.intensity;
                l.range = f.range;
                l.shadows = f.shadows ? LightShadows.Soft : LightShadows.None;
                if (f.shadows)
                {
                    l.shadowStrength = f.shadowStrength;
                    l.shadowBias = 0.05f;
                    l.shadowNormalBias = 0.4f;
                    l.shadowNearPlane = 0.2f;
                }
                l.renderMode = LightRenderMode.ForcePixel;
            }

            AddWindowLightBeams(root);
        }

        struct TempSpot
        {
            public string name;
            public Vector3 pos, target;
            public float intensity, range, angle, innerAngle;
            public Color color;
        }

        // Soft, additive-looking light shafts extending inward and downward from the four Main Hall
        // windows. Purely visual transparent meshes stored under Lighting_Temporary/WindowBeams;
        // they cast no shadows and have no colliders.
        static void AddWindowLightBeams(Transform lightingRoot)
        {
            Transform beams = new GameObject("WindowBeams").transform;
            beams.SetParent(lightingRoot, false);
            Material beamMat = OrphanageMaterials.CreateLightBeamMaterial();

            // South and north tall windows (wall plane Z; beam travels into the hall along Z).
            MakeLightBeam(beams, "Beam_Hall_South", beamMat,
                new Vector3(HallSouthNorthWindowX, 3.0f, ExteriorSouthWallCenterZ + ExteriorThickness * 0.5f + 0.04f),
                Vector3.right, new Vector3(0.16f, -0.42f, 0.89f).normalized,
                5.4f, 0.74f, 0.96f, 1.72f, 1.42f);
            MakeLightBeam(beams, "Beam_Hall_North", beamMat,
                new Vector3(HallSouthNorthWindowX, 3.0f, ExteriorNorthWallCenterZ - ExteriorThickness * 0.5f - 0.04f),
                Vector3.right, new Vector3(0.16f, -0.42f, -0.89f).normalized,
                5.4f, 0.74f, 0.96f, 1.72f, 1.42f);

            // West tall windows flanking the main entrance (wall plane X; beam travels along +X).
            MakeLightBeam(beams, "Beam_Hall_WestSouth", beamMat,
                new Vector3(ExteriorWestWallCenterX + ExteriorThickness * 0.5f + 0.04f, 3.0f, -HallWestWindowZ),
                Vector3.forward, new Vector3(0.88f, -0.41f, 0.24f).normalized,
                5.4f, 0.74f, 0.96f, 1.72f, 1.42f);
            MakeLightBeam(beams, "Beam_Hall_WestNorth", beamMat,
                new Vector3(ExteriorWestWallCenterX + ExteriorThickness * 0.5f + 0.04f, 3.0f, HallWestWindowZ),
                Vector3.forward, new Vector3(0.88f, -0.41f, -0.24f).normalized,
                5.4f, 0.74f, 0.96f, 1.72f, 1.42f);
        }

        static void MakeLightBeam(Transform parent, string name, Material mat, Vector3 nearCenter,
            Vector3 horizontalAxis, Vector3 direction, float length,
            float nearHalfW, float farHalfW, float nearHalfH, float farHalfH)
        {
            Vector3 hAxis = horizontalAxis.normalized;
            Vector3 up = Vector3.up;
            Vector3 farCenter = nearCenter + direction * length;

            // Two crossed ribbons (wide face + narrower perpendicular face) form a soft volume.
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            Color nearCol = new Color(0.72f, 0.82f, 1.0f, 1f);
            Color farCol = new Color(0.56f, 0.68f, 0.88f, 0f);
            Vector3 sideNormal = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 verticalNormal = Vector3.Cross(direction, sideNormal).normalized;

            AddBeamQuad(verts, normals, colors, tris, nearCenter, farCenter, hAxis, up, nearHalfW, farHalfW, nearHalfH, farHalfH, nearCol, farCol, sideNormal);
            // Second ribbon seen edge-on from the main view adds a subtle vertical breath.
            Vector3 crossAxis = Vector3.Cross(Vector3.up, hAxis).normalized;
            AddBeamQuad(verts, normals, colors, tris, nearCenter, farCenter, crossAxis, up, nearHalfW * 0.55f, farHalfW * 0.55f, nearHalfH * 0.95f, farHalfH * 0.95f, nearCol, farCol, verticalNormal);

            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        static void AddBeamQuad(List<Vector3> verts, List<Vector3> normals, List<Color> colors, List<int> tris,
            Vector3 nearCenter, Vector3 farCenter, Vector3 axisA, Vector3 axisB,
            float nearHalfA, float farHalfA, float nearHalfB, float farHalfB,
            Color nearCol, Color farCol, Vector3 faceNormal)
        {
            int b = verts.Count;
            verts.Add(nearCenter - axisA * nearHalfA - axisB * nearHalfB);
            verts.Add(nearCenter + axisA * nearHalfA - axisB * nearHalfB);
            verts.Add(farCenter + axisA * farHalfA - axisB * farHalfB);
            verts.Add(farCenter - axisA * farHalfA - axisB * farHalfB);
            for (int i = 0; i < 4; i++) { normals.Add(faceNormal); colors.Add(nearCol); }

            verts.Add(nearCenter - axisA * nearHalfA + axisB * nearHalfB);
            verts.Add(nearCenter + axisA * nearHalfA + axisB * nearHalfB);
            verts.Add(farCenter + axisA * farHalfA + axisB * farHalfB);
            verts.Add(farCenter - axisA * farHalfA + axisB * farHalfB);
            for (int i = 0; i < 4; i++) { normals.Add(faceNormal); colors.Add(nearCol); }

            // Far vertices fade to transparent.
            verts.Add(farCenter - axisA * farHalfA - axisB * farHalfB);
            verts.Add(farCenter + axisA * farHalfA - axisB * farHalfB);
            verts.Add(farCenter + axisA * farHalfA + axisB * farHalfB);
            verts.Add(farCenter - axisA * farHalfA + axisB * farHalfB);
            for (int i = 0; i < 4; i++) { normals.Add(faceNormal); colors.Add(farCol); }

            int nearBase = b, farBase = b + 8;
            // Near cap? We intentionally leave the window-facing end open; add bottom/top and side quads
            // linking the near stripe edges to the faded far quad.
            AddTri(tris, nearBase, nearBase + 1, farBase);
            AddTri(tris, nearBase + 1, farBase + 1, farBase);
            AddTri(tris, nearBase + 4, farBase + 3, nearBase + 5);
            AddTri(tris, nearBase + 5, farBase + 3, farBase + 2);
            // Near top/bottom bands fade quickly toward the far end.
            AddTri(tris, nearBase, farBase, farBase + 3);
            AddTri(tris, nearBase, farBase + 3, nearBase + 4);
            AddTri(tris, nearBase + 1, nearBase + 5, farBase + 2);
            AddTri(tris, nearBase + 1, farBase + 2, farBase + 1);
            // Far end cap (fully transparent, keeps the silhouette closed; omitted for clarity) not needed.
        }

        static void AddTri(List<int> tris, int a, int b, int c)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
        }

        static GameObject CreatePlayer(out PlayerController playerController)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = OrphanageLayout.SpawnPosition;
            player.transform.rotation = Quaternion.Euler(0f, OrphanageLayout.SpawnYaw, 0f);
            player.transform.localScale = Vector3.one;

            var cc = player.AddComponent<CharacterController>();
            cc.height = OrphanageLayout.PlayerControllerHeight;
            cc.radius = OrphanageLayout.PlayerControllerRadius;
            cc.center = new Vector3(0f, OrphanageLayout.PlayerControllerHeight * 0.5f, 0f);
            cc.slopeLimit = 46f;
            cc.stepOffset = 0.32f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            playerController = player.AddComponent<PlayerController>();
            playerController.speed = 5.0f;
            playerController.turnSpeed = 12f;
            playerController.jumpHeight = 1.10f;
            playerController.gravity = -20f;
            playerController.walkByDefault = true;
            playerController.walkSpeed = 2.1f;
            playerController.runSpeed = 5.0f;
            playerController.coyoteTime = 0.10f;
            playerController.jumpBufferTime = 0.12f;
            playerController.groundedStickVelocity = -3f;
            playerController.speedParameter = "Speed";
            playerController.runningParameter = "Running";
            playerController.groundedParameter = "Grounded";
            playerController.jumpParameter = "Jump";

            // E-key proximity prompts for every InteractiveDoor in the scene.
            var doorManager = player.AddComponent<InteractiveDoorManager>();
            doorManager.searchRadius = 3.0f;
            doorManager.facingThreshold = -0.25f;
            doorManager.interactKey = UnityEngine.InputSystem.Key.E;
            return player;
        }

        static GameObject CreateAliceVisual(Transform player, out Animator animator, out AnimatorController controllerAsset)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(OrphanageLayout.AliceModelPath);
            if (model == null)
                throw new System.InvalidOperationException("Alice London model not found at " + OrphanageLayout.AliceModelPath);

            var alice = (GameObject)PrefabUtility.InstantiatePrefab(model);
            alice.name = "AliceVisual";
            alice.transform.SetParent(player, false);
            alice.transform.localPosition = Vector3.zero;
            alice.transform.localRotation = Quaternion.identity;
            alice.transform.localScale = Vector3.one;

            foreach (Collider c in alice.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            if (!TryGetRenderedBounds(alice, out Bounds rawBounds))
                throw new System.InvalidOperationException("Could not measure Alice London skinned geometry.");

            float measuredHeight = rawBounds.size.y;
            float scale = OrphanageLayout.AliceTargetHeight / Mathf.Max(0.01f, measuredHeight);

            // Measure the lowest point relative to the player pivot before scaling. Re-baking after
            // scaling can apply the transform scale twice on some skinned DAE hierarchy setups.
            float rawMinYRelative = rawBounds.min.y - player.position.y;
            float feetOffset = -rawMinYRelative * scale;

            alice.transform.localScale = Vector3.one * scale;
            alice.transform.localPosition = new Vector3(0f, feetOffset, 0f);

            animator = AliceAnimatorBuilder.PrepareControllerAndAttach(alice, out controllerAsset);

            Bounds finalBounds = new Bounds(
                player.position + Vector3.up * feetOffset + (rawBounds.center - player.position) * scale,
                rawBounds.size * scale);
            int skinned = alice.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
            int boneCount = alice.GetComponentsInChildren<Transform>(true).Length;
            Debug.Log(string.Format(
                "ORPHANAGE_ALICE|rawHeight={0:F2}|scale={1:F5}|finalHeight={2:F3}|feetY={3:F3}|x[{4:F2},{5:F2}]|z[{6:F2},{7:F2}]|skinnedMeshes={8}|bones={9}|avatar={10}|controller={11}",
                measuredHeight, scale, finalBounds.size.y, finalBounds.min.y, finalBounds.min.x, finalBounds.max.x,
                finalBounds.min.z, finalBounds.max.z, skinned, boneCount,
                animator.avatar != null ? animator.avatar.name : "none",
                controllerAsset != null ? controllerAsset.name : "none"));

            foreach (SkinnedMeshRenderer smr in alice.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material m = smr.sharedMaterial;
                Debug.Log("ORPHANAGE_ALICE_MATERIAL|renderer=" + smr.name + "|mat=" + (m != null ? m.name : "null") +
                          "|shader=" + (m != null && m.shader != null ? m.shader.name : "null") +
                          "|tex=" + (m != null && m.mainTexture != null ? m.mainTexture.name : "null"));
            }

            return alice;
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

        static void CreateCamera(Transform player)
        {
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 150f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.025f, 0.028f, 0.035f, 1f);
            camGO.AddComponent<AudioListener>();

            var tpc = camGO.AddComponent<ThirdPersonCamera>();
            tpc.target = player;
            tpc.heightOffset = 1.45f;
            tpc.distance = 4.2f;
            tpc.mouseSensitivity = 0.15f;
            tpc.minPitch = -30f;
            tpc.maxPitch = 70f;
            tpc.startPitch = 12f;
            tpc.followSmooth = 14f;
            tpc.collisionRadius = 0.25f;
            tpc.lockCursor = true;

            Quaternion rot = Quaternion.Euler(tpc.startPitch, OrphanageLayout.SpawnYaw, 0f);
            camGO.transform.position = OrphanageLayout.SpawnPosition + Vector3.up * tpc.heightOffset - rot * Vector3.forward * tpc.distance;
            camGO.transform.rotation = rot;
        }

        static void AddSceneFirstInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

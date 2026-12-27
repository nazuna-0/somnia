using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowWonder.OrphanageM1
{
    /// <summary>
    /// Milestone 1 scene builder. Rebuilds Assets/Scenes/SCENE1.unity from scratch as the
    /// architectural layout of the two-storey Victorian orphanage described by M1Plan.
    /// Furniture, props, enemies, gameplay and door interaction are intentionally absent.
    /// </summary>
    public static class OrphanageM1Builder
    {
        public const string ScenePath = "Assets/Scenes/SCENE1.unity";
        public const string MatDir = M1Geometry.RootDir + "/Materials";
        public const string TexDir = M1Geometry.RootDir + "/Textures";

        public const string WindowPrefabPath = "Assets/Scene 1/assets/the-bathroom-free/textures/wooden-window-frame (1)/source/sm_churchWindowFrame.fbx";
        public const string DoorPrefabPath = "Assets/Scene 1/assets/mixed/door-wooden-old-9mb/source/Door_-Wooden_-Old_-_8MB.fbx";
        public const string StairPrefabPath = "Assets/Scene 1/assets/mixed/modular-wooden-stairs-game-ready-asset/source/SM_ModularWoodenStairs_com.fbx";
        public const string AlicePrefabPath = "Assets/Scene 1/assets/Alice London/Alice.DAE";

        // Imported Diorama hallway asset (used for the lobby wall material) and green wallpaper pack (hallways).
        public const string DioramaTexDir = "Assets/PlayerController/Hallways/victorian-mansion-hallway/textures";
        public const string GreenPaperDir = "Assets/VintageVictorianWallpapersFree/Textures/Wallpapers/Wallpaper_11_DarkGreen";
        public const string NewDoorTexDir = "Assets/Scene 1/assets/mixed/door-wooden-old-9mb/textures";
        public const string LightBeamShader = "HollowWonder/LightBeamAdditive";

        static Material mRough, mHallPaper, mLobbyWall, mWain, mFloor, mCeil, mExt, mRoof, mWindowWood, mDoorWood, mDoorFrame, mLightBeam;
        static Transform archRoot, groundRoot, upperRoot, slabsRoot, stairRoot, lightRoot;


        public static void Run()
        {
            AssetDatabase.Refresh();
            PrepareTextures();
            PrepareMaterials();

            M1Geometry.Begin();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            archRoot = new GameObject("SCENE1_Architecture").transform;
            groundRoot = Child("GroundFloor", archRoot);
            upperRoot = Child("UpperFloor", archRoot);
            slabsRoot = Child("Slabs_And_Ceilings", archRoot);
            stairRoot = Child("Staircase", archRoot);
            Child("Walls", groundRoot);
            Child("Doors", groundRoot);
            Child("Windows", groundRoot);
            Child("Walls", upperRoot);
            Child("Doors", upperRoot);
            Child("Windows", upperRoot);

            BuildSlabs();
            BuildWalls();
            BuildOpenings();
            BuildStaircase();
            BuildPlayerAndCamera();
            BuildLighting();

            M1Geometry.End();
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("M1_BUILD " + (saved ? "SAVED" : "FAILED") + " " + ScenePath +
                      " walls=" + M1Plan.Walls.Count +
                      " doors=" + M1Plan.CountOpenings("Door") +
                      " arches=" + M1Plan.CountOpenings("Arch") +
                      " windows=" + (M1Plan.CountOpenings("Window") + M1Plan.CountOpenings("WindowInt")));
        }

        static Transform Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ------------------------------------------------------------------ materials / textures
        static void PrepareTextures()
        {
            string[] normalMaps =
            {
                TexDir + "/T_RoomWall_Normal.png",
                DioramaTexDir + "/Wallpaper_N.jpg",
                GreenPaperDir + "/Wallpaper_11_DarkGreen_NormalMap.png",
                NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_door_Normal.png",
                NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_f_Normal.png",
            };
            foreach (string p in normalMaps)
            {
                var nImp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (nImp != null && nImp.textureType != TextureImporterType.NormalMap)
                {
                    nImp.textureType = TextureImporterType.NormalMap;
                    nImp.SaveAndReimport();
                }
            }
            string[] repeatMaps =
            {
                TexDir + "/T_RoomWall_Rough.png", TexDir + "/T_Hall_Wainscot.png", TexDir + "/T_Hall_Wallpaper.png",
                TexDir + "/T_RoomWall_Normal.png", TexDir + "/T_Exterior_Brick.png",
                DioramaTexDir + "/Wallpaper_BC.jpg", DioramaTexDir + "/Wallpaper_N.jpg",
                GreenPaperDir + "/Wallpaper_11_DarkGreen_BaseColor.png", GreenPaperDir + "/Wallpaper_11_DarkGreen_NormalMap.png",
                NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_door_BaseColor.png", NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_f_BaseColor.png",
                NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_door_Normal.png", NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_f_Normal.png",
            };
            foreach (string p in repeatMaps)
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                bool changed = false;
                if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (imp.anisoLevel != 8) { imp.anisoLevel = 8; changed = true; }
                if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }


        static Material EnsureMat(string name, Texture2D main, Vector2 tiling, Color color, float glossiness, Texture2D normal = null, float bumpScale = 0.8f)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Standard");
            m.mainTexture = main;
            m.mainTextureScale = tiling;
            m.color = color;
            m.SetFloat("_Glossiness", glossiness);
            m.SetFloat("_Metallic", 0f);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D LoadTex(string path)
        {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) throw new System.Exception("Missing texture: " + path);
            return t;
        }

        static void PrepareMaterials()
        {
            Texture2D rough = LoadTex(TexDir + "/T_RoomWall_Rough.png");
            Texture2D roughN = LoadTex(TexDir + "/T_RoomWall_Normal.png");
            Texture2D wainTex = LoadTex(TexDir + "/T_Hall_Wainscot.png");
            Texture2D floorTex = LoadTex(DioramaTexDir + "/Woodfloor_BC.jpg");
            Texture2D plasterTex = LoadTex(DioramaTexDir + "/Plaster_BC.jpg");
            Texture2D brickTex = LoadTex(TexDir + "/T_Exterior_Brick.png");

            // Lobby walls: the Diorama hallway's own green/bronze damask wallpaper (embedded WallPaper material source).
            Texture2D dioramaWall = LoadTex(DioramaTexDir + "/Wallpaper_BC.jpg");
            Texture2D dioramaWallN = LoadTex(DioramaTexDir + "/Wallpaper_N.jpg");
            mLobbyWall = EnsureMat("Hallway Diorama Wall", dioramaWall, new Vector2(0.30f, 0.30f),
                new Color(0.88f, 0.92f, 0.92f), 0.07f, dioramaWallN, 0.85f);

            // Hallway walls: the imported Victorian green damask wallpaper.
            Texture2D greenPaper = LoadTex(GreenPaperDir + "/Wallpaper_11_DarkGreen_BaseColor.png");
            Texture2D greenPaperN = LoadTex(GreenPaperDir + "/Wallpaper_11_DarkGreen_NormalMap.png");
            mHallPaper = EnsureMat("Dioramas Green Wallpaper", greenPaper, new Vector2(0.30f, 0.30f),
                new Color(0.80f, 0.84f, 0.80f), 0.06f, greenPaperN, 0.70f);

            // Room walls: rough wall texture taken from the imported bathroom trim sheet.
            mRough = EnsureMat("M1_RoomWall_Rough", rough, new Vector2(0.38f, 0.38f), new Color(0.96f, 0.94f, 0.90f), 0.08f, roughN, 0.75f);
            // Lobby / hallway wainscot: wood paneling taken from the imported bathroom trim sheet.
            mWain = EnsureMat("M1_Hall_Wainscot", wainTex, new Vector2(0.36f, 0.72f), new Color(0.98f, 0.92f, 0.86f), 0.28f);
            mFloor = EnsureMat("M1_Floor_Wood", floorTex, new Vector2(0.35f, 0.35f), new Color(0.95f, 0.90f, 0.84f), 0.22f);
            mCeil = EnsureMat("M1_Ceiling_Plaster", plasterTex, new Vector2(0.45f, 0.45f), new Color(0.62f, 0.65f, 0.70f), 0.05f);
            mExt = EnsureMat("M1_Exterior_Wall", brickTex, new Vector2(0.55f, 0.90f), new Color(0.74f, 0.64f, 0.60f), 0.04f);
            mRoof = EnsureMat("M1_Roof_Slate", plasterTex, new Vector2(0.30f, 0.30f), new Color(0.27f, 0.28f, 0.30f), 0.10f);
            mWindowWood = EnsureMat("M1_Window_Wood", null, Vector2.one, new Color(0.24f, 0.15f, 0.09f), 0.32f);

            // New wooden door asset: separate leaf and frame materials from its imported PBR textures.
            Texture2D doorTex = LoadTex(NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_door_BaseColor.png");
            Texture2D doorN = LoadTex(NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_door_Normal.png");
            Texture2D frameTex = LoadTex(NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_f_BaseColor.png");
            Texture2D frameN = LoadTex(NewDoorTexDir + "/Door_-Wooden_-Old_-_8MB_f_Normal.png");
            mDoorWood = EnsureMat("M1_Door_Wood_Old", doorTex, new Vector2(1f, 1f), new Color(0.82f, 0.80f, 0.76f), 0.20f, doorN, 0.85f);
            mDoorFrame = EnsureMat("M1_Door_Wood_Old_Frame", frameTex, new Vector2(1f, 1f), new Color(0.82f, 0.80f, 0.76f), 0.16f, frameN, 0.85f);

            // Additive light-shaft material for the subtle lobby sun beams.
            Directory.CreateDirectory(MatDir);
            string beamPath = MatDir + "/M1_Lobby_LightBeam.mat";
            mLightBeam = AssetDatabase.LoadAssetAtPath<Material>(beamPath);
            if (mLightBeam == null)
            {
                mLightBeam = new Material(Shader.Find(LightBeamShader));
                AssetDatabase.CreateAsset(mLightBeam, beamPath);
            }
            mLightBeam.shader = Shader.Find(LightBeamShader);
            mLightBeam.SetColor("_Tint", new Color(0.68f, 0.78f, 0.92f, 1f));
            mLightBeam.SetFloat("_Intensity", 0.09f);
            EditorUtility.SetDirty(mLightBeam);
        }

        static Material ResolveMat(string key)
        {
            switch (key)
            {
                case "Rough": return mRough;
                case "Lobby": return mLobbyWall;
                case "HallPaper": return mHallPaper;
                case "Ext": return mExt;
                default: throw new System.Exception("Unknown material key: " + key);
            }
        }


        // ------------------------------------------------------------------ slabs / ceilings
        static void BuildSlabs()
        {
            float W = M1Plan.Width, D = M1Plan.Depth, E = M1Plan.Ext;
            // Ground floor slab: top at y = 0.
            M1Geometry.Box(slabsRoot, "GroundFloor_Slab", -E, W + E, M1Plan.SlabBotG, M1Plan.SlabTopG, -E, D + E, mFloor, true, false);

            // Four rectangles around the stair well opening (upper floor slab + ground ceiling).
            var rects = new List<Rect>
            {
                Rect.MinMaxRect(-E, -E, M1Plan.HoleX0, D + E),
                Rect.MinMaxRect(M1Plan.HoleX1, -E, W + E, D + E),
                Rect.MinMaxRect(M1Plan.HoleX0, -E, M1Plan.HoleX1, M1Plan.HoleZ0),
                Rect.MinMaxRect(M1Plan.HoleX0, M1Plan.HoleZ1, M1Plan.HoleX1, D + E),
            };
            for (int i = 0; i < rects.Count; i++)
            {
                Rect r = rects[i];
                M1Geometry.Box(slabsRoot, "GroundCeiling_" + (i + 1), r.xMin, r.xMax, M1Plan.GroundCeil, M1Plan.SlabBotU, r.yMin, r.yMax, mCeil, true, false);
                M1Geometry.Box(slabsRoot, "UpperFloor_Slab_" + (i + 1), r.xMin, r.xMax, M1Plan.SlabBotU, M1Plan.SlabTopU, r.yMin, r.yMax, mFloor, true, false);
            }

            M1Geometry.Box(slabsRoot, "UpperCeiling", -E, W + E, M1Plan.UpperCeil, M1Plan.RoofBot, -E, D + E, mCeil, false, false);
            M1Geometry.Box(slabsRoot, "RoofSlab", -E, W + E, M1Plan.RoofBot, M1Plan.RoofTop, -E, D + E, mRoof, false, false);
        }

        // ------------------------------------------------------------------ walls + wainscot
        static void BuildWalls()
        {
            foreach (WallDef w in M1Plan.Walls)
            {
                Transform wallsRoot = (w.Floor == 0 ? groundRoot : upperRoot).Find("Walls");
                Transform wg = Child(w.Name, wallsRoot);
                float mid = (w.C0 + w.C1) * 0.5f;
                BuildLeaf(w, wg, true, w.C0, mid, ResolveMat(w.MatNeg), w.WainNeg);
                BuildLeaf(w, wg, false, mid, w.C1, ResolveMat(w.MatPos), w.WainPos);
            }
        }

        static void BuildLeaf(WallDef w, Transform parent, bool negLeaf, float cA, float cB, Material mat, bool wainscot)
        {
            float y0 = w.Y0, y1 = w.Y1;
            var cuts = new List<float> { w.A0, w.A1 };
            foreach (OpenDef o in w.Openings)
            {
                if (o.A0 > w.A0 + 1e-4f && o.A0 < w.A1 - 1e-4f) cuts.Add(o.A0);
                if (o.A1 > w.A0 + 1e-4f && o.A1 < w.A1 - 1e-4f) cuts.Add(o.A1);
            }
            cuts.Sort();
            var uniq = new List<float>();
            foreach (float c in cuts)
                if (uniq.Count == 0 || Mathf.Abs(c - uniq[uniq.Count - 1]) > 1e-4f) uniq.Add(c);

            string side = negLeaf ? "Neg" : "Pos";
            for (int i = 0; i < uniq.Count - 1; i++)
            {
                float s = uniq[i], e = uniq[i + 1];
                if (e - s < 0.002f) continue;
                float midA = (s + e) * 0.5f;
                OpenDef cover = null;
                foreach (OpenDef o in w.Openings)
                    if (midA > o.A0 && midA < o.A1) { cover = o; break; }

                if (cover == null)
                {
                    AddWallPiece(w, parent, s, e, y0, y1, cA, cB, mat, side + "_Wall");
                    if (wainscot) AddWainscot(w, parent, s, e, cA, cB, y0, negLeaf);
                }
                else
                {
                    if (cover.Bottom > 0.002f)
                        AddWallPiece(w, parent, s, e, y0, y0 + cover.Bottom, cA, cB, mat, side + "_Sill_" + cover.Id);
                    if (cover.Top < (y1 - y0) - 0.002f)
                        AddWallPiece(w, parent, s, e, y0 + cover.Top, y1, cA, cB, mat, side + "_Header_" + cover.Id);
                }
            }
        }

        static void AddWallPiece(WallDef w, Transform parent, float s, float e, float ya, float yb, float cA, float cB, Material mat, string suffix)
        {
            if (w.AlongX)
                M1Geometry.Box(parent, w.Name + "_" + suffix, s, e, ya, yb, cA, cB, mat, true);
            else
                M1Geometry.Box(parent, w.Name + "_" + suffix, cA, cB, ya, yb, s, e, mat, true);
        }

        static void AddWainscot(WallDef w, Transform parent, float s, float e, float cA, float cB, float y0, bool negLeaf)
        {
            const float panelT = 0.03f, trimT = 0.05f;
            const float wainH = 1.10f, capH = 0.09f, baseH = 0.16f;
            float face = negLeaf ? cA : cB;
            float dir = negLeaf ? -1f : 1f;

            if (w.AlongX)
            {
                float pz0 = face, pz1 = face + dir * panelT;
                M1Geometry.Box(parent, w.Name + "_Wainscot", s, e, y0, y0 + wainH, Mathf.Min(pz0, pz1), Mathf.Max(pz0, pz1), mWain, false);
                float cz0 = face, cz1 = face + dir * trimT;
                M1Geometry.Box(parent, w.Name + "_ChairRail", s, e, y0 + wainH, y0 + wainH + capH, Mathf.Min(cz0, cz1), Mathf.Max(cz0, cz1), mWain, false);
                M1Geometry.Box(parent, w.Name + "_Skirting", s, e, y0, y0 + baseH, Mathf.Min(cz0, cz1), Mathf.Max(cz0, cz1), mWain, false);
            }
            else
            {
                float px0 = face, px1 = face + dir * panelT;
                M1Geometry.Box(parent, w.Name + "_Wainscot", Mathf.Min(px0, px1), Mathf.Max(px0, px1), y0, y0 + wainH, s, e, mWain, false);
                float cx0 = face, cx1 = face + dir * trimT;
                M1Geometry.Box(parent, w.Name + "_ChairRail", Mathf.Min(cx0, cx1), Mathf.Max(cx0, cx1), y0 + wainH, y0 + wainH + capH, s, e, mWain, false);
                M1Geometry.Box(parent, w.Name + "_Skirting", Mathf.Min(cx0, cx1), Mathf.Max(cx0, cx1), y0, y0 + baseH, s, e, mWain, false);
            }
        }

        // ------------------------------------------------------------------ doors / arches / windows
        static void BuildOpenings()
        {
            foreach (WallDef w in M1Plan.Walls)
            {
                foreach (OpenDef o in w.Openings)
                {
                    if (o.Kind == "Door") SpawnDoor(w, o);
                    else if (o.Kind == "Arch") BuildArchCasing(w, o);
                    else if (o.Kind == "Window" || o.Kind == "WindowInt") SpawnWindow(w, o);
                    else throw new System.Exception("Unknown opening kind: " + o.Kind);
                }
            }
        }

        static void OpeningCenter(WallDef w, OpenDef o, out float x, out float z)
        {
            x = (w.C0 + w.C1) * 0.5f;
            z = (w.C0 + w.C1) * 0.5f;
            if (w.AlongX) { x = o.Center; z = (w.C0 + w.C1) * 0.5f; }
            else { z = o.Center; x = (w.C0 + w.C1) * 0.5f; }
        }

        static readonly Dictionary<string, char> DoorOpenSide = new Dictionary<string, char>
        {
            // '-' = leaf opens toward the wall's negative thickness side (south / west)
            // '+' = leaf opens toward the wall's positive thickness side (north / east)
            { "Entrance", '+' },
            { "LobbyHall", '-' },
            { "Office", '+' },
            { "Prep_North", '-' },
            { "Prep_West", '+' },
            { "Playroom", '+' },
            { "Dormitory", '+' },
            { "Upper_Dormitory", '-' },
            { "Upper_Alice", '-' },
            { "Upper_SWRoom", '-' },
            { "Upper_BlockBL", '+' },
            { "Upper_BlockBR", '-' },
            { "Upper_BlockTL", '-' },
            { "Upper_BlockTR", '-' },
        };

        static void SpawnDoor(WallDef w, OpenDef o)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            if (prefab == null) throw new System.Exception("Door prefab missing: " + DoorPrefabPath);
            Transform parent = (w.Floor == 0 ? groundRoot : upperRoot).Find("Doors");
            GameObject door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            door.name = "Door_" + o.Id;
            door.transform.position = Vector3.zero;
            door.transform.rotation = Quaternion.identity;
            door.transform.localScale = Vector3.one;

            // The source file contains a closed door copy ("01"), an already-open copy ("01_1")
            // and a C4D camera helper. Keep only the open copy.
            Transform closed = M1Geometry.FindDeep(door.transform, "01");
            if (closed != null && closed != door.transform) Object.DestroyImmediate(closed.gameObject);
            Transform camHelper = M1Geometry.FindDeep(door.transform, "CINEMA_4D_Editor");
            if (camHelper != null) Object.DestroyImmediate(camHelper.gameObject);

            Transform frame = M1Geometry.FindDeep(door.transform, "F_2");
            Transform leaf = M1Geometry.FindDeep(door.transform, "door_2");
            if (frame == null || leaf == null)
                throw new System.Exception("Door prefab structure unexpected: frame=" + (frame != null) + " leaf=" + (leaf != null));

            Bounds frameLocal = UnionBounds(frame.GetComponentsInChildren<Renderer>());
            // Fit the full doorway height (frame outer casing slightly overlaps the rough opening width).
            float s = Mathf.Max(o.Width / frameLocal.size.x, o.Height / frameLocal.size.y);
            Quaternion rot = Quaternion.Euler(0f, (w.AlongX ? 0f : 90f) + (DoorOpenSide[o.Id] == '+' ? 180f : 0f), 0f);
            OpeningCenter(w, o, out float px, out float pz);
            Vector3 frameCenter = rot * (frameLocal.center * s);
            door.transform.position = new Vector3(px - frameCenter.x, w.Y0 + o.Bottom - frameLocal.min.y * s, pz - frameCenter.z);
            door.transform.rotation = rot;
            door.transform.localScale = Vector3.one * s;

            // Wooden leaf + frame materials from the imported door PBR textures ("f" = casing/frame, "door" = leaf/handle).
            foreach (Renderer r in frame.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mDoorFrame;
                r.sharedMaterials = mats;
            }
            foreach (Renderer r in leaf.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string src = mats[i] != null ? mats[i].name : "";
                    mats[i] = src == "f" ? mDoorFrame : mDoorWood;
                }
                r.sharedMaterials = mats;
            }

            // Collider for the opened leaf (aligned with the leaf so it does not block the doorway).
            MeshFilter leafMf = leaf.GetComponent<MeshFilter>();
            if (leafMf == null) leafMf = leaf.GetComponentInChildren<MeshFilter>();
            Vector3 leafSize, leafCenterWorld;
            Quaternion leafRot = leaf.rotation;
            if (leafMf != null && leafMf.sharedMesh != null)
            {
                Bounds mb = leafMf.sharedMesh.bounds;
                leafCenterWorld = leafMf.transform.TransformPoint(mb.center);
                leafSize = Vector3.Scale(mb.size, leafMf.transform.lossyScale);
            }
            else
            {
                Bounds lb = UnionBounds(leaf.GetComponentsInChildren<Renderer>());
                leafCenterWorld = lb.center;
                leafSize = lb.size;
                leafRot = Quaternion.identity;
            }
            M1Geometry.OrientedBox(parent, "Door_" + o.Id + "_LeafCollider", leafCenterWorld,
                new Vector3(Mathf.Max(0.05f, Mathf.Abs(leafSize.x)), Mathf.Max(0.05f, Mathf.Abs(leafSize.y)), Mathf.Max(0.05f, Mathf.Abs(leafSize.z))),
                leafRot, null, true, false);

            Bounds leafWorld = UnionBounds(leaf.GetComponentsInChildren<Renderer>());
            Debug.Log("M1_DOOR " + o.Id + " floor=" + w.Floor + " pos=" + door.transform.position.ToString("F3") +
                      " scale=" + s.ToString("F5") + " frameW=" + (frameLocal.size.x * s).ToString("F3") +
                      " frameH=" + (frameLocal.size.y * s).ToString("F3") +
                      " leafWorldSize=" + leafWorld.size.ToString("F3") + " leafCenter=" + leafWorld.center.ToString("F3") +
                      " side=" + DoorOpenSide[o.Id]);
        }


        static void BuildArchCasing(WallDef w, OpenDef o)
        {
            Transform parent = (w.Floor == 0 ? groundRoot : upperRoot).Find("Doors");
            var cg = Child("Arch_" + o.Id, parent);
            float y0 = w.Y0, top = y0 + o.Top, jam = 0.10f, ear = 0.02f, t = 0.04f;
            float c0 = w.C0 - t, c1 = w.C1 + t;
            float a0 = o.A0, a1 = o.A1;
            float yTop = top + 0.10f;
            if (w.AlongX)
            {
                M1Geometry.Box(cg, "Jamb_L", a0 - jam, a0 + ear, y0, top, c0, c1, mWain, false);
                M1Geometry.Box(cg, "Jamb_R", a1 - ear, a1 + jam, y0, top, c0, c1, mWain, false);
                M1Geometry.Box(cg, "Head", a0 - jam, a1 + jam, top, yTop, c0, c1, mWain, false);
            }
            else
            {
                M1Geometry.Box(cg, "Jamb_L", c0, c1, y0, top, a0 - jam, a0 + ear, mWain, false);
                M1Geometry.Box(cg, "Jamb_R", c0, c1, y0, top, a1 - ear, a1 + jam, mWain, false);
                M1Geometry.Box(cg, "Head", c0, c1, top, yTop, a0 - jam, a1 + jam, mWain, false);
            }
        }

        static void SpawnWindow(WallDef w, OpenDef o)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefabPath);
            if (prefab == null) throw new System.Exception("Window prefab missing: " + WindowPrefabPath);
            Transform parent = (w.Floor == 0 ? groundRoot : upperRoot).Find("Windows");
            GameObject win = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            win.name = "Window_" + o.Id;

            bool interior = o.Kind == "WindowInt";
            bool grand = M1Plan.IsLobbyWindow(o);
            float scale = interior ? M1Plan.WindowInteriorScale : M1Plan.WindowScale;
            Vector3 scaleV = grand
                ? new Vector3(o.Width / M1Plan.WinW * M1Plan.WindowScale, o.Height / M1Plan.WinH * M1Plan.WindowScale, M1Plan.WindowScale)
                : Vector3.one * scale;
            OpeningCenter(w, o, out float px, out float pz);
            float rotY = w.AlongX ? 0f : 90f;
            win.transform.position = new Vector3(px, w.Y0 + (o.Bottom + o.Top) * 0.5f, pz);
            win.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            win.transform.localScale = scaleV;

            // Replace the checker/placeholder material with dark wood.
            foreach (Renderer r in win.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mWindowWood;
                r.sharedMaterials = mats;
            }

            // Collider fills the whole opening so nobody can walk through the frame gaps / glass.
            var bc = win.AddComponent<BoxCollider>();
            bc.size = new Vector3(o.Width / scaleV.x, o.Height / scaleV.y, 0.22f / scaleV.z);
            bc.center = Vector3.zero;
        }


        static Bounds UnionBounds(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0) throw new System.Exception("No renderers for bounds");
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ------------------------------------------------------------------ staircase
        static void BuildStaircase()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StairPrefabPath);
            if (prefab == null) throw new System.Exception("Stair prefab missing: " + StairPrefabPath);
            GameObject stairs = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stairRoot);
            stairs.name = "Staircase_ModularAsset";
            stairs.transform.position = Vector3.zero;
            stairs.transform.rotation = Quaternion.identity;
            stairs.transform.localScale = Vector3.one;
            Bounds b0 = UnionBounds(stairs.GetComponentsInChildren<Renderer>());

            Vector3 scale = new Vector3(M1Plan.StairScaleX, M1Plan.StairScaleY, M1Plan.StairScaleZ);
            stairs.transform.localScale = scale;
            float rootX = M1Plan.StairCenterX - (b0.min.x + b0.max.x) * 0.5f * scale.x;
            float rootY = M1Plan.GF - b0.min.y * scale.y;
            float rootZ = M1Plan.StairTopZ - b0.min.z * scale.z;
            stairs.transform.position = new Vector3(rootX, rootY, rootZ);

            // Walkable ramp collider aligned with the tread nosings (top at the south balcony edge).
            float rise = M1Plan.UF - M1Plan.GF;      // 3.75
            float run = M1Plan.StairRun;             // 5.955
            float len = Mathf.Sqrt(rise * rise + run * run);
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(angle, 0f, 0f);
            Vector3 up = rot * Vector3.up;
            Vector3 mid = new Vector3(M1Plan.StairCenterX, (M1Plan.GF + M1Plan.UF) * 0.5f,
                (M1Plan.StairTopZ + M1Plan.StairFootZ) * 0.5f);

            const float rampT = 0.14f;
            M1Geometry.OrientedBox(stairRoot, "Stair_RampCollider", mid - up * (rampT * 0.5f),
                new Vector3(M1Plan.StairWidth, rampT, len), rot, null, true);

            const float sideH = 1.02f;
            Vector3 sideC = mid + up * (sideH * 0.5f);
            float half = M1Plan.StairWidth * 0.5f + 0.03f;
            // Trim both ends of the sloped side barriers so they do not protrude past the stair foot
            // (where they would block the ground-floor approach to the first step).
            Vector3 along = rot * Vector3.forward;
            float sideLen = len - 1.2f;
            Vector3 sideMid = sideC - along * 0.55f;
            M1Geometry.OrientedBox(stairRoot, "Stair_SideCollider_East",
                new Vector3(M1Plan.StairCenterX + half, sideMid.y, sideMid.z),
                new Vector3(0.06f, sideH, sideLen), rot, null, true, false);
            M1Geometry.OrientedBox(stairRoot, "Stair_SideCollider_West",
                new Vector3(M1Plan.StairCenterX - half, sideMid.y, sideMid.z),
                new Vector3(0.06f, sideH, sideLen), rot, null, true, false);

            // Open-baluster guards around the double-height lobby void. The south edge is split
            // so the grand staircase can arrive at the upper balcony.
            Transform guards = Child("Lobby_Void_Guards", stairRoot);
            BuildGuard(guards, "Guard_West", M1Plan.HoleX0, M1Plan.HoleZ0, M1Plan.HoleX0, M1Plan.HoleZ1, M1Plan.UF);
            BuildGuard(guards, "Guard_East", M1Plan.HoleX1, M1Plan.HoleZ0, M1Plan.HoleX1, M1Plan.HoleZ1, M1Plan.UF);
            BuildGuard(guards, "Guard_North", M1Plan.HoleX0, M1Plan.HoleZ1, M1Plan.HoleX1, M1Plan.HoleZ1, M1Plan.UF);
            BuildGuard(guards, "Guard_South_W", M1Plan.HoleX0, M1Plan.HoleZ0, M1Plan.StairMinX - 0.02f, M1Plan.HoleZ0, M1Plan.UF);
            BuildGuard(guards, "Guard_South_E", M1Plan.StairMaxX + 0.02f, M1Plan.HoleZ0, M1Plan.HoleX1, M1Plan.HoleZ0, M1Plan.UF);

            // Wooden newel posts at the foot of the flight (prominent lobby feature).
            M1Geometry.Box(stairRoot, "Stair_Newel_Foot_W", M1Plan.StairMinX - 0.02f, M1Plan.StairMinX + 0.12f,
                M1Plan.GF, M1Plan.GF + 1.22f, M1Plan.StairFootZ - 0.14f, M1Plan.StairFootZ, mWain, false);
            M1Geometry.Box(stairRoot, "Stair_Newel_Foot_E", M1Plan.StairMaxX - 0.12f, M1Plan.StairMaxX + 0.02f,
                M1Plan.GF, M1Plan.GF + 1.22f, M1Plan.StairFootZ - 0.14f, M1Plan.StairFootZ, mWain, false);

            Bounds sb = UnionBounds(stairs.GetComponentsInChildren<Renderer>());
            Debug.Log("M1_STAIRS assetBounds center=" + sb.center.ToString("F3") + " size=" + sb.size.ToString("F3") +
                      " Ramp: rise=" + rise.ToString("F2") + " run=" + run.ToString("F2") + " angle=" + angle.ToString("F2") +
                      " len=" + len.ToString("F3") + " mid=" + mid.ToString("F3") +
                      " width=" + M1Plan.StairWidth.ToString("F3") + " footZ=" + M1Plan.StairFootZ.ToString("F3"));
        }


        /// <summary>Open wooden balustrade following the stair slope: handrail, newels and vertical balusters.</summary>
        static void BuildSlopedBalustrade(Transform parent, string name, float x, float zTop, float zBot, float yBot, float yTop)
        {
            float run = zBot - zTop, rise = yTop - yBot;
            float midY = (yBot + yTop) * 0.5f, midZ = (zTop + zBot) * 0.5f;
            float len = Mathf.Sqrt(run * run + rise * rise);
            float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(ang, 0f, 0f);

            // Newel posts at the foot and head of the flight.
            M1Geometry.Box(parent, name + "_Newel_Foot", x - 0.07f, x + 0.07f, yBot, yBot + 1.16f, zBot - 0.07f, zBot + 0.07f, mWain, false);
            M1Geometry.Box(parent, name + "_Newel_Head", x - 0.07f, x + 0.07f, yTop, yTop + 1.16f, zTop - 0.07f, zTop + 0.07f, mWain, false);

            // Sloped handrail and bottom rail.
            float railH = 0.96f;
            M1Geometry.OrientedBox(parent, name + "_HandRail", new Vector3(x, midY + railH, midZ),
                new Vector3(0.085f, 0.08f, len), rot, mWain, false);
            M1Geometry.OrientedBox(parent, name + "_BaseRail", new Vector3(x, midY + 0.10f, midZ),
                new Vector3(0.06f, 0.07f, len), rot, mWain, false);

            // Vertical balusters spaced evenly along the run.
            float usable = run - 0.30f;
            int count = Mathf.Max(2, Mathf.RoundToInt(usable / 0.17f));
            for (int i = 0; i <= count; i++)
            {
                float z = Mathf.Lerp(zBot - 0.15f, zTop + 0.15f, i / (float)count);
                float t = Mathf.InverseLerp(zBot, zTop, z);
                float ys = Mathf.Lerp(yBot, yTop, t);
                float y0 = ys + 0.10f, y1 = ys + railH - 0.02f;
                M1Geometry.Box(parent, name + "_Baluster_" + i, x - 0.022f, x + 0.022f, y0, y1, z - 0.022f, z + 0.022f, mWain, false);
            }
        }

        static void BuildGuard(Transform parent, string name, float x0, float z0, float x1, float z1, float floorY)
        {
            var g = Child(name, parent);
            bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
            float a0 = alongX ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1);
            float a1 = alongX ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1);
            float c = alongX ? z0 : x0;

            // Open wooden balustrade: shoe rail, bottom rail, top handrail, balusters and newels.
            float railHalf = 0.05f, bottomHalf = 0.03f;
            float topBot = floorY + 0.92f, topTop = floorY + 1.02f;
            float shoeBot = floorY, shoeTop = floorY + 0.10f;
            float footBot = floorY + 0.10f, footTop = floorY + 0.16f;
            if (alongX)
            {
                M1Geometry.Box(g, name + "_Base", a0, a1, shoeBot, shoeTop, c - bottomHalf, c + bottomHalf, mWain, false);
                M1Geometry.Box(g, name + "_BottomRail", a0, a1, footBot, footTop, c - bottomHalf, c + bottomHalf, mWain, false);
                M1Geometry.Box(g, name + "_HandRail", a0 - 0.04f, a1 + 0.04f, topBot, topTop, c - railHalf, c + railHalf, mWain, false);
                M1Geometry.Box(g, name + "_Collider", a0, a1, floorY, floorY + 1.06f, c - 0.06f, c + 0.06f, null, true, false);
            }
            else
            {
                M1Geometry.Box(g, name + "_Base", c - bottomHalf, c + bottomHalf, shoeBot, shoeTop, a0, a1, mWain, false);
                M1Geometry.Box(g, name + "_BottomRail", c - bottomHalf, c + bottomHalf, footBot, footTop, a0, a1, mWain, false);
                M1Geometry.Box(g, name + "_HandRail", c - railHalf, c + railHalf, topBot, topTop, a0 - 0.04f, a1 + 0.04f, mWain, false);
                M1Geometry.Box(g, name + "_Collider", c - 0.06f, c + 0.06f, floorY, floorY + 1.06f, a0, a1, null, true, false);
            }

            // Balusters.
            float span = a1 - a0 - 0.26f;
            int count = Mathf.Max(2, Mathf.RoundToInt(span / 0.16f));
            for (int i = 0; i <= count; i++)
            {
                float a = Mathf.Lerp(a0 + 0.13f, a1 - 0.13f, i / (float)count);
                if (alongX)
                    M1Geometry.Box(g, name + "_Baluster_" + i, a - 0.022f, a + 0.022f, footTop, topBot, c - 0.022f, c + 0.022f, mWain, false);
                else
                    M1Geometry.Box(g, name + "_Baluster_" + i, c - 0.022f, c + 0.022f, footTop, topBot, a - 0.022f, a + 0.022f, mWain, false);
            }

            // Newel posts at both ends.
            for (int i = 0; i < 2; i++)
            {
                float a = i == 0 ? a0 : a1;
                float px = alongX ? a : c;
                float pz = alongX ? c : a;
                M1Geometry.Box(g, name + "_Newel_" + (i == 0 ? "A" : "B"), px - 0.065f, px + 0.065f, floorY, floorY + 1.14f, pz - 0.065f, pz + 0.065f, mWain, false);
            }
        }

        // ------------------------------------------------------------------ player / camera / light
        static void BuildPlayerAndCamera()
        {
            // Player (Alice) with third-person camera rig.
            var player = new GameObject("Player_Alice");
            player.tag = "Player";
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.stepOffset = 0.32f;
            cc.slopeLimit = 48f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0.001f;
            var pc = player.AddComponent<PlayerController>();
            pc.speed = 3.2f;
            pc.walkByDefault = true;
            pc.walkSpeed = 2.0f;
            pc.runSpeed = 4.2f;
            Vector3 spawn = new Vector3(3.2f, 0.06f, 9.8f);
            player.transform.position = spawn;
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            GameObject alicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AlicePrefabPath);
            if (alicePrefab != null)
            {
                GameObject alice = (GameObject)PrefabUtility.InstantiatePrefab(alicePrefab, player.transform);
                alice.name = "Alice_Visual";
                alice.transform.position = new Vector3(0f, 0f, 0f);
                alice.transform.rotation = Quaternion.identity;
                alice.transform.localScale = Vector3.one;
                Bounds ab = UnionBounds(alice.GetComponentsInChildren<Renderer>());
                float targetHeight = 1.68f;
                float s = ab.size.y > 0.01f ? targetHeight / ab.size.y : 1f;
                alice.transform.localScale = Vector3.one * s;
                Bounds ab2 = UnionBounds(alice.GetComponentsInChildren<Renderer>());
                alice.transform.localPosition = new Vector3(-ab2.center.x, -ab2.min.y, -ab2.center.z);
                Debug.Log("M1_ALICE naturalHeight=" + ab.size.y.ToString("F3") + " scale=" + s.ToString("F4") + " finalHeight=" + ab2.size.y.ToString("F3"));
            }
            else Debug.LogError("M1_ALICE prefab missing: " + AlicePrefabPath);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 250f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.38f, 0.44f, 0.54f);
            camGO.AddComponent<AudioListener>();
            var tpc = camGO.AddComponent<ThirdPersonCamera>();
            tpc.target = player.transform;
            tpc.heightOffset = 1.45f;
            tpc.distance = 4.6f;
            tpc.minDistance = 1.8f;
            tpc.maxDistance = 6.0f;
            tpc.startPitch = 12f;
            tpc.lockCursor = true;
            camGO.transform.position = spawn + new Vector3(-2.6f, 2.2f, 0f);
            camGO.transform.rotation = Quaternion.Euler(10f, 90f, 0f);
        }

        static void BuildLighting()
        {
            lightRoot = new GameObject("SCENE1_Lighting").transform;

            // Cool, desaturated daylight sun entering through the lobby's west windows.
            Transform sunGO = Child("Sun_Daylight", lightRoot);
            var sun = sunGO.gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.70f, 0.79f, 0.92f);
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            sunGO.position = new Vector3(0f, 6f, 0f);
            sunGO.rotation = Quaternion.Euler(40f, 55f, 0f);

            // Muted grey ambience + subtle cool interior haze.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.29f, 0.31f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.19f, 0.20f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.10f, 0.12f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.010f;
            RenderSettings.fogColor = new Color(0.10f, 0.11f, 0.13f);
            RenderSettings.reflectionIntensity = 0.55f;

            // Day-light window sources (cool, soft shadows): only lobby windows receive them.
            Color day = new Color(0.67f, 0.77f, 0.92f);
            AddSpot("Lobby_Daylight_W_North", new Vector3(0.50f, 2.45f, 15.4f), Quaternion.Euler(30f, 90f, 0f), 1.35f, 26f, 86f, day, true);
            AddSpot("Lobby_Daylight_W_South", new Vector3(0.50f, 2.45f, 4.2f), Quaternion.Euler(30f, 90f, 0f), 1.35f, 26f, 86f, day, true);
            AddSpot("Lobby_Daylight_South", new Vector3(5.2f, 2.45f, 0.50f), Quaternion.Euler(34f, 0f, 0f), 0.95f, 20f, 82f, day, false);
            AddSpot("Lobby_Daylight_North", new Vector3(5.0f, 2.45f, 18.45f), Quaternion.Euler(34f, 180f, 0f), 0.95f, 20f, 82f, day, false);

            // Soft cool fills so corners stay readable but gloomy.
            Color fill = new Color(0.54f, 0.62f, 0.72f);
            AddPoint("Lobby_Fill_Ground", new Vector3(4.6f, 2.7f, 8.6f), 0.62f, 17f, fill);
            AddPoint("Lobby_Fill_Void", new Vector3(8.5f, 6.15f, 10.3f), 0.52f, 16f, fill);
            AddPoint("Hall_Fill_Central", new Vector3(12.4f, 2.8f, 5.6f), 0.48f, 14f, fill);
            AddPoint("Hall_Fill_Upper", new Vector3(22.0f, 5.9f, 17.3f), 0.42f, 16f, fill);
            AddPoint("Hall_Fill_East", new Vector3(30.8f, 2.9f, 9.0f), 0.40f, 15f, fill);

            BuildLobbyBeams();
        }

        static void AddSpot(string name, Vector3 pos, Quaternion rot, float intensity, float range, float angle, Color color, bool shadows)
        {
            Transform t = Child(name, lightRoot);
            t.position = pos;
            t.rotation = rot;
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.40f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = shadows ? 0.72f : 0f;
            l.shadowBias = 0.04f;
            l.shadowNormalBias = 0.4f;
        }

        static void AddPoint(string name, Vector3 pos, float intensity, float range, Color color)
        {
            Transform t = Child(name, lightRoot);
            t.position = pos;
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static void BuildLobbyBeams()
        {
            Transform beamRoot = Child("VolumetricBeams", lightRoot);
            // Cool daylight enters through the west and south lobby windows; subtle shafts are
            // placed only there (the north window is lit by its soft spot fill instead).
            Vector3 dir = (Quaternion.Euler(40f, 55f, 0f) * Vector3.forward).normalized;
            float midY = (M1Plan.LobbyWinSill + M1Plan.LobbyWinTop) * 0.5f;
            float len = Mathf.Min(1.55f, (midY - 0.55f) / Mathf.Abs(dir.y));
            foreach (WallDef w in M1Plan.Walls)
            {
                if (w.Floor != 0) continue;
                foreach (OpenDef o in w.Openings)
                {
                    if (!M1Plan.IsLobbyWindow(o)) continue;
                    Vector3 start;
                    if (!w.AlongX && w.C0 < 0f) start = new Vector3(0.10f, midY, o.Center);            // west wall
                    else if (w.AlongX && w.C0 < 0f) start = new Vector3(o.Center, midY, 0.10f);       // south wall
                    else continue;

                    var go = new GameObject("Beam_" + o.Id);
                    go.transform.SetParent(beamRoot, false);
                    go.transform.position = start;
                    go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = M1Geometry.GetBeamMesh(len, o.Width * 0.18f, o.Width * 0.46f);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mLightBeam;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
        }
    }
}

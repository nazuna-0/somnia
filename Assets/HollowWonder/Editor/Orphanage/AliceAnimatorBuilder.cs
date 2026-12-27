using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>
    /// Configures Alice London (Bip01 rig) as a Humanoid and wires the supplied Mixamo clips
    /// (Female Start Walking, Jogging, Jump) through Unity's Humanoid retargeting.
    ///
    /// The supplied folder contains no Idle and no Landing clip. Idle is therefore a single-frame
    /// Humanoid pose sampled from the walk cycle's passing pose (so Alice stands naturally rather
    /// than in a T-pose); landing shares the Jump state's exit back into Locomotion. Nothing
    /// external is imported.
    /// </summary>
    public static class AliceAnimatorBuilder
    {
        public const string MissingClipsNote =
            "Supplied animation folder has Walk (Female Start Walking, 1.87 s), Run (Jogging, 2.57 s) and Jump (1.67 s) Mixamo FBX clips; " +
            "no Idle and no Landing clip were supplied. Idle uses a sampled walk passing pose; landing returns from Jump to Locomotion.";

        public const string IdleStateName = "Locomotion";

        static readonly string[] NormalMapFiles =
        {
            "AliceL_Cloth_NM.png", "AliceL_Eye_NM.png", "AliceL_Skin_NM.png", "AliceL_Skirt_NM.png", "hair_NM.png"
        };

        public static Animator PrepareControllerAndAttach(GameObject aliceVisual, out AnimatorController controller)
        {
            ConfigureAliceAssetImport();

            AnimationClip walk = LoadClip(OrphanageLayout.WalkAnimPath, "Walk");
            AnimationClip run = LoadClip(OrphanageLayout.JogAnimPath, "Run");
            AnimationClip jump = LoadClip(OrphanageLayout.JumpAnimPath, "Jump");

            if (walk == null || run == null || jump == null)
            {
                Debug.LogError("ALICE_ANIMATION_MISSING|walk=" + (walk != null) + "|run=" + (run != null) + "|jump=" + (jump != null));
                controller = null;
                return ConfigureAnimatorComponent(aliceVisual, null);
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(OrphanageLayout.IdleClipPath) != null)
                AssetDatabase.DeleteAsset(OrphanageLayout.IdleClipPath);
            if (AssetDatabase.LoadAssetAtPath<Object>(OrphanageLayout.AnimatorControllerPath) != null)
                AssetDatabase.DeleteAsset(OrphanageLayout.AnimatorControllerPath);

            AnimationClip idle = CreateIdlePoseClip(walk, OrphanageLayout.IdleClipPath);
            controller = BuildController(idle, walk, run, jump);

            Animator animator = ConfigureAnimatorComponent(aliceVisual, controller);
            Debug.Log("ALICE_ANIMATION_READY|idle=" + idle.length.ToString("F2") + "s(pose from walk)|walk=" + walk.length.ToString("F2") +
                      "s|run=" + run.length.ToString("F2") + "s|jump=" + jump.length.ToString("F2") + "s|note=" + MissingClipsNote);
            return animator;
        }

        static Animator ConfigureAnimatorComponent(GameObject aliceVisual, AnimatorController controller)
        {
            Animator rootAnimator = aliceVisual.GetComponent<Animator>();
            foreach (Animator extra in aliceVisual.GetComponentsInChildren<Animator>(true))
                if (extra != rootAnimator) Object.DestroyImmediate(extra);
            if (rootAnimator == null) rootAnimator = aliceVisual.AddComponent<Animator>();

            Avatar avatar = null;
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(OrphanageLayout.AliceModelPath))
            {
                avatar = obj as Avatar;
                if (avatar != null) break;
            }
            if (avatar != null) rootAnimator.avatar = avatar;
            else Debug.LogError("ALICE_AVATAR_MISSING|" + OrphanageLayout.AliceModelPath);

            rootAnimator.runtimeAnimatorController = controller;
            rootAnimator.applyRootMotion = false;
            rootAnimator.updateMode = AnimatorUpdateMode.Normal;
            rootAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return rootAnimator;
        }

        static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip jump)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(OrphanageLayout.AnimatorControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Running", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            AnimatorControllerLayer[] layers = controller.layers;
            AnimatorStateMachine machine = layers[0].stateMachine;

            var tree = new BlendTree
            {
                name = "AliceLocomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            // PlayerController drives Speed = planar speed / run speed, so walk sits at 2.1/5.0 = 0.42.
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 0.42f);
            tree.AddChild(run, 1.0f);

            AnimatorState loco = machine.AddState(IdleStateName, new Vector3(260f, 120f, 0f));
            loco.motion = tree;
            loco.speed = 1f;
            loco.writeDefaultValues = true;
            machine.defaultState = loco;

            AnimatorState jumpState = machine.AddState("Jump", new Vector3(520f, 120f, 0f));
            jumpState.motion = jump;
            jumpState.speed = 1f;
            jumpState.writeDefaultValues = true;

            AnimatorStateTransition toJump = loco.AddTransition(jumpState);
            toJump.name = "Locomotion -> Jump";
            toJump.hasExitTime = false;
            toJump.hasFixedDuration = true;
            toJump.duration = 0.08f;
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            AnimatorStateTransition fromJump = jumpState.AddTransition(loco);
            fromJump.name = "Jump -> Locomotion (landed)";
            fromJump.hasExitTime = false;
            fromJump.hasFixedDuration = true;
            fromJump.duration = 0.12f;
            fromJump.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            // Safety exit if the jump clip finishes while the grounded flag has already been restored.
            AnimatorStateTransition jumpClipDone = jumpState.AddTransition(loco);
            jumpClipDone.name = "Jump clip complete";
            jumpClipDone.hasExitTime = true;
            jumpClipDone.exitTime = 0.92f;
            jumpClipDone.hasFixedDuration = true;
            jumpClipDone.duration = 0.12f;

            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(loco);
            EditorUtility.SetDirty(jumpState);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static AnimationClip LoadClip(string path, string alias)
        {
            AnimationClip fallback = null;
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var clip = obj as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                if (clip.name == alias) return clip;
                if (fallback == null) fallback = clip;
            }
            return fallback;
        }

        static float FindPassingPoseTime(AnimationClip walk)
        {
            // Choose the moment in the walk cycle where left/right upper legs pass each other
            // (legs closest to parallel) as a natural standing idle pose.
            var upper = new Dictionary<string, AnimationCurve>();
            var lower = new Dictionary<string, AnimationCurve>();
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(walk))
            {
                AnimationCurve c = AnimationUtility.GetEditorCurve(walk, b);
                if (c == null) continue;
                if (b.propertyName == "Left Upper Leg Front-Back" || b.propertyName == "Right Upper Leg Front-Back")
                    upper[b.propertyName] = c;
                else if (b.propertyName == "Left Lower Leg Stretch" || b.propertyName == "Right Lower Leg Stretch")
                    lower[b.propertyName] = c;
            }
            if (upper.Count < 2) return 0f;

            float bestT = 0f, bestScore = float.MaxValue;
            for (float t = 0f; t < walk.length; t += 1f / 30f)
            {
                float score = Mathf.Abs(upper["Left Upper Leg Front-Back"].Evaluate(t) - upper["Right Upper Leg Front-Back"].Evaluate(t));
                if (lower.Count >= 2)
                    score += 0.5f * Mathf.Abs(lower["Left Lower Leg Stretch"].Evaluate(t) - lower["Right Lower Leg Stretch"].Evaluate(t));
                if (score < bestScore) { bestScore = score; bestT = t; }
            }
            return bestT;
        }

        static AnimationClip CreateIdlePoseClip(AnimationClip walk, string path)
        {
            float sampleTime = FindPassingPoseTime(walk);
            var idle = new AnimationClip { name = "Alice_Idle_Pose", frameRate = 30f, wrapMode = WrapMode.Loop };
            int added = 0;
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(walk))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(walk, b);
                if (curve == null || curve.length == 0) continue;
                float value = curve.Evaluate(sampleTime);
                var pose = new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f / 30f, value));
                idle.SetCurve(b.path, b.type, b.propertyName, pose);
                added++;
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(idle);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(idle, settings);
            AssetDatabase.CreateAsset(idle, path);
            Debug.Log("ALICE_IDLE_POSE|sampleTime=" + sampleTime.ToString("F3") + "|curves=" + added + "|path=" + path);
            return idle;
        }

        public static void ConfigureAliceAssetImport()
        {
            foreach (string file in NormalMapFiles)
            {
                string path = "Assets/Scene 1/assets/Alice London/" + file;
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                if (ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.sRGBTexture = false;
                    ti.SaveAndReimport();
                }
            }

            ConfigureHumanoid(OrphanageLayout.AliceModelPath, false, null, false);
            ConfigureHumanoid(OrphanageLayout.WalkAnimPath, true, "Walk", true);
            ConfigureHumanoid(OrphanageLayout.JogAnimPath, true, "Run", true);
            ConfigureHumanoid(OrphanageLayout.JumpAnimPath, true, "Jump", false);
        }

        /// <summary>
        /// Imports a model as a Humanoid (Create From This Model). For animation-only FBX files the
        /// single take is renamed (Walk/Run/Jump) and looped as appropriate.
        /// </summary>
        static void ConfigureHumanoid(string path, bool importAnimation, string clipAlias, bool loop)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) { Debug.LogWarning("ALICE_IMPORT_MISSING|" + path); return; }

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
            if (mi.importAnimation != importAnimation)
            {
                mi.importAnimation = importAnimation;
                dirty = true;
            }
            if (dirty) mi.SaveAndReimport();

            if (!importAnimation || clipAlias == null) return;

            mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) return;
            ModelImporterClipAnimation[] defaults = mi.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0) return;

            var clips = new List<ModelImporterClipAnimation>();
            bool needsChange = mi.clipAnimations == null || mi.clipAnimations.Length == 0;
            foreach (ModelImporterClipAnimation src in defaults)
            {
                if (src.name.StartsWith("__preview__") || src.takeName.StartsWith("__preview__")) continue;
                var c = src;
                c.name = clips.Count == 0 ? clipAlias : clipAlias + "_" + clips.Count;
                c.loopTime = loop;
                c.loopPose = loop;
                clips.Add(c);
            }
            if (clips.Count == 0) return;

            if (!needsChange)
            {
                needsChange = mi.clipAnimations.Length != clips.Count || mi.clipAnimations[0].name != clips[0].name ||
                              mi.clipAnimations[0].loopTime != clips[0].loopTime;
            }

            var sb = new StringBuilder();
            foreach (ModelImporterClipAnimation c in clips)
                sb.Append(c.takeName).Append("->").Append(c.name).Append("(loop=").Append(c.loopTime).Append(");");
            if (needsChange)
            {
                mi.clipAnimations = clips.ToArray();
                mi.SaveAndReimport();
                Debug.Log("ALICE_IMPORT_CLIPS|" + path + "|" + sb);
            }
        }
    }
}

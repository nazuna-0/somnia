using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// Stands the White Rabbit in EnemyTest up and gives it real steps. The model was tipped -90 degrees under its own
    /// Animator, which only looks right until the Humanoid animation starts and lays it on its back. Its one supplied
    /// clip has no leg motion, so the legs use the walk loop and the supplied jog; arms, head and torso keep the rabbit's clip.
    /// AI, collider, waypoints, speeds and the original AC_WhiteRabbit controller are not changed.
    /// </summary>
    public static class EnemyWalkFix
    {
        const string ScenePath = "Assets/Scenes/EnemyTest.unity", Dir = "Assets/HollowWonder/Animations/EnemyWalk";
        const string Model = "Assets/Scene 1/assets/PC _ Computer - Alice_ Madness Returns - Non-Playable Characters - White Rabbit/White Rabbit/White Rabbit.dae";
        /// <summary>Playback rates at which the planted foot stays put at the AI's patrol (1.5) and chase (3.2) speeds.</summary>
        public static float WalkRate = 2.0f, RunRate = 1.8f;

        [MenuItem("Hollow Wonder/Repair Enemy Walk (EnemyTest)")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Animator an = Object.FindObjectOfType<EnemyAI>().animator; Transform rabbit = an.transform, enemy = an.GetComponentInParent<EnemyAI>().transform;
            AnimationClip own = Clip(Model, "Take 001"), walk = OpeningArt.Load<AnimationClip>("Assets/HollowWonder/Animations/OrphanageOpening/Alice_Walk_Loop.anim"), run = Clip("Assets/Scene 1/animation/Jogging.fbx", "Run");
            an.runtimeAnimatorController = Controller(own, walk, run); an.applyRootMotion = false;

            float lift = enemy.GetComponent<CharacterController>().skinWidth; Vector3 e = enemy.position; enemy.position = new Vector3(e.x, lift, e.z); // where the controller settles once it moves
            // Upright, with the standing pose stored so it also looks right before Play is pressed.
            rabbit.localRotation = Quaternion.identity; rabbit.localPosition = Vector3.zero; Vector3 at = rabbit.position;
            own.SampleAnimation(rabbit.gameObject, 0); rabbit.SetPositionAndRotation(at, enemy.rotation);
            Vector3 hips = an.GetBoneTransform(HumanBodyBones.Hips).position - enemy.position; float low = float.MaxValue;
            foreach (SkinnedMeshRenderer r in rabbit.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); r.BakeMesh(m, true); foreach (Vector3 v in m.vertices) low = Mathf.Min(low, r.transform.TransformPoint(v).y); Object.DestroyImmediate(m); }
            // Body over the collider; soles on the floor, allowing for the gap a CharacterController keeps below itself.
            rabbit.localPosition = new Vector3(-hips.x, -low, -hips.z);
            var ground = rabbit.GetComponent<EnemyFootGrounding>(); if (ground == null) ground = rabbit.gameObject.AddComponent<EnemyFootGrounding>(); ground.body = enemy.GetComponent<CharacterController>();
            FootPoints(an, ground); EditorUtility.SetDirty(ground);
            var hop = rabbit.GetComponentInParent<RabbitHopMotion>(); hop.hopHeight = 0; hop.maxLeanDegrees = 3; // it steps now, so it no longer needs the bounce that stood in for walking
            foreach (Transform t in rabbit.GetComponentsInChildren<Transform>()) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(an); EditorUtility.SetDirty(hop); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log($"ENEMY_FIXED|local {rabbit.localPosition:F3}|lowest point was {low:F3}");
        }

        /// <summary>The outermost skin points of each foot, so the lowest one is known however the foot is tilted.</summary>
        static void FootPoints(Animator an, EnemyFootGrounding g)
        {
            var bones = new System.Collections.Generic.List<Transform>(); var points = new System.Collections.Generic.List<Vector3>();
            var feet = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
            foreach (SkinnedMeshRenderer r in an.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh m = r.sharedMesh; Vector3[] v = m.vertices; BoneWeight[] w = m.boneWeights; Matrix4x4[] bind = m.bindposes;
                for (int b = 0; b < r.bones.Length; b++)
                {
                    if (!feet.Any(f => r.bones[b] == f || r.bones[b].IsChildOf(f))) continue;
                    var skin = Enumerable.Range(0, v.Length).Where(k => w[k].boneIndex0 == b).Select(k => bind[b].MultiplyPoint3x4(v[k])).ToArray(); if (skin.Length == 0) continue;
                    var keep = new System.Collections.Generic.HashSet<Vector3>();
                    for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) { var d = new Vector3(x, y, z); keep.Add(skin.OrderByDescending(p => Vector3.Dot(p, d)).First()); }
                    foreach (Vector3 p in keep) { bones.Add(r.bones[b]); points.Add(p); }
                }
            }
            g.bones = bones.ToArray(); g.points = points.ToArray(); Debug.Log("ENEMY|foot points " + points.Count);
        }

        static AnimationClip Clip(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name == name);

        static AnimatorController Controller(AnimationClip own, AnimationClip walk, AnimationClip run)
        {
            OpeningArt.EnsureFolder(Dir); string cp = Dir + "/AC_WhiteRabbit.controller", mp = Dir + "/WhiteRabbit_UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(mp); if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, mp); }
            var upper = new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, upper.Contains((AvatarMaskBodyPart)i)); EditorUtility.SetDirty(mask);

            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
            if (c == null)
            {
                c = AnimatorController.CreateAnimatorControllerAtPath(cp); c.AddParameter("Speed", AnimatorControllerParameterType.Float); c.AddParameter("Running", AnimatorControllerParameterType.Bool);
                var m = c.layers[0].stateMachine; AnimatorState I = m.AddState("Idle"), W = m.AddState("Walk"), R = m.AddState("Run"); m.defaultState = I;
                void T(AnimatorState a, AnimatorState b, params (AnimatorConditionMode k, float v, string p)[] when) { var t = a.AddTransition(b); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = 0.18f; foreach (var w in when) t.AddCondition(w.k, w.v, w.p); }
                var go = (AnimatorConditionMode.Greater, 0.1f, "Speed"); var stop = (AnimatorConditionMode.Less, 0.1f, "Speed"); var chase = (AnimatorConditionMode.If, 0f, "Running"); var calm = (AnimatorConditionMode.IfNot, 0f, "Running");
                T(I, R, go, chase); T(I, W, go, calm); T(W, I, stop); T(R, I, stop); T(W, R, chase); T(R, W, calm);
                c.AddLayer("Upper Body"); var l = c.layers; l[1].defaultWeight = 1; l[1].avatarMask = mask; l[1].stateMachine.defaultState = l[1].stateMachine.AddState("Gestures"); c.layers = l;
            }
            foreach (var s in c.layers[0].stateMachine.states) { s.state.motion = s.state.name == "Idle" ? own : s.state.name == "Walk" ? walk : run; s.state.speed = s.state.name == "Idle" ? 1 : s.state.name == "Walk" ? WalkRate : RunRate; EditorUtility.SetDirty(s.state); }
            foreach (var s in c.layers[1].stateMachine.states) { s.state.motion = own; EditorUtility.SetDirty(s.state); }
            EditorUtility.SetDirty(c); return c;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>
    /// The supplied walk ("Female Start Walking") begins with half a second of standing and never completes a cycle, so
    /// looping it freezes her legs and skates her feet. This takes its one clean step, right heel-strike to left
    /// heel-strike, adds the mirrored step, and saves a seamless loop as a new clip. The source is only read.
    /// </summary>
    public static class OpeningWalk
    {
        const string Source = "Assets/Scene 1/animation/Female Start Walking.fbx", Dir = "Assets/HollowWonder/Animations/OrphanageOpening";
        const string ClipPath = Dir + "/Alice_Walk_Loop.anim", OverridePath = Dir + "/AOC_AliceLondon_Breathing.overrideController";
        const float From = 1.0f, To = 1.6f;   // right heel down, left heel down
        const float Speed = 1.45f;            // her indoor walking pace, metres per second
        const float Scale = 0.009864598f;     // AliceVisual's scale in the scene
        const int N = 36, Repeats = 2;        // samples per step; two full cycles keep the length close to the run clip for blending

        /// <summary>Puts the loop into the existing override asset without rebuilding any scene.</summary>
        [MenuItem("Hollow Wonder/Orphanage Opening/Repair Alice Walk")]
        public static void Apply()
        {
            Assign(OpeningArt.Load<AnimatorOverrideController>(OverridePath)); AssetDatabase.SaveAssets(); Debug.Log("WALK_DONE");
        }

        public static void Assign(AnimatorOverrideController o)
        {
            AnimationClip src = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>().First(c => c.name == "Walk");
            o[src] = Make(src); EditorUtility.SetDirty(o);
        }

        static AnimationClip Make(AnimationClip src)
        {
            var go = Object.Instantiate(OpeningArt.Load<GameObject>("Assets/Scene 1/assets/Alice London/Alice.DAE")); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animator an = go.GetComponent<Animator>(); var handler = new HumanPoseHandler(an.avatar, go.transform); int M = HumanTrait.MuscleCount;
            int[] twin = Enumerable.Range(0, M).Select(i => { string n = HumanTrait.MuscleName[i]; string t = n.StartsWith("Left ") ? "Right " + n.Substring(5) : n.StartsWith("Right ") ? "Left " + n.Substring(6) : n; return System.Array.IndexOf(HumanTrait.MuscleName, t); }).ToArray();
            bool[] flip = Enumerable.Range(0, M).Select(i => twin[i] == i && HumanTrait.MuscleName[i].EndsWith("Left-Right")).ToArray();

            // Channels: muscles, then body x y z, then body rotation as pitch, yaw, roll.
            int C = M + 6; var step = new float[N + 1][];
            for (int i = 0; i <= N; i++)
            {
                src.SampleAnimation(go, Mathf.Lerp(From, To, i / (float)N)); HumanPose p = new HumanPose(); handler.GetHumanPose(ref p); step[i] = new float[C]; p.muscles.CopyTo(step[i], 0);
                Vector3 e = p.bodyRotation.eulerAngles; float A(float d) => Mathf.DeltaAngle(0, d);
                step[i][M] = p.bodyPosition.x; step[i][M + 1] = p.bodyPosition.y; step[i][M + 2] = p.bodyPosition.z; step[i][M + 3] = A(e.x); step[i][M + 4] = A(e.y); step[i][M + 5] = A(e.z);
            }
            // Walk along a straight centre line at an even pace; what is left is her natural sway and surge.
            float metres = (step[N][M + 2] - step[0][M + 2]) * an.humanScale * Scale / go.transform.localScale.x, midX = (step[0][M] + step[N][M]) / 2, midYaw = (step[0][M + 4] + step[N][M + 4]) / 2, z0 = step[0][M + 2], zd = step[N][M + 2] - z0;
            for (int i = 0; i <= N; i++) { step[i][M] -= midX; step[i][M + 4] -= midYaw; step[i][M + 2] -= z0 + zd * i / N; }
            float surge = step.Average(q => q[M + 2]); foreach (var q in step) q[M + 2] -= surge;
            float[] Mirror(float[] q) { var r = new float[C]; for (int m = 0; m < M; m++) r[m] = flip[m] ? -q[m] : q[twin[m]]; r[M] = -q[M]; r[M + 1] = q[M + 1]; r[M + 2] = q[M + 2]; r[M + 3] = q[M + 3]; r[M + 4] = -q[M + 4]; r[M + 5] = -q[M + 5]; return r; }
            // The step must end as the mirror image of how it began; share the small difference along it.
            float[] goal = Mirror(step[0]), gap = goal.Select((v, c) => v - step[N][c]).ToArray(); float worst = gap.Take(M).Max(v => Mathf.Abs(v));
            for (int i = 0; i <= N; i++) { float k = i / (float)N; for (int c = 0; c < C; c++) step[i][c] += gap[c] * k; }
            var cycle = step.Take(N).Concat(step.Take(N).Select(Mirror)).ToArray(); int L = cycle.Length;
            float[] w = { 0.06f, 0.24f, 0.40f, 0.24f, 0.06f }; // light smoothing around the whole loop, so the joins have no jolt
            cycle = Enumerable.Range(0, L).Select(i => Enumerable.Range(0, C).Select(c => Enumerable.Range(-2, 5).Sum(d => w[d + 2] * cycle[(i + d + L) % L][c])).ToArray()).ToArray();

            float stepTime = metres / Speed, length = stepTime * 2 * Repeats;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath); if (clip == null) { OpeningArt.EnsureFolder(Dir); clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, ClipPath); }
            clip.ClearCurves(); clip.frameRate = 60; int K = L * Repeats;
            void Put(string name, System.Func<int, float> f)
            {
                float dt = length / K; var keys = new Keyframe[K + 1];
                for (int i = 0; i <= K; i++) { float t = (f((i + 1) % L) - f((i + L - 1) % L)) / (2 * dt); keys[i] = new Keyframe(i * dt, f(i % L), t, t); }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), name), new AnimationCurve(keys));
            }
            for (int m = 0; m < M; m++) { int c = m; Put(CurveName(HumanTrait.MuscleName[m]), i => cycle[i][c]); }
            var rot = cycle.Select(q => Quaternion.Euler(q[M + 3], q[M + 4], q[M + 5])).ToArray();
            Put("RootQ.x", i => rot[i].x); Put("RootQ.y", i => rot[i].y); Put("RootQ.z", i => rot[i].z); Put("RootQ.w", i => rot[i].w);
            Put("RootT.x", i => cycle[i][M]); Put("RootT.y", i => cycle[i][M + 1]); Put("RootT.z", i => cycle[i][M + 2]);
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip); s.startTime = 0; s.stopTime = length; s.loopTime = true; s.loopBlend = false;
            s.loopBlendOrientation = s.loopBlendPositionXZ = s.loopBlendPositionY = true; s.keepOriginalOrientation = s.keepOriginalPositionXZ = s.keepOriginalPositionY = true; // the sway stays in the pose; the controller does the travelling
            AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip);
            Debug.Log($"WALK|step {metres:F3} m in {stepTime:F3} s|loop {length:F3} s|largest mirror gap {worst:F3}"); Object.DestroyImmediate(go); return clip;
        }

        /// <summary>Animation curves spell finger muscles differently from HumanTrait.</summary>
        static string CurveName(string n)
        {
            foreach (string side in new[] { "Left", "Right" }) foreach (string f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                    if (n.StartsWith(side + " " + f + " ")) return side + "Hand." + f + "." + n.Substring(side.Length + f.Length + 2);
            return n;
        }
    }
}

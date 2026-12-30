using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>Renders the saved scene from fixed viewpoints without saving anything back.</summary>
    public static class OpeningShots
    {
        public static Texture2D Shoot(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            RenderTexture old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; rt.Release();
            return t;
        }

        static readonly (string n, Vector3 p, Vector3 at)[] Views =
        {
            ("a1_common_from_door", new Vector3(1.3f, 1.7f, 6.6f), new Vector3(4.6f, 2.5f, 14f)),
            ("a2_common_to_entrance", new Vector3(6.2f, 1.7f, 10.0f), new Vector3(0.3f, 2.3f, 5.6f)),
            ("a3_common_south", new Vector3(5.6f, 1.7f, 10.6f), new Vector3(2.2f, 2.3f, 0f)),
            ("a4_central_hall", new Vector3(8.7f, 1.7f, 0.8f), new Vector3(8.7f, 1.5f, 11f)),
            ("a5_office", new Vector3(8.3f, 1.7f, 12.0f), new Vector3(11.6f, 1.2f, 14.6f)),
            ("a6_upper_hallway", new Vector3(13.7f, 1.7f, 14.2f), new Vector3(20.5f, 1.4f, 13.0f)),
            ("a7_dormitory", new Vector3(15.6f, 1.7f, 6.4f), new Vector3(18.6f, 1.6f, 11.6f)),
            ("a8_side_room", new Vector3(10.8f, 1.7f, 5.1f), new Vector3(13.6f, 1.3f, 0f)),
            ("a9_playroom", new Vector3(16.4f, 1.7f, 5.0f), new Vector3(19.6f, 1.3f, 1.2f)),
            ("b1_stairs_from_hall", new Vector3(21.3f, 1.7f, 14.2f), new Vector3(23.4f, 2.4f, 5f)),
            ("b2_stairs_landing", new Vector3(24.9f, 4.4f, 1.0f), new Vector3(21.8f, 3.6f, 8f)),
            ("b3_stairs_from_top", new Vector3(24.6f, 7.1f, 13.4f), new Vector3(23.6f, 4.2f, 3f)),
            ("b4_under_stairs", new Vector3(24.9f, 1.6f, 9.6f), new Vector3(21.6f, 1.2f, 1.5f)),
            ("c1_alice_room", new Vector3(5.9f, 7.1f, 7.2f), new Vector3(1.0f, 6.7f, 14f)),
            ("c2_alice_nook", new Vector3(4.6f, 7.1f, 11.5f), new Vector3(1.2f, 6.6f, 3.8f)),
            ("c3_hall_west", new Vector3(8.1f, 7.1f, 12.6f), new Vector3(7.6f, 6.6f, 2.4f)),
            ("c4_hall_east", new Vector3(8.2f, 7.1f, 13.6f), new Vector3(20.5f, 6.8f, 13.4f)),
            ("c5_quarters_SE", new Vector3(15.3f, 7.1f, 6.7f), new Vector3(18.6f, 6.6f, 0f)),
            ("c6_quarters_NW", new Vector3(13.9f, 7.1f, 10.9f), new Vector3(10.6f, 6.1f, 8.0f)),
            ("c7_southwest", new Vector3(8.9f, 7.1f, 1.7f), new Vector3(2.4f, 6.5f, 1f)),
            ("d1_alice_bed", new Vector3(2.6f, 7.1f, 10.2f), new Vector3(4.6f, 6.0f, 14.6f)),
            ("d2_common_fireplace", new Vector3(5.6f, 1.7f, 9.2f), new Vector3(2.6f, 1.6f, 14.6f)),
            ("d3_office_desk", new Vector3(11.0f, 1.7f, 13.6f), new Vector3(11.8f, 1.0f, 8.2f)),
            ("d4_dormitory_beds", new Vector3(15.7f, 1.7f, 11.0f), new Vector3(19.6f, 0.7f, 7.4f)),
            ("d5_quarters_SW", new Vector3(14.0f, 7.1f, 1.4f), new Vector3(10.8f, 6.0f, 4.6f)),
            ("d6_quarters_NE", new Vector3(15.4f, 7.1f, 11.0f), new Vector3(19.0f, 6.1f, 8.4f)),
            ("d7_side_room_back", new Vector3(14.2f, 1.7f, 0.9f), new Vector3(11.2f, 1.0f, 5.0f)),
            ("d8_playroom_back", new Vector3(19.9f, 1.7f, 1.6f), new Vector3(16.4f, 1.0f, 4.9f)),
        };

        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable("HW_OUT");
            EditorSceneManager.OpenScene(OpeningBuilder.ScenePath, OpenSceneMode.Single);
            Camera main = Camera.main;
            var c = new GameObject("shot").AddComponent<Camera>(); c.CopyFrom(main); c.fieldOfView = 68;
            foreach (var v in Views)
            {
                c.transform.position = v.p; c.transform.LookAt(v.at);
                File.WriteAllBytes(Path.Combine(dir, v.n + ".png"), Shoot(c, 960, 600).EncodeToPNG());
            }
            Cost(c, "");
            // Straight-down plans, cut just under each ceiling, evenly lit so walls and openings read clearly.
            c.CopyFrom(main); c.orthographic = true; c.orthographicSize = 8.4f; c.backgroundColor = new Color(0.55f, 0.18f, 0.12f); c.nearClipPlane = 0.02f; c.farClipPlane = 2.9f;
            RenderSettings.fog = false; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.white * 1.15f;
            foreach (var (n, y) in new[] { ("plan_ground", 2.4f), ("plan_upper", OpeningBuilder.Upper + 2.4f), ("plan_stairwell", OpeningBuilder.Upper + 2.4f) })
            {
                c.farClipPlane = n == "plan_stairwell" ? 8.5f : 2.9f; // the stairwell view looks right down to the ground floor
                c.transform.SetPositionAndRotation(new Vector3(12.9f, y, 7.4f), Quaternion.Euler(90, 0, 0));
                File.WriteAllBytes(Path.Combine(dir, n + ".png"), Shoot(c, 1792, 1080).EncodeToPNG());
            }
            Debug.Log("SHOTS_DONE");
        }

        /// <summary>Time for complete 1920x1080 frames, read back so the graphics card has really finished.</summary>
        static void Cost(Camera c, string label)
        {
            foreach (string n in new[] { "a2_common_to_entrance", "c1_alice_room", "c4_hall_east", "b2_stairs_landing" })
            {
                var v = Array.Find(Views, q => q.n == n); c.transform.position = v.p; c.transform.LookAt(v.at);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 }; c.targetTexture = rt; var one = new Texture2D(1, 1); RenderTexture.active = rt;
                for (int i = 0; i < 5; i++) c.Render(); one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) { c.Render(); RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); }
                Debug.Log("SHOT_TIME|" + label + n + "|" + (w.Elapsed.TotalMilliseconds / 40).ToString("F1") + " ms per frame"); c.targetTexture = null; RenderTexture.active = null; rt.Release();
            }
        }

        /// <summary>Shows which kind of light costs what.</summary>
        public static void CostBreakdown()
        {
            EditorSceneManager.OpenScene(OpeningBuilder.ScenePath, OpenSceneMode.Single); var c = new GameObject("shot").AddComponent<Camera>(); c.CopyFrom(Camera.main); c.fieldOfView = 68;
            Light[] all = UnityEngine.Object.FindObjectsOfType<Light>(); Cost(c, "all|");
            foreach (Light l in all) if (l.shadows == LightShadows.None) l.enabled = false; Cost(c, "no fills|");
            foreach (Light l in all) { l.enabled = true; l.shadows = LightShadows.None; } Cost(c, "no shadows|");
            foreach (Light l in all) l.enabled = false; Cost(c, "no lights|");
        }

        public static void BuildAndShoot() { OpeningBuilder.Build(); Run(); }
    }
}

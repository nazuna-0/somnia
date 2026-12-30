using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>Read-only checks on the saved scene: scripts, materials, support, overlaps and walkability.</summary>
    public static class OpeningValidator
    {
        static int fails;
        static void Check(bool ok, string s) { if (!ok) fails++; Debug.Log((ok ? "VAL_PASS|" : "VAL_FAIL|") + s); }

        public static void Run()
        {
            fails = 0;
            var scene = EditorSceneManager.OpenScene(OpeningBuilder.ScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            Check(all.All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "no missing scripts in " + all.Count + " objects");
            var bad = all.SelectMany(t => t.GetComponents<Renderer>()).Where(r => r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => OpeningArt.IsBroken(m) || m.shader.name == "Hidden/InternalErrorShader")).Select(r => r.name).Distinct().ToList();
            Check(bad.Count == 0, "no missing or broken materials " + string.Join(",", bad));
            var plain = all.SelectMany(t => t.GetComponents<Renderer>()).Where(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("Default-"))).Select(r => r.transform.parent.name + "/" + r.name).Distinct().ToList();
            Check(plain.Count == 0, "no default grey materials " + string.Join(",", plain));
            Check(all.SelectMany(t => t.GetComponents<MeshFilter>()).All(m => m.sharedMesh != null), "no missing meshes");
            Check(all.Count(t => t.GetComponent<AudioListener>()) == 1 && all.Count(t => t.GetComponent<Camera>()) == 1, "one camera, one listener");
            Check(all.All(t => !t.GetComponent<InteractiveDoorManager>()), "nothing else reads E");

            if (OpeningBuilder.rooms != null) foreach (var pair in OpeningBuilder.rooms) Furniture(pair.Key, pair.Value); else Note("room outlines not loaded, furniture placement not checked");

            // Flood fill of each floor with Alice's own capsule; doors that open count as open.
            Transform player = GameObject.FindWithTag("Player").transform; Physics.SyncTransforms(); const float s = 0.1f;
            Vector2Int At(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / s), Mathf.RoundToInt(p.z / s));
            foreach (var (floor, start, list) in new[] {
                (0f, new Vector3(3.5f, 0, 6f), new[] { ("common room N", 6.2f, 13.6f), ("common room S", 5.5f, 1f), ("front door", 1.5f, 7.8f), ("central hallway", 8.6f, 10f), ("side branch", 12f, 6.9f), ("rear door", 8.8f, 0.7f), ("office", 9f, 13.5f), ("office leg", 11.7f, 10f), ("upper hallway", 18f, 13.3f), ("dormitory", 18f, 8f), ("side room", 12.5f, 2.5f), ("playroom", 18f, 2.5f), ("stair hall", 23f, 12f), ("under stairs", 23f, 2f), ("foot of stairs", 21.9f, 10f) }),
                (OpeningBuilder.Upper, player.position, new[] { ("Alice's room N", 3f, 13f), ("Alice's nook", 1.5f, 4.8f), ("alcove", 5f, 4.9f), ("hallway W", 8f, 6f), ("hallway N", 15f, 13.4f), ("south-west room", 3f, 1.6f), ("quarters NW", 12f, 9.5f), ("quarters NE", 17.6f, 9.5f), ("quarters SW", 12f, 3.5f), ("quarters SE", 17.6f, 3.5f), ("top of stairs", 24.6f, 9.6f) }) })
            {
                bool Free(Vector2Int c) { Vector3 p = new Vector3(c.x * s, floor, c.y * s); if (!Physics.Raycast(p + Vector3.up, Vector3.down, 1.1f)) return false; return Physics.OverlapCapsule(p + Vector3.up * 0.42f, p + Vector3.up * 1.36f, 0.29f, ~0, QueryTriggerInteraction.Ignore).All(k => k.transform.IsChildOf(player) || k.GetComponentInParent<InteractiveDoor>()); }
                var seen = new HashSet<Vector2Int>(); var q = new Queue<Vector2Int>(); q.Enqueue(At(start)); seen.Add(At(start)); Check(Free(At(start)), "start position is clear");
                while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) if (!seen.Contains(c + d) && Free(c + d)) { seen.Add(c + d); q.Enqueue(c + d); } }
                Note((floor > 1 ? "upper" : "ground") + " floor walkable " + (seen.Count * s * s).ToString("F1") + " m2");
                foreach (var (n, x, z) in list) Check(seen.Any(c => new Vector2(c.x * s - x, c.y * s - z).magnitude < 0.3f), "Alice can walk to: " + n);
                Check(seen.All(c => c.x * s > 0 && c.x * s < 25.8f && c.y * s > 0 && c.y * s < 14.8f), "no way out of the building");
            }
            Check(Object.FindObjectsOfType<InteractiveDoor>().Length == OpeningBuilder.Doors.Count(d => !d.Locked), "every unlocked door on the plans opens");
            Debug.Log("VAL_RESULT|" + (fails == 0 ? "PASS" : "FAIL") + "|" + fails);
        }
        /// <summary>Every piece stands on something, stays inside its room, clears its neighbours and leaves the doors free to swing.</summary>
        static void Furniture(string name, OpeningRoom room)
        {
            Physics.SyncTransforms(); Transform root = GameObject.Find(room.Name).transform.parent; var P = room.Flat ?? room.P;
            string[] fixedParts = { "Shell", "Door_", "Back_", "Window", "Stairs_", "Spandrel", "CeilingRose", "Interact_", "FrontDoor", "Chandelier", "Fireplace", "LampWall" };
            var props = root.Cast<Transform>().Where(t => !fixedParts.Any(t.name.StartsWith) && !t.GetComponent<InteractiveDoor>() && t.GetComponentInChildren<Renderer>()).ToList();
            var bounds = props.ToDictionary(t => t, t => OpeningArt.BoundsOf(t.gameObject)); float landing = name == "Stairs" ? OpeningBuilder.Upper / 2 : -9;
            bool Inside(float x, float z) { bool c = false; for (int i = 0, j = P.Length - 1; i < P.Length; j = i++) if ((P[i].y > z) != (P[j].y > z) && x < (P[j].x - P[i].x) * (z - P[i].y) / (P[j].y - P[i].y) + P[i].x) c = !c; return c; }
            float ToWall(Bounds b) { float best = 9; for (int i = 0; i < P.Length; i++) { Vector2 p = P[i], q = P[(i + 1) % P.Length]; if (p.x == q.x && b.max.z > Mathf.Min(p.y, q.y) && b.min.z < Mathf.Max(p.y, q.y)) best = Mathf.Min(best, Mathf.Min(Mathf.Abs(b.min.x - p.x), Mathf.Abs(b.max.x - p.x))); if (p.y == q.y && b.max.x > Mathf.Min(p.x, q.x) && b.min.x < Mathf.Max(p.x, q.x)) best = Mathf.Min(best, Mathf.Min(Mathf.Abs(b.min.z - p.y), Mathf.Abs(b.max.z - p.y))); } return best; }
            foreach (Transform t in props)
            {
                Bounds b = bounds[t]; string id = name + "/" + t.name + " at " + b.center.ToString("F2");
                foreach (var (x, z) in new[] { (b.min.x, b.min.z), (b.max.x, b.min.z), (b.min.x, b.max.z), (b.max.x, b.max.z) }) if (!Inside(x, z)) { Check(false, id + " pokes through a wall"); break; }
                float y = b.min.y; if (new[] { room.Y0, name == "Stairs" ? OpeningBuilder.Upper : room.Y0, landing }.Any(f => Mathf.Abs(y - f) < 0.035f)) continue;
                bool on = props.Any(o => o != t && bounds[o].min.x < b.center.x && bounds[o].max.x > b.center.x && bounds[o].min.z < b.center.z && bounds[o].max.z > b.center.z && bounds[o].min.y < y - 0.01f && bounds[o].max.y > y - 0.03f) || name == "CommonRoom" && b.center.z > 14.2f;
                if (!on && ToWall(b) > 0.06f) Check(false, id + " floats, underside " + y.ToString("F2"));
            }
            var cols = props.SelectMany(t => t.GetComponents<BoxCollider>()).ToList();
            for (int i = 0; i < cols.Count; i++) for (int j = i + 1; j < cols.Count; j++)
                    if (Physics.ComputePenetration(cols[i], cols[i].transform.position, cols[i].transform.rotation, cols[j], cols[j].transform.position, cols[j].transform.rotation, out _, out float d) && d > 0.02f)
                        Check(false, name + ": " + cols[i].name + " overlaps " + cols[j].name + " by " + d.ToString("F2") + " m near " + cols[i].bounds.center.ToString("F1"));
            foreach (var door in OpeningBuilder.Doors.Where(q => q.A == name || q.B == name))
                for (int a = 0; a <= 96; a += 12) for (float s = 0.2f; s <= 1.02f; s += 0.2f)
                    {
                        Vector3 h = door.At - door.Latch * 0.508f, p = h + (door.Latch * Mathf.Cos(a * Mathf.Deg2Rad) + door.Opens * Mathf.Sin(a * Mathf.Deg2Rad)) * s + Vector3.up * 0.5f; var hit = cols.FirstOrDefault(c => (c.ClosestPoint(p) - p).magnitude < 0.04f);
                        if (hit) { Check(false, door.Name + " would hit " + hit.name + " in " + name); a = 999; break; }
                    }
            Note(name + ": " + props.Count + " pieces checked");
        }
        static void Note(string s) => Debug.Log("VAL_NOTE|" + s);
        public static void BuildShootValidate() { OpeningShots.BuildAndShoot(); Run(); }
    }
}

using System.Collections;
using System.Linq;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    /// <summary>Walks Alice through every door of both floors and over the stairs with real key presses.</summary>
    public static partial class OpeningPlayTest
    {
        static Vector3 V(float x, float z) => new Vector3(x, P.position.y, z);
        static IEnumerator Go(float x, float z, bool run = false) => WalkTo(V(x, z), run, 20);
        static bool Near(float x, float z, float y) => Mathf.Abs(P.position.x - x) < 0.3f && Mathf.Abs(P.position.z - z) < 0.3f && Mathf.Abs(P.position.y - y) < 0.12f;

        /// <summary>Opens the named door from whichever side she is on, if it is shut, and walks through.</summary>
        static IEnumerator Through(string name)
        {
            var d = OpeningBuilder.Doors.First(q => q.Name == "Door_" + name); var door = Object.FindObjectsOfType<InteractiveDoor>().First(q => q.doorName == d.Name);
            Vector3 n = d.Opens * Mathf.Sign(Vector3.Dot(P.position - d.At, d.Opens)), l = d.Latch, c = d.At;
            if (!door.IsOpen)
            {
                yield return WalkTo(c + n * 1.04f + l * 0.3f); Check(ui.PromptVisible && pi.Current.gameObject == door.gameObject, "prompt at " + name);
                yield return Tap(); yield return Wait(1.7f); Check(door.OpenAmount > 0.99f, "E opens " + name);
            }
            if ((P.position - c).magnitude > 2.5f) { Check(false, "never reached " + name); yield break; }
            yield return WalkTo(c + n * 1.04f + l * 0.12f); yield return WalkTo(c - n * 1.1f + l * 0.12f);
            Check(Vector3.Dot(P.position - c, n) < -0.8f && Mathf.Abs(P.position.y - d.Y) < 0.12f, "walks through " + name);
        }

        static IEnumerator UpperTour()
        {
            const float U = OpeningBuilder.Upper; yield return Wait(0.4f); Check(Mathf.Abs(P.position.y - U) < 0.1f, "starts on the second storey"); yield return Snap("u1_start");
            yield return Go(1.6f, 7.4f); yield return Go(1.4f, 5.6f); yield return Through("AliceBedroom"); yield return Go(5.4f, 4.95f); yield return Go(8.0f, 4.2f); yield return Look(0); yield return Wait(0.3f); yield return Snap("u2_hall");
            yield return Through("SouthWestRoom"); yield return Go(7.8f, 0.5f); yield return Go(3.5f, 0.9f); yield return Go(7.8f, 0.5f); // round the open leaf yield return Through("SouthWestRoom");
            yield return Go(8.1f, 4.0f); yield return Through("QuartersSW_West"); yield return Go(12.4f, 3.4f); yield return Through("QuartersSE_West"); yield return Go(17.6f, 3.4f); yield return Go(16.2f, 3.4f); yield return Through("QuartersSE_West"); yield return Go(11.4f, 4.1f); yield return Through("QuartersSW_West");
            yield return Go(8.0f, 9.9f); yield return Through("QuartersNW_West"); yield return Go(12.4f, 9.4f); yield return Through("QuartersNE_West"); yield return Go(17.6f, 10.0f); yield return Through("QuartersNE_North");
            yield return Go(12.4f, 13.4f); yield return Through("QuartersNW_North"); yield return Go(12.1f, 9.6f); yield return Go(12.1f, 10.4f); yield return Through("QuartersNW_North");
            // Stairs: down at a walk, up at a run, down at a run.
            yield return Go(22f, 13.4f, true); yield return Go(24.7f, 10.2f); yield return Look(180); yield return Wait(0.3f); yield return Snap("u3_top_of_stairs");
            foreach (bool run in new[] { false, true })
            {
                yield return Go(24.7f, 2.6f, run); Check(Near(24.7f, 2.6f, U / 2), "reaches the landing, " + P.position.ToString("F2")); if (!run) { yield return Look(270); yield return Wait(0.3f); yield return Snap("u4_landing"); }
                yield return Go(21.9f, 2.2f, run); yield return Go(21.9f, 10.4f, run); Check(Near(21.9f, 10.4f, 0), "reaches the ground floor, " + P.position.ToString("F2")); if (!run) { yield return Look(160); yield return Wait(0.3f); yield return Snap("u5_foot_of_stairs"); }
                if (run) break;
                yield return Go(21.9f, 2.4f, true); Check(Near(21.9f, 2.4f, U / 2), "runs back up to the landing"); yield return Go(24.7f, 2.4f, true); yield return Go(24.7f, 10.4f, true); Check(Near(24.7f, 10.4f, U), "and to the second storey, " + P.position.ToString("F2"));
            }
        }

        static IEnumerator GroundTour()
        {
            Warp(new Vector3(22f, 0.02f, 13.3f), -90); yield return Wait(0.4f); yield return Go(16.5f, 13.3f); yield return Look(-90); yield return Wait(0.3f); yield return Snap("g1_upper_hallway");
            yield return Through("Office_UpperHallway"); yield return Go(9.2f, 13.1f); yield return Through("Office_CentralHallway"); yield return Go(8.6f, 9.4f); yield return Look(180); yield return Wait(0.3f); yield return Snap("g2_central_hall");
            yield return Through("CommonRoom_North"); yield return Go(5.0f, 10.4f); yield return Look(215); yield return Wait(0.3f); yield return Snap("g3_common_room"); yield return Go(1.7f, 7.8f);
            var exit = Object.FindObjectOfType<SceneExitInteractable>(); Check(pi.Current == exit && ui.PromptVisible, "prompt at the front door"); yield return Tap(); yield return Wait(2f); Check(ui.IsReady && ui.CurrentLine == exit.notReadyLines[0], "front door answers as before: " + ui.CurrentLine); yield return Tap(); yield return Wait(0.8f); Check(!pi.Busy && pc.enabled, "control returned");
            yield return Look(20); yield return Wait(0.3f); yield return Snap("g4_common_from_door");
            yield return Go(5.2f, 2.2f); yield return Through("CommonRoom_South"); yield return Go(8.8f, 1.0f); Check(!ui.PromptVisible, "rear door stays shut"); yield return Go(8.7f, 3.5f); yield return Through("SideRoom_CentralHallway"); yield return Go(12.9f, 3.1f); yield return Through("Playroom_SideRoom"); yield return Go(18f, 2.8f);
            yield return Through("Playroom_UnderStairs"); yield return Go(24.6f, 2.6f); Check(P.position.y < 0.1f, "passes under the landing"); yield return Go(24.6f, 10.6f); yield return Go(22f, 13.3f);
            yield return Go(14.05f, 13.3f, true); yield return Go(14.0f, 9.6f); yield return Through("Dormitory"); yield return Go(18f, 8.4f); yield return Go(16.6f, 9.0f); yield return Through("Dormitory"); yield return Go(14.0f, 7.4f); yield return Through("SideRoom_UpperHallway"); yield return Go(12.6f, 2.2f); Check(Near(12.6f, 2.2f, 0), "full circle of the ground floor");
        }
    }
}

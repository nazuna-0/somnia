using System.Collections;
using System.IO;
using UnityEngine;

namespace HollowWonder.OrphanageOpening
{
    public static partial class OpeningPlayTest
    {
        const string TeddyLine = "I wonder if anyone has missed you as much as I have.";
        static PlayerInteractor pi; static DialogueUI ui;

        static partial void OtherSuite(string s, ref IEnumerator r)
        {
            pi = pc.GetComponent<PlayerInteractor>(); ui = pi.ui;
            if (s == "interact") r = Interaction();
            if (s == "upper") r = UpperTour();
            if (s == "ground") r = GroundTour();
        }

        /// <summary>The player's own view, including the interface.</summary>
        static IEnumerator Snap(string name)
        {
            Canvas c = ui.GetComponent<Canvas>(); var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.12f;
            yield return null; yield return null; Canvas.ForceUpdateCanvases(); cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = null;
            cam.targetTexture = null; c.renderMode = RenderMode.ScreenSpaceOverlay; rt.Release(); Save(t, name);
        }
        static IEnumerator Tap() { OrphanagePlayProbe.KeyE = true; yield return null; yield return null; yield return null; OrphanagePlayProbe.KeyE = false; yield return null; }
        static float AngleTo(Vector3 p) { Vector3 d = p - P.position; d.y = 0; return Vector3.Angle(P.forward, d); }

        static IEnumerator Interaction()
        {
            var teddy = Object.FindObjectOfType<DialogueInteractable>();
            yield return Wait(0.5f); yield return Snap("i1_start");
            Check(!ui.PromptVisible, "no prompt at the starting point, teddy " + Vector3.Distance(P.position, teddy.FocusPoint).ToString("F1") + " m away");
            yield return Tap(); yield return Wait(0.5f); Check(!ui.IsOpen && !pi.Busy, "E does nothing out of range");

            yield return WalkTo(V(5.38f, 12.6f)); yield return WalkTo(V(5.38f, 13.35f));
            Check(ui.PromptVisible && pi.Current == teddy, "prompt appears beside the teddy");
            yield return Look(-50); yield return Wait(0.4f); yield return Snap("i2_prompt");

            // Jumping: E must wait until she lands.
            Keys(space: true); yield return Wait(0.2f); Keys(); yield return Tap(); Check(!pi.Busy && !pc.IsGrounded, "E ignored in mid-air"); yield return Wait(1.0f);

            // Turn her away, then hold E and lean on every other control.
            yield return Look(60); Keys(w: true); yield return Wait(0.22f); Keys(); yield return Wait(0.3f);
            Note("facing " + AngleTo(teddy.FocusPoint).ToString("F0") + " deg away from the teddy before E");
            Keys(e: true); float t0 = Time.time, angleAtPanel = -1, openedAt = -1; Vector3 pos = P.position, camPos = Vector3.zero; Quaternion camRot = Quaternion.identity; bool locked = true, camStill = true, opened = false; float lastYaw = P.eulerAngles.y, maxTurn = 0;
            yield return null; yield return null;
            while (Time.time - t0 < 3f)
            {
                if (Time.time - t0 > 0.1f && camRot == Quaternion.identity) { camRot = cam.transform.rotation; camPos = cam.transform.position; pos = P.position; }
                if (Time.time - t0 > 0.1f) { Keys(w: true, shift: true, e: true); OrphanagePlayProbe.PendingMouseDelta = new Vector2(25, 10); OrphanagePlayProbe.PendingScroll = 120; }
                yield return null;
                maxTurn = Mathf.Max(maxTurn, Mathf.Abs(Mathf.DeltaAngle(lastYaw, P.eulerAngles.y)) / Time.deltaTime); lastYaw = P.eulerAngles.y;
                if (Time.time - t0 > 0.15f) { locked &= (P.position - pos).magnitude < 0.01f; camStill &= Quaternion.Angle(camRot, cam.transform.rotation) < 0.01f && (camPos - cam.transform.position).magnitude < 0.001f; }
                if (!opened && ui.IsOpen) { opened = true; openedAt = Time.time - t0; angleAtPanel = AngleTo(teddy.FocusPoint); }
            }
            Check(opened && angleAtPanel < 3, $"she faces the teddy before the panel opens: {angleAtPanel:F1} deg off, {openedAt:F2} s after E, fastest turn {maxTurn:F0} deg/s");
            Check(locked, "movement locked during the dialogue"); Check(camStill, "camera locked during the dialogue");
            Check(ui.IsReady && ui.CurrentLine == TeddyLine, "exact line shown: " + ui.CurrentLine);
            Check(an.GetFloat("Speed") < 0.01f, "idle while speaking");
            Check(ui.IsOpen, "holding E does not close it");
            Keys(); yield return Wait(0.4f); Check(ui.IsReady, "releasing E does not close it"); yield return Snap("i3_dialogue");
            Check(!ui.PromptVisible, "prompt hidden during dialogue");
            Keys(space: true); yield return Wait(0.2f); Keys(); yield return null; Check(ui.IsOpen && pc.transform.position.y < OpeningBuilder.Upper + 0.1f, "Space neither jumps nor closes");

            Quaternion before = cam.transform.rotation; Vector3 cb = cam.transform.position; Keys(e: true); yield return Wait(0.15f);
            Check(!pi.Busy && pc.enabled && tpc.enabled, "second E closes and hands control back");
            Check(Quaternion.Angle(before, cam.transform.rotation) < 0.5f && (cb - cam.transform.position).magnitude < 0.05f, "camera resumes without a jump");
            yield return Wait(1.5f); Check(!ui.IsOpen && !pi.Busy, "still holding E does not reopen it");
            Keys(); yield return Wait(0.2f);
            float y0 = cam.transform.eulerAngles.y; OrphanagePlayProbe.PendingMouseDelta = new Vector2(200, 0); yield return Wait(0.1f); Check(Mathf.Abs(Mathf.DeltaAngle(y0, cam.transform.eulerAngles.y)) > 25, "camera works again");
            yield return Look(180); pos = P.position; Keys(w: true); yield return Wait(0.6f); Check((P.position - pos).magnitude > 0.4f, "movement works again");

            // Interrupt a walk with E, then look for a phantom step afterwards.
            yield return WalkTo(V(5.38f, 12.8f)); yield return Look(0); Keys(w: true); yield return Wait(0.35f); Keys(w: true, e: true); yield return null; yield return null; Keys(); yield return Wait(2.2f);
            Check(ui.IsReady, "opens again when asked, also from a walk"); yield return Tap(); float blip = 0; for (int i = 0; i < 40; i++) { yield return null; blip = Mathf.Max(blip, an.GetFloat("Speed")); }
            Check(blip < 0.05f, "no phantom step after closing, Speed peak " + blip.ToString("F2")); yield return Wait(0.6f);
            for (int i = 0; i < 6; i++) { yield return Tap(); yield return Wait(0.05f); }
            yield return Wait(1.5f); Check(ui.IsOpen, "mashing E while it opens does not skip the line"); yield return Tap(); yield return Wait(0.8f); Check(!ui.IsOpen, "closed");
        }

    }
}

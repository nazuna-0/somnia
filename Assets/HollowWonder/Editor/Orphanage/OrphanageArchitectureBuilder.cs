using System.Collections.Generic;
using UnityEngine;
using static HollowWonder.OrphanageEditor.OrphanageLayout;

namespace HollowWonder.OrphanageEditor
{
    public enum WallAxis { X, Z }

    public struct WallOpening
    {
        public float min, max, yMin, yMax;

        public WallOpening(float min, float max, float yMin, float yMax)
        {
            this.min = min; this.max = max; this.yMin = yMin; this.yMax = yMax;
        }

        /// <summary>Opening centred along the wall (u coordinate), with width.</summary>
        public static WallOpening Centered(float centerU, float width, float yMin, float yMax)
        {
            return new WallOpening(centerU - width * 0.5f, centerU + width * 0.5f, yMin, yMax);
        }
    }

    public class FaceDressing
    {
        public string name;
        public WallAxis axis;
        public float center, thickness;
        public int side;
        public float uStart, uEnd;
        public WallOpening[] openings;

        public FaceDressing(string name, WallAxis axis, float center, float thickness, int side,
            float uStart, float uEnd, params WallOpening[] openings)
        {
            this.name = name; this.axis = axis; this.center = center; this.thickness = thickness;
            this.side = side; this.uStart = uStart; this.uEnd = uEnd; this.openings = openings ?? new WallOpening[0];
        }
    }

    /// <summary>
    /// Builds the structural shell, wall linings, casings, doors and windows of Scene 1.
    /// Staircase and room-specific dressing live in the partial file OrphanageArchitectureBuilder.Stairs.cs.
    /// </summary>
    public partial class OrphanageArchitectureBuilder
    {
        readonly OrphanageMaterials mats;
        Transform architecture, shell, mainHall, staircase, groundRooms, groundCorridor, upperRooms, upperCorridor, doorsRoot, windowsRoot;

        const float JambWidth = 0.045f;
        const float HeadLiner = 0.05f;
        const float DoorThickness = 0.05f;
        const float Eps = 0.0005f;

        OrphanageArchitectureBuilder(OrphanageMaterials materials) { mats = materials; }

        public static Transform Build(OrphanageMaterials materials)
        {
            var b = new OrphanageArchitectureBuilder(materials);
            b.architecture = new GameObject("Architecture").transform;
            b.shell = Group(b.architecture, "Shell");
            b.mainHall = Group(b.architecture, "MainHall");
            b.staircase = Group(b.architecture, "Staircase");
            b.groundRooms = Group(b.architecture, "GroundRooms");
            b.groundCorridor = Group(b.architecture, "GroundCorridor");
            b.upperRooms = Group(b.architecture, "UpperRooms");
            b.upperCorridor = Group(b.architecture, "UpperLandingAndCorridor");
            b.doorsRoot = Group(b.architecture, "Doors");
            b.windowsRoot = Group(b.architecture, "Windows");

            b.BuildStructuralWalls();
            b.BuildFloorsAndCeilings();
            b.BuildStaircase();
            b.DressMainHall();
            b.BuildMainEntrance();
            b.BuildGroundWing();
            b.BuildUpperWing();
            b.BuildWindows();
            return b.architecture;
        }

        internal static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        // ---- Elevation helpers ------------------------------------------------

        static void AddBreak(List<float> breaks, float value, float lo, float hi)
        {
            if (value > lo + Eps && value < hi - Eps) breaks.Add(value);
        }

        static List<float> CollectBreaks(float uStart, float uEnd, WallOpening[] openings)
        {
            var breaks = new List<float> { uStart, uEnd };
            if (openings != null)
            {
                foreach (WallOpening op in openings)
                {
                    AddBreak(breaks, op.min, uStart, uEnd);
                    AddBreak(breaks, op.max, uStart, uEnd);
                }
            }
            breaks.Sort();
            for (int i = breaks.Count - 1; i > 0; i--)
                if (Mathf.Abs(breaks[i] - breaks[i - 1]) < Eps) breaks.RemoveAt(i);
            return breaks;
        }

        static List<Vector2> FreeSpans(float yLo, float yHi, List<Vector2> blocked)
        {
            var result = new List<Vector2>();
            if (yHi - yLo <= Eps) return result;
            blocked.Sort((a, b) => a.x.CompareTo(b.x));
            float cursor = yLo;
            foreach (Vector2 interval in blocked)
            {
                float a = Mathf.Clamp(interval.x, yLo, yHi);
                float b = Mathf.Clamp(interval.y, yLo, yHi);
                if (b <= cursor + Eps) continue;
                if (a > cursor + Eps) result.Add(new Vector2(cursor, Mathf.Min(a, yHi)));
                cursor = Mathf.Max(cursor, b);
                if (cursor >= yHi - Eps) break;
            }
            if (cursor < yHi - Eps) result.Add(new Vector2(cursor, yHi));
            return result;
        }

        static List<Vector2> BlockedIntervals(float cellMidU, float yLo, float yHi, WallOpening[] openings)
        {
            var blocked = new List<Vector2>();
            if (openings == null) return blocked;
            foreach (WallOpening op in openings)
            {
                if (cellMidU <= op.min + Eps || cellMidU >= op.max - Eps) continue;
                float a = Mathf.Max(yLo, op.yMin);
                float b = Mathf.Min(yHi, op.yMax);
                if (b > a + Eps) blocked.Add(new Vector2(a, b));
            }
            return blocked;
        }

        /// <summary>Builds a structural wall from boxes around real openings. Every piece has a collider.</summary>
        GameObject BuildWall(Transform parent, string name, WallAxis axis, float centerCoord, float thickness,
            float uStart, float uEnd, float yBottom, float yTop, WallOpening[] openings, Material mat, bool collider = true)
        {
            List<float> breaks = CollectBreaks(uStart, uEnd, openings);
            int part = 0;
            for (int i = 0; i < breaks.Count - 1; i++)
            {
                float ua = breaks[i], ub = breaks[i + 1];
                if (ub - ua <= Eps) continue;
                float mid = (ua + ub) * 0.5f;
                List<Vector2> spans = FreeSpans(yBottom, yTop, BlockedIntervals(mid, yBottom, yTop, openings));
                foreach (Vector2 span in spans)
                {
                    if (span.y - span.x <= Eps) continue;
                    part++;
                    string partName = name + "_" + part.ToString("00");
                    Vector3 center = new Vector3((ua + ub) * 0.5f, (span.x + span.y) * 0.5f,
                        axis == WallAxis.X ? centerCoord : 0f);
                    if (axis == WallAxis.X)
                        OrphanageGeometry.WorldBox(parent, partName, new Vector3((ua + ub) * 0.5f, (span.x + span.y) * 0.5f, centerCoord),
                            new Vector3(ub - ua, span.y - span.x, thickness), mat, collider);
                    else
                        OrphanageGeometry.WorldBox(parent, partName, new Vector3(centerCoord, (span.x + span.y) * 0.5f, (ua + ub) * 0.5f),
                            new Vector3(thickness, span.y - span.x, ub - ua), mat, collider);
                }
            }
            return null;
        }

        /// <summary>Builds one thin layer laid on a wall face with openings cut out.</summary>
        GameObject FaceLayer(Transform parent, string name, WallAxis axis, float centerCoord, float thickness, int side,
            float uStart, float uEnd, float yA, float yB, float offset, float depth, Material mat, WallOpening[] openings)
        {
            if (uEnd - uStart <= Eps || yB - yA <= Eps) return null;
            List<float> breaks = CollectBreaks(uStart, uEnd, openings);
            int part = 0;
            GameObject first = null;
            for (int i = 0; i < breaks.Count - 1; i++)
            {
                float ua = breaks[i], ub = breaks[i + 1];
                if (ub - ua <= Eps) continue;
                float mid = (ua + ub) * 0.5f;
                List<Vector2> spans = FreeSpans(yA, yB, BlockedIntervals(mid, yA, yB, openings));
                foreach (Vector2 span in spans)
                {
                    if (span.y - span.x <= Eps) continue;
                    part++;
                    GameObject go = FaceBox(parent, name + "_" + part.ToString("00"), axis, centerCoord, thickness, side,
                        ua, ub, span.x, span.y, offset, depth, mat);
                    if (first == null) first = go;
                }
            }
            return first;
        }

        GameObject FaceBox(Transform parent, string name, WallAxis axis, float centerCoord, float thickness, int side,
            float uA, float uB, float yA, float yB, float offset, float depth, Material mat)
        {
            float normalCoord = centerCoord + side * (thickness * 0.5f + offset + depth * 0.5f);
            float uMid = (uA + uB) * 0.5f, yMid = (yA + yB) * 0.5f;
            if (axis == WallAxis.X)
                return OrphanageGeometry.WorldBox(parent, name, new Vector3(uMid, yMid, normalCoord),
                    new Vector3(uB - uA, yB - yA, depth), mat);
            return OrphanageGeometry.WorldBox(parent, name, new Vector3(normalCoord, yMid, uMid),
                new Vector3(depth, yB - yA, uB - uA), mat);
        }

        // ---- Interior wall finishes -------------------------------------------

        void DressFaces(Transform parent, float floorY, float height, FaceDressing[] faces,
            Material wallpaper, Material wainscot, Material trim, float wainscotTop, bool pictureRail, float stileSpacing)
        {
            foreach (FaceDressing face in faces)
                DressWallFace(parent, face, floorY, height, wallpaper, wainscot, trim, wainscotTop, pictureRail, stileSpacing);
        }

        void DressWallFace(Transform parent, FaceDressing face, float floorY, float height,
            Material wallpaper, Material wainscot, Material trim, float wainscotTop, bool pictureRail, float stileSpacing)
        {
            Transform g = Group(parent, face.name);
            WallAxis axis = face.axis;
            float center = face.center, thickness = face.thickness, uStart = face.uStart, uEnd = face.uEnd;
            int side = face.side;
            WallOpening[] ops = face.openings;
            float yTop = floorY + height;

            // Wallpaper on the full face, behind the joinery.
            FaceLayer(g, "Wallpaper", axis, center, thickness, side, uStart, uEnd, floorY, yTop,
                0.010f, 0.014f, wallpaper, ops);

            // Panelled wainscot / dado.
            float wainBottom = floorY + 0.15f;
            float wainTop = floorY + wainscotTop - 0.035f;
            FaceLayer(g, "Wainscot", axis, center, thickness, side, uStart, uEnd, wainBottom, wainTop,
                0.012f, 0.024f, wainscot, ops);

            // Raised stiles divide the wainscot into bays.
            if (stileSpacing > 0.01f)
            {
                int idx = 0;
                for (float u = uStart + stileSpacing * 0.5f; u < uEnd - 0.12f; u += stileSpacing)
                {
                    idx++;
                    FaceLayer(g, "Stile_" + idx.ToString("00"), axis, center, thickness, side,
                        u - 0.032f, u + 0.032f, wainBottom + 0.01f, wainTop, 0.034f, 0.016f, trim, ops);
                }
            }

            // Skirting, chair rail, optional high picture rail, cornice.
            FaceLayer(g, "Skirting", axis, center, thickness, side, uStart, uEnd, floorY, floorY + 0.18f,
                0.012f, 0.042f, trim, ops);
            FaceLayer(g, "ChairRail", axis, center, thickness, side, uStart, uEnd,
                floorY + wainscotTop - 0.04f, floorY + wainscotTop + 0.035f, 0.032f, 0.034f, trim, ops);
            if (pictureRail)
                FaceLayer(g, "PictureRail", axis, center, thickness, side, uStart, uEnd,
                    floorY + 3.16f, floorY + 3.24f, 0.012f, 0.040f, trim, ops);
            FaceLayer(g, "Cornice", axis, center, thickness, side, uStart, uEnd,
                yTop - 0.20f, yTop, 0.008f, 0.082f, trim, ops);
        }

        // ---- Opening casings and doors ---------------------------------------

        void AddOpeningCasing(Transform parent, string name, WallAxis axis, float centerCoord, float thickness,
            float uMin, float uMax, float yBottom, float yTop, float casingWidth, float casingDepth,
            float jambWidth, float headLiner, Material mat)
        {
            float outerTop = yTop + casingWidth;
            foreach (int side in new[] { -1, 1 })
            {
                FaceBox(parent, name + "_Architrave_L_" + side, axis, centerCoord, thickness, side,
                    uMin - casingWidth, uMin, yBottom, outerTop, 0.008f, casingDepth, mat);
                FaceBox(parent, name + "_Architrave_R_" + side, axis, centerCoord, thickness, side,
                    uMax, uMax + casingWidth, yBottom, outerTop, 0.008f, casingDepth, mat);
                FaceBox(parent, name + "_Architrave_Top_" + side, axis, centerCoord, thickness, side,
                    uMin, uMax, yTop, outerTop, 0.008f, casingDepth, mat);
            }

            // Liners cover the structural reveal inside the opening.
            float linerDepth = thickness + 0.012f;
            if (axis == WallAxis.X)
            {
                OrphanageGeometry.WorldBox(parent, name + "_Jamb_Liner_L", new Vector3(uMin + jambWidth * 0.5f, (yBottom + yTop) * 0.5f, centerCoord),
                    new Vector3(jambWidth, yTop - yBottom, linerDepth), mat);
                OrphanageGeometry.WorldBox(parent, name + "_Jamb_Liner_R", new Vector3(uMax - jambWidth * 0.5f, (yBottom + yTop) * 0.5f, centerCoord),
                    new Vector3(jambWidth, yTop - yBottom, linerDepth), mat);
                OrphanageGeometry.WorldBox(parent, name + "_Head_Liner", new Vector3((uMin + uMax) * 0.5f, yTop - headLiner * 0.5f, centerCoord),
                    new Vector3(uMax - uMin - 2f * jambWidth, headLiner, linerDepth), mat);
            }
            else
            {
                OrphanageGeometry.WorldBox(parent, name + "_Jamb_Liner_L", new Vector3(centerCoord, (yBottom + yTop) * 0.5f, uMin + jambWidth * 0.5f),
                    new Vector3(linerDepth, yTop - yBottom, jambWidth), mat);
                OrphanageGeometry.WorldBox(parent, name + "_Jamb_Liner_R", new Vector3(centerCoord, (yBottom + yTop) * 0.5f, uMax - jambWidth * 0.5f),
                    new Vector3(linerDepth, yTop - yBottom, jambWidth), mat);
                OrphanageGeometry.WorldBox(parent, name + "_Head_Liner", new Vector3(centerCoord, yTop - headLiner * 0.5f, (uMin + uMax) * 0.5f),
                    new Vector3(linerDepth, headLiner, uMax - uMin - 2f * jambWidth), mat);
            }
        }

        void AddHingedDoor(string name, WallAxis axis, float wallCenter, float thickness, float uMin, float uMax,
            float floorY, float yTop, int roomSideSign, Material casingMat, bool startsOpen = false)
        {
            AddOpeningCasing(doorsRoot, name + "_Frame", axis, wallCenter, thickness, uMin, uMax, floorY, yTop,
                0.115f, 0.038f, JambWidth, HeadLiner, casingMat);

            float hingeU = uMin + JambWidth + 0.004f;
            float leafWidth = (uMax - JambWidth - 0.004f) - hingeU;
            float leafHeight = (yTop - HeadLiner) - floorY - 0.012f;

            // Closed leaf runs along the wall from the hinge toward the other jamb.
            Vector3 closedDir = axis == WallAxis.X ? Vector3.right : Vector3.forward;
            Vector3 roomNormal = axis == WallAxis.X ? new Vector3(0f, 0f, roomSideSign) : new Vector3(roomSideSign, 0f, 0f);
            Vector3 openDir = (roomNormal * 0.985f - closedDir * 0.17f).normalized;
            Vector3 hingePos = axis == WallAxis.X
                ? new Vector3(hingeU, floorY + 0.006f, wallCenter)
                : new Vector3(wallCenter, floorY + 0.006f, hingeU);

            CreateHingedLeaf(name, hingePos, closedDir, openDir, leafWidth, leafHeight, true, 2, 2, false, startsOpen);
        }

        static float YawOf(Vector3 dir)
        {
            dir.y = 0f;
            return Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
        }

        static void PairDoors(GameObject a, GameObject b)
        {
            if (a == null || b == null) return;
            InteractiveDoor first = a.GetComponent<InteractiveDoor>();
            InteractiveDoor second = b.GetComponent<InteractiveDoor>();
            if (first == null || second == null) return;
            first.pairedDoor = second;
            second.pairedDoor = first;
        }

        /// <summary>
        /// Creates a hinged door leaf. The hinge starts at the closed pose (leaf extending along
        /// local +X in the closed direction) and <see cref="InteractiveDoor"/> carries the signed
        /// open angle so E toggles it smoothly. The leaf's BoxCollider moves with the hinge.
        /// </summary>
        GameObject CreateHingedLeaf(string name, Vector3 hingeWorldPos, Vector3 closedDir, Vector3 openDir,
            float leafWidth, float leafHeight, bool collider, int panelRows = 2, int panelCols = 2,
            bool grand = false, bool startsOpen = false, float openSeconds = 1.1f, float closeSeconds = 0.9f)
        {
            var hinge = new GameObject("Door_" + name + "_Hinge");
            hinge.transform.SetParent(doorsRoot, false);
            hinge.transform.position = hingeWorldPos;
            float closedYaw = YawOf(closedDir);
            float openYaw = YawOf(openDir);
            hinge.transform.rotation = Quaternion.Euler(0f, closedYaw, 0f);

            float t = DoorThickness;
            GameObject leaf = OrphanageGeometry.LocalBox(hinge.transform, "Door_" + name + "_Leaf",
                new Vector3(leafWidth * 0.5f, leafHeight * 0.5f, 0f), new Vector3(leafWidth, leafHeight, t),
                mats.TrimMahogany, collider);

            // Raised and fielded panels on both faces.
            float sideMargin = grand ? 0.13f : 0.11f, topMargin = 0.12f, bottomMargin = grand ? 0.24f : 0.15f;
            float gapCol = grand ? 0.11f : 0.10f, gapRow = grand ? 0.12f : 0.11f;
            float innerW = leafWidth - 2f * sideMargin;
            float colW = (innerW - gapCol * (panelCols - 1)) / panelCols;
            float innerH = leafHeight - topMargin - bottomMargin;
            float rowH = (innerH - gapRow * (panelRows - 1)) / panelRows;

            for (int col = 0; col < panelCols; col++)
            {
                float panelX = sideMargin + colW * 0.5f + col * (colW + gapCol);
                for (int row = 0; row < panelRows; row++)
                {
                    float panelY0 = bottomMargin + row * (rowH + gapRow);
                    float panelYc = panelY0 + rowH * 0.5f;
                    for (int face = -1; face <= 1; face += 2)
                    {
                        OrphanageGeometry.LocalBox(leaf.transform, "PanelFrame",
                            new Vector3(panelX - leafWidth * 0.5f, panelYc - leafHeight * 0.5f, face * (t * 0.5f + 0.006f)),
                            new Vector3(colW, rowH, 0.012f), mats.TrimMahogany);
                        OrphanageGeometry.LocalBox(leaf.transform, "PanelField",
                            new Vector3(panelX - leafWidth * 0.5f, panelYc - leafHeight * 0.5f, face * (t * 0.5f + 0.013f)),
                            new Vector3(Mathf.Max(0.05f, colW - 0.085f), Mathf.Max(0.05f, rowH - 0.085f), 0.010f),
                            mats.PanelInset);
                    }
                }
            }

            // Brass hardware on both sides.
            float knobX = leafWidth - (grand ? 0.16f : 0.135f) - leafWidth * 0.5f;
            float knobY = leafHeight * (grand ? 0.46f : 0.47f) - leafHeight * 0.5f;
            if (grand)
            {
                // Brass kick plates along the bottom.
                for (int face = -1; face <= 1; face += 2)
                {
                    OrphanageGeometry.LocalBox(leaf.transform, "KickPlate",
                        new Vector3(0f, -leafHeight * 0.5f + 0.14f, face * (t * 0.5f + 0.008f)),
                        new Vector3(leafWidth - 0.10f, 0.20f, 0.016f), mats.Brass);
                }
            }
            for (int face = -1; face <= 1; face += 2)
            {
                OrphanageGeometry.LocalBox(leaf.transform, "Knob_Backplate",
                    new Vector3(knobX, knobY, face * (t * 0.5f + 0.007f)),
                    new Vector3(grand ? 0.070f : 0.058f, grand ? 0.34f : 0.20f, 0.014f), mats.Brass);
                OrphanageGeometry.Knob(leaf.transform, "Knob",
                    new Vector3(knobX, knobY, face * (t * 0.5f + 0.038f)), 0.075f, mats.Brass);
                if (grand)
                {
                    // Long brass pull bar above the knob.
                    OrphanageGeometry.LocalBox(leaf.transform, "PullBar",
                        new Vector3(knobX, knobY + 0.34f, face * (t * 0.5f + 0.062f)),
                        new Vector3(0.036f, 0.62f, 0.045f), mats.Brass);
                    OrphanageGeometry.Knob(leaf.transform, "PullBar_UpperBoss",
                        new Vector3(knobX, knobY + 0.63f, face * (t * 0.5f + 0.032f)), 0.070f, mats.Brass);
                    OrphanageGeometry.Knob(leaf.transform, "PullBar_LowerBoss",
                        new Vector3(knobX, knobY + 0.05f, face * (t * 0.5f + 0.032f)), 0.070f, mats.Brass);
                }
            }

            var door = hinge.AddComponent<InteractiveDoor>();
            door.hinge = hinge.transform;
            door.openAngle = Mathf.DeltaAngle(closedYaw, openYaw);
            door.openSeconds = openSeconds;
            door.closeSeconds = closeSeconds;
            door.startsOpen = startsOpen;
            door.doorName = name;
            door.openPrompt = "E to open";
            door.closePrompt = "E to close";

            return hinge;
        }

        // ---- Grand Victorian main entrance (Main Hall west wall) --------------

        void BuildMainEntrance()
        {
            const float wallX = OrphanageLayout.ExteriorWestWallCenterX;
            const float wallT = OrphanageLayout.ExteriorThickness;
            const float faceX = OrphanageLayout.InteriorXMin;              // hall-side wall face
            float zC = OrphanageLayout.MainEntranceCenterZ;
            float halfW = OrphanageLayout.MainEntranceWidth * 0.5f;   // 1.10
            float h = OrphanageLayout.MainEntranceHeight;             // 2.96
            float leafH = OrphanageLayout.MainEntranceLeafHeight;     // 2.42

            Transform portal = Group(mainHall, "GrandEntrance_Portal");
            Material trim = mats.TrimCream;
            Material stone = mats.Stone;

            // Reveal liners inside the structural opening (jambs and head).
            float liner = 0.045f;
            OrphanageGeometry.WorldBox(portal, "Jamb_Liner_L", new Vector3(wallX, h * 0.5f, zC - halfW + liner * 0.5f),
                new Vector3(wallT + 0.014f, h, liner), trim);
            OrphanageGeometry.WorldBox(portal, "Jamb_Liner_R", new Vector3(wallX, h * 0.5f, zC + halfW - liner * 0.5f),
                new Vector3(wallT + 0.014f, h, liner), trim);
            OrphanageGeometry.WorldBox(portal, "Head_Liner", new Vector3(wallX, h - liner * 0.5f, zC),
                new Vector3(wallT + 0.014f, liner, halfW * 2f - 2f * liner), trim);

            // Stone plinth threshold at the doorway (low, walkable).
            OrphanageGeometry.WorldBox(portal, "Threshold_Stone", new Vector3(wallX + 0.06f, 0.012f, zC),
                new Vector3(0.42f, 0.024f, halfW * 2f - 2f * liner), stone);

            // Flanking pilasters on the hall face.
            float inner = halfW;                       // 1.10
            float pilasterW = 0.28f;
            float pilasterDepth = 0.15f;
            float pilasterTop = 3.04f;
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "South" : "North";
                float zc = zC + side * (inner + pilasterW * 0.5f);
                OrphanageGeometry.WorldBox(portal, "Pilaster_" + tag + "_Shaft",
                    new Vector3(faceX + pilasterDepth * 0.5f, pilasterTop * 0.5f + 0.13f, zc),
                    new Vector3(pilasterDepth, pilasterTop - 0.26f, pilasterW - 0.07f), trim);
                OrphanageGeometry.WorldBox(portal, "Pilaster_" + tag + "_Plinth",
                    new Vector3(faceX + (pilasterDepth + 0.035f) * 0.5f, 0.15f, zc),
                    new Vector3(pilasterDepth + 0.035f, 0.30f, pilasterW), trim);
                OrphanageGeometry.WorldBox(portal, "Pilaster_" + tag + "_Capital",
                    new Vector3(faceX + (pilasterDepth + 0.03f) * 0.5f, pilasterTop - 0.08f, zc),
                    new Vector3(pilasterDepth + 0.03f, 0.16f, pilasterW), trim);
                // Reeded vertical incised strips for a Victorian fluted look (dark inlay).
                for (int k = -1; k <= 1; k++)
                {
                    OrphanageGeometry.WorldBox(portal, "Pilaster_" + tag + "_Flute_" + (k + 1),
                        new Vector3(faceX + pilasterDepth + 0.002f, pilasterTop * 0.5f + 0.13f, zc + k * 0.062f),
                        new Vector3(0.008f, pilasterTop - 0.62f, 0.018f), mats.PanelInset);
                }
            }

            // Entablature: architrave, frieze and projecting cornice.
            float entMinZ = zC - (inner + pilasterW + 0.06f);
            float entLen = (inner + pilasterW + 0.06f) * 2f;
            OrphanageGeometry.WorldBox(portal, "Entablature_Architrave",
                new Vector3(faceX + 0.055f, 3.11f, zC), new Vector3(0.11f, 0.14f, entLen - 0.08f), trim);
            OrphanageGeometry.WorldBox(portal, "Entablature_Frieze",
                new Vector3(faceX + 0.065f, 3.26f, zC), new Vector3(0.13f, 0.16f, entLen - 0.12f), mats.TrimMahogany);
            OrphanageGeometry.WorldBox(portal, "Entablature_Cornice",
                new Vector3(faceX + 0.10f, 3.39f, zC), new Vector3(0.20f, 0.10f, entLen), trim);
            // Brass inlay plaque in the frieze.
            OrphanageGeometry.WorldBox(portal, "Entablature_Plaque",
                new Vector3(faceX + 0.133f, 3.26f, zC), new Vector3(0.012f, 0.085f, 0.62f), mats.Brass);

            // Triangular pediment (stepped base + two raking cornices + inset tympanum + brass roundel).
            OrphanageGeometry.WorldBox(portal, "Pediment_Base",
                new Vector3(faceX + 0.085f, 3.475f, zC), new Vector3(0.17f, 0.07f, entLen), trim);
            float halfSpan = entLen * 0.5f - 0.10f;     // 1.40
            float peakRise = 0.68f;
            float slope = Mathf.Atan2(peakRise, halfSpan) * Mathf.Rad2Deg;
            float rakeLen = Mathf.Sqrt(halfSpan * halfSpan + peakRise * peakRise) + 0.10f;
            float rakeMidY = 3.51f + peakRise * 0.5f;
            Quaternion northRake = Quaternion.Euler(slope, 0f, 0f);
            Quaternion southRake = Quaternion.Euler(-slope, 0f, 0f);
            OrphanageGeometry.WorldBox(portal, "Pediment_Rake_North",
                new Vector3(faceX + 0.09f, rakeMidY, zC + halfSpan * 0.5f),
                new Vector3(0.17f, 0.13f, rakeLen), trim, false, northRake);
            OrphanageGeometry.WorldBox(portal, "Pediment_Rake_South",
                new Vector3(faceX + 0.09f, rakeMidY, zC - halfSpan * 0.5f),
                new Vector3(0.17f, 0.13f, rakeLen), trim, false, southRake);
            OrphanageGeometry.WorldBox(portal, "Pediment_Tympanum",
                new Vector3(faceX + 0.032f, 3.66f, zC), new Vector3(0.05f, 0.30f, halfSpan * 1.35f), mats.PanelInset);
            OrphanageGeometry.Knob(portal, "Pediment_Roundel",
                new Vector3(faceX + 0.075f, 3.68f, zC), 0.24f, mats.Brass);

            // Sill / transom bar between leaves and fanlight.
            float transomY = OrphanageLayout.MainEntranceTransomBottom;
            OrphanageGeometry.WorldBox(portal, "Transom_Bar",
                new Vector3(faceX + 0.055f, transomY, zC), new Vector3(0.16f, 0.09f, halfW * 2f - 2f * liner), mats.TrimMahogany);

            // Fanlight glazing within the head of the opening.
            float glassMinY = transomY + 0.045f;
            float glassMaxY = h - liner;
            float glassMidY = (glassMinY + glassMaxY) * 0.5f;
            float glassInnerHalfZ = halfW - liner - 0.035f;
            GameObject glass = OrphanageGeometry.WorldBox(portal, "Fanlight_Glass",
                new Vector3(wallX, glassMidY, zC), new Vector3(0.035f, glassMaxY - glassMinY, glassInnerHalfZ * 2f), mats.GlassDim);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Fanlight frame and muntins on both faces.
            for (int face = -1; face <= 1; face += 2)
            {
                float fx = faceX + 0.038f + face * 0.055f;
                OrphanageGeometry.WorldBox(portal, "Fanlight_Stile_L_" + face, new Vector3(fx, glassMidY, zC - glassInnerHalfZ + 0.025f),
                    new Vector3(0.075f, glassMaxY - glassMinY, 0.05f), trim);
                OrphanageGeometry.WorldBox(portal, "Fanlight_Stile_R_" + face, new Vector3(fx, glassMidY, zC + glassInnerHalfZ - 0.025f),
                    new Vector3(0.075f, glassMaxY - glassMinY, 0.05f), trim);
                OrphanageGeometry.WorldBox(portal, "Fanlight_Head_" + face, new Vector3(fx, glassMaxY - 0.025f, zC),
                    new Vector3(0.075f, 0.05f, glassInnerHalfZ * 2f), trim);
                OrphanageGeometry.WorldBox(portal, "Fanlight_Sill_" + face, new Vector3(fx, glassMinY + 0.02f, zC),
                    new Vector3(0.075f, 0.04f, glassInnerHalfZ * 2f), trim);
                for (int k = -1; k <= 1; k++)
                    OrphanageGeometry.WorldBox(portal, "Fanlight_Muntin_V_" + face + "_" + (k + 1),
                        new Vector3(fx, glassMidY, zC + k * (glassInnerHalfZ * 2f / 4f)),
                        new Vector3(0.06f, glassMaxY - glassMinY - 0.05f, 0.035f), trim);
                OrphanageGeometry.WorldBox(portal, "Fanlight_Muntin_H_" + face,
                    new Vector3(fx, glassMidY, zC), new Vector3(0.06f, 0.032f, glassInnerHalfZ * 2f), trim);
            }
            // Collider for the fanlight opening above the doors.
            OrphanageGeometry.ColliderBox(portal, "GrandEntrance_Fanlight_Collider", new Vector3(wallX, glassMidY, zC),
                new Vector3(0.16f, glassMaxY - glassMinY, glassInnerHalfZ * 2f));

            // Double door leaves (closed by default, open into the hall).
            float hingeHalf = OrphanageLayout.MainEntranceWidth * 0.5f - 0.045f - 0.006f;  // 1.049
            float leafW = hingeHalf - 0.015f;                                             // 1.034
            float leafBaseY = 0.026f;
            float leafHeight = leafH - leafBaseY;
            float doorPlaneX = OrphanageLayout.InteriorXMin - 0.04f;
            float zHinge = hingeHalf;
            Vector3 closedNorth = Vector3.back, openNorth = new Vector3(-0.996f, 0f, 0.085f);
            Vector3 closedSouth = Vector3.forward, openSouth = new Vector3(-0.996f, 0f, -0.085f);
            GameObject northEntranceLeaf = CreateHingedLeaf("MainEntrance_North", new Vector3(doorPlaneX, leafBaseY, zC + zHinge), closedNorth, openNorth,
                leafW, leafHeight, true, 3, 2, true, false, 1.6f, 1.25f);
            GameObject southEntranceLeaf = CreateHingedLeaf("MainEntrance_South", new Vector3(doorPlaneX, leafBaseY, zC - zHinge), closedSouth, openSouth,
                leafW, leafHeight, true, 3, 2, true, false, 1.6f, 1.25f);
            PairDoors(northEntranceLeaf, southEntranceLeaf);

            // Exterior stone porch so the open entrance reveals a completed space, not empty void.
            BuildEntrancePorch(portal);
        }

        void BuildEntrancePorch(Transform portal)
        {
            const float exteriorFaceX = OrphanageLayout.MinX;
            float depth = OrphanageLayout.PorchDepth;          // 2.6
            float halfW = OrphanageLayout.PorchHalfWidth;      // 1.95
            float ph = OrphanageLayout.PorchHeight;            // 3.2
            float rearX = exteriorFaceX - depth;               // -14.6
            float centerX = (exteriorFaceX + rearX) * 0.5f;    // -13.3
            float zC = OrphanageLayout.MainEntranceCenterZ;
            Material stone = mats.Stone;
            Material stoneDark = mats.StoneDark;

            Transform porch = Group(portal, "EntrancePorch");
            // Floor (collider) and ceiling.
            OrphanageGeometry.WorldBox(porch, "Porch_Floor", new Vector3(centerX, -0.10f, zC),
                new Vector3(depth + 0.02f, 0.20f, halfW * 2f + 0.60f), mats.StoneFloor, true);
            OrphanageGeometry.WorldBox(porch, "Porch_Ceiling", new Vector3(centerX, ph + 0.10f, zC),
                new Vector3(depth + 0.20f, 0.20f, halfW * 2f + 0.60f), stoneDark, true);
            // Side walls and rear wall (colliders keep the player in the porch).
            for (int side = -1; side <= 1; side += 2)
            {
                OrphanageGeometry.WorldBox(porch, "Porch_SideWall_" + (side < 0 ? "South" : "North"),
                    new Vector3(centerX, ph * 0.5f, zC + side * (halfW + 0.15f)),
                    new Vector3(depth + 0.40f, ph, 0.30f), stone, true);
            }
            OrphanageGeometry.WorldBox(porch, "Porch_RearWall", new Vector3(rearX - 0.15f, ph * 0.5f, zC),
                new Vector3(0.30f, ph, halfW * 2f + 0.60f), stone, true);

            // Rear wall finish: a closed outer stone/boarded doorway so the wall reads as an exit.
            float rearFaceX = rearX + 0.012f;
            OrphanageGeometry.WorldBox(porch, "Porch_RearDoor_Frame_L", new Vector3(rearFaceX, 1.22f, zC - 0.72f),
                new Vector3(0.08f, 2.44f, 0.12f), mats.TrimDark);
            OrphanageGeometry.WorldBox(porch, "Porch_RearDoor_Frame_R", new Vector3(rearFaceX, 1.22f, zC + 0.72f),
                new Vector3(0.08f, 2.44f, 0.12f), mats.TrimDark);
            OrphanageGeometry.WorldBox(porch, "Porch_RearDoor_Frame_Top", new Vector3(rearFaceX, 2.49f, zC),
                new Vector3(0.09f, 0.12f, 1.68f), mats.TrimDark);
            for (int side = -1; side <= 1; side += 2)
            {
                OrphanageGeometry.WorldBox(porch, "Porch_RearDoor_Leaf_" + (side < 0 ? "South" : "North"),
                    new Vector3(rearFaceX, 1.22f, zC + side * 0.33f),
                    new Vector3(0.06f, 2.38f, 0.62f), mats.TrimMahogany);
                OrphanageGeometry.WorldBox(porch, "Porch_RearDoor_Panel_" + (side < 0 ? "South" : "North"),
                    new Vector3(rearFaceX + 0.036f, 1.45f, zC + side * 0.33f),
                    new Vector3(0.022f, 1.55f, 0.42f), mats.PanelInset);
            }

            // Wall sconce-style dim point light is not added here; exterior porch stays in shadowed grey.
            // Low bench-like stone step by the rear wall for depth (non-colliding trim).
            OrphanageGeometry.WorldBox(porch, "Porch_Step", new Vector3(rearX + 0.35f, 0.06f, zC),
                new Vector3(0.65f, 0.12f, halfW * 2f - 0.2f), mats.StoneFloor);
        }

        // ---- Windows ----------------------------------------------------------

        GameObject WindowBox(Transform parent, string name, WallAxis axis, float wallCenter, float uCenter, float yCenter,
            float normalOffset, float uSize, float ySize, float nSize, Material mat)
        {
            if (axis == WallAxis.X)
                return OrphanageGeometry.WorldBox(parent, name, new Vector3(uCenter, yCenter, wallCenter + normalOffset),
                    new Vector3(uSize, ySize, nSize), mat);
            return OrphanageGeometry.WorldBox(parent, name, new Vector3(wallCenter + normalOffset, yCenter, uCenter),
                new Vector3(nSize, ySize, uSize), mat);
        }

        void AddWindow(string name, WallAxis axis, float wallCenter, float thickness,
            float uMin, float uMax, float yMin, float yMax, int roomSideSign, int cols, int rows)
        {
            Transform g = Group(windowsRoot, name);
            float uMid = (uMin + uMax) * 0.5f;
            float yMid = (yMin + yMax) * 0.5f;
            float w = uMax - uMin, h = yMax - yMin;

            // Frosted daylight glazing; blocks escape with a full-opening collider at the wall centre.
            // The glass does not cast shadows so the cold directional window light reaches the rooms.
            GameObject glass = WindowBox(g, "Glass", axis, wallCenter, uMid, yMid, -0.015f, w - 0.03f, h - 0.03f, 0.03f, mats.GlassFrosted);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 colCenter = axis == WallAxis.X
                ? new Vector3(uMid, yMid, wallCenter)
                : new Vector3(wallCenter, yMid, uMid);
            Vector3 colSize = axis == WallAxis.X ? new Vector3(w, h, 0.16f) : new Vector3(0.16f, h, w);
            OrphanageGeometry.ColliderBox(g, name + "_Collider", colCenter, colSize);

            // Painted timber sash frame.
            float frameInset = 0.03f, frameW = 0.055f;
            float iu0 = uMin + frameInset, iu1 = uMax - frameInset;
            float iy0 = yMin + frameInset, iy1 = yMax - frameInset;
            float frameDepth = 0.085f;
            WindowBox(g, "Sash_Left", axis, wallCenter, iu0 + frameW * 0.5f, (iy0 + iy1) * 0.5f, 0f, frameW, iy1 - iy0, frameDepth, mats.TrimCream);
            WindowBox(g, "Sash_Right", axis, wallCenter, iu1 - frameW * 0.5f, (iy0 + iy1) * 0.5f, 0f, frameW, iy1 - iy0, frameDepth, mats.TrimCream);
            WindowBox(g, "Sash_Bottom", axis, wallCenter, uMid, iy0 + frameW * 0.5f, 0f, iu1 - iu0 - 2f * frameW, frameW, frameDepth, mats.TrimCream);
            WindowBox(g, "Sash_Top", axis, wallCenter, uMid, iy1 - frameW * 0.5f, 0f, iu1 - iu0 - 2f * frameW, frameW, frameDepth, mats.TrimCream);

            float gu0 = iu0 + frameW, gu1 = iu1 - frameW;
            float gy0 = iy0 + frameW, gy1 = iy1 - frameW;
            float muntinDepth = 0.07f;

            for (int c = 1; c < cols; c++)
            {
                float u = Mathf.Lerp(gu0, gu1, c / (float)cols);
                float width = (cols % 2 == 1 && c == cols / 2) ? 0.052f : 0.032f;
                WindowBox(g, "Muntin_V_" + c, axis, wallCenter, u, (gy0 + gy1) * 0.5f, 0f, width, gy1 - gy0, muntinDepth, mats.TrimCream);
            }
            for (int r = 1; r < rows; r++)
            {
                float y = Mathf.Lerp(gy0, gy1, r / (float)rows);
                bool meeting = rows % 2 == 0 && r == rows / 2;
                float height = meeting ? 0.060f : 0.032f;
                WindowBox(g, "Muntin_H_" + r, axis, wallCenter, uMid, y, 0f, gu1 - gu0, height, muntinDepth, mats.TrimCream);
            }
            if (rows % 2 == 1)
                WindowBox(g, "Sash_MeetingRail", axis, wallCenter, uMid, (gy0 + gy1) * 0.5f, 0.004f,
                    gu1 - gu0, 0.060f, muntinDepth + 0.008f, mats.TrimCream);

            // Timber reveal liners around the inside of the wall opening.
            float linerDepth = thickness + 0.008f;
            float liner = 0.04f;
            WindowBox(g, "Reveal_Left", axis, wallCenter, uMin + liner * 0.5f, yMid, 0f, liner, h, linerDepth, mats.TrimCream);
            WindowBox(g, "Reveal_Right", axis, wallCenter, uMax - liner * 0.5f, yMid, 0f, liner, h, linerDepth, mats.TrimCream);
            WindowBox(g, "Reveal_Top", axis, wallCenter, uMid, yMax - liner * 0.5f, 0f, w - 2f * liner, liner, linerDepth, mats.TrimCream);
            WindowBox(g, "Reveal_Bottom", axis, wallCenter, uMid, yMin + liner * 0.5f, 0f, w - 2f * liner, liner, linerDepth, mats.TrimCream);

            // Dark timber sill and painted architrave on the room side.
            float face = roomSideSign * thickness * 0.5f;
            WindowBox(g, "Sill", axis, wallCenter, uMid, yMin - 0.023f, face + roomSideSign * 0.045f,
                w + 0.18f, 0.055f, 0.12f, mats.TrimMahogany);

            float archW = 0.085f, archOffset = 0.008f, archDepth = 0.032f;
            FaceBox(g, "Architrave_Left", axis, wallCenter, thickness, roomSideSign, uMin - archW, uMin, yMin - 0.05f, yMax + archW, archOffset, archDepth, mats.TrimCream);
            FaceBox(g, "Architrave_Right", axis, wallCenter, thickness, roomSideSign, uMax, uMax + archW, yMin - 0.05f, yMax + archW, archOffset, archDepth, mats.TrimCream);
            FaceBox(g, "Architrave_Top", axis, wallCenter, thickness, roomSideSign, uMin, uMax, yMax, yMax + archW, archOffset, archDepth, mats.TrimCream);
            FaceBox(g, "Architrave_Apron", axis, wallCenter, thickness, roomSideSign, uMin, uMax, yMin - 0.12f, yMin - 0.05f, archOffset, archDepth, mats.TrimCream);
        }
    }
}

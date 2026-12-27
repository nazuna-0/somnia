using System.Collections.Generic;
using UnityEngine;
using static HollowWonder.OrphanageEditor.OrphanageLayout;

namespace HollowWonder.OrphanageEditor
{
    public partial class OrphanageArchitectureBuilder
    {
        static WallOpening TallAt(float u) => WallOpening.Centered(u, OrphanageLayout.TallWindowWidth, OrphanageLayout.TallWindowMinY, OrphanageLayout.TallWindowMaxY);
        static WallOpening GroundSashAt(float u) => WallOpening.Centered(u, OrphanageLayout.SashWindowWidth, OrphanageLayout.SashSillGroundY, OrphanageLayout.SashSillGroundY + OrphanageLayout.SashWindowHeight);
        static WallOpening UpperSashAt(float u) => WallOpening.Centered(u, OrphanageLayout.SashWindowWidth, OrphanageLayout.SashSillUpperY, OrphanageLayout.SashSillUpperY + OrphanageLayout.SashWindowHeight);
        static WallOpening CorridorEndAt(float u, float yMin) => WallOpening.Centered(u, 1.20f, yMin, yMin + OrphanageLayout.SashWindowHeight);
        static WallOpening GroundDoorAt(float u) => WallOpening.Centered(u, GroundDoorWidth, 0f, GroundDoorHeight);
        static WallOpening UpperDoorAt(float u) => WallOpening.Centered(u, UpperRoomDoorWidth, UpperFloorY, UpperFloorY + UpperRoomDoorHeight);
        static WallOpening MainEntranceOpening() => WallOpening.Centered(OrphanageLayout.MainEntranceCenterZ, OrphanageLayout.MainEntranceWidth, 0f, OrphanageLayout.MainEntranceHeight);

        // ---- Structural shell -------------------------------------------------

        void BuildStructuralWalls()
        {
            // Exterior long walls (south/north): enlarged footprint, recentred room windows.
            var south = new List<WallOpening>
            {
                TallAt(OrphanageLayout.HallSouthNorthWindowX),
                GroundSashAt(GroundRoomDoorLeftX), GroundSashAt(GroundRoomDoorRightX),
                UpperSashAt(UpperRoomDoorLeftX), UpperSashAt(UpperRoomDoorRightX)
            };
            BuildWall(shell, "Exterior_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness,
                MinX, MaxX, 0f, CeilingY, south.ToArray(), mats.WallBacking);

            var north = new List<WallOpening>
            {
                TallAt(OrphanageLayout.HallSouthNorthWindowX),
                GroundSashAt(GroundRoomDoorLeftX), GroundSashAt(GroundRoomDoorRightX),
                UpperSashAt(UpperRoomDoorLeftX), UpperSashAt(UpperRoomDoorRightX)
            };
            BuildWall(shell, "Exterior_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness,
                MinX, MaxX, 0f, CeilingY, north.ToArray(), mats.WallBacking);

            // West wall: two surviving tall hall windows flank the grand main entrance opening.
            BuildWall(shell, "Exterior_WestWall", WallAxis.Z, ExteriorWestWallCenterX, ExteriorThickness,
                MinZ, MaxZ, 0f, CeilingY,
                new[] { TallAt(-OrphanageLayout.HallWestWindowZ), MainEntranceOpening(), TallAt(OrphanageLayout.HallWestWindowZ) },
                mats.WallBacking);

            var east = new[]
            {
                GroundSashAt(-OrphanageLayout.EastWindowZ), GroundSashAt(OrphanageLayout.EastWindowZ),
                CorridorEndAt(0f, 0.90f),
                UpperSashAt(-OrphanageLayout.EastWindowZ), UpperSashAt(OrphanageLayout.EastWindowZ),
                CorridorEndAt(UpperCorridorCenterZ, 4.75f)
            };
            BuildWall(shell, "Exterior_EastWall", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness,
                MinZ, MaxZ, 0f, CeilingY, east, mats.WallBacking);

            // Main dividing wall: wider ground corridor opening and full-landing-width upper opening.
            BuildWall(shell, "Wall_Hall_East", WallAxis.Z, CenterWallX, CenterWallThickness,
                InteriorZMin, InteriorZMax, 0f, CeilingY,
                new[]
                {
                    new WallOpening(-MainOpeningHalfWidth, MainOpeningHalfWidth, 0f, MainOpeningHeight),
                    new WallOpening(LandingOpeningMinZ, LandingOpeningMaxZ, UpperFloorY, UpperFloorY + LandingOpeningHeight)
                }, mats.WallBacking);

            // Ground-floor corridor walls.
            BuildWall(groundCorridor, "Wall_GroundCorridor_South", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness,
                EastWingMinX, InteriorXMax, 0f, GroundClearHeight,
                new[] { GroundDoorAt(GroundRoomDoorLeftX), GroundDoorAt(GroundRoomDoorRightX) }, mats.WallBacking);
            BuildWall(groundCorridor, "Wall_GroundCorridor_North", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness,
                EastWingMinX, InteriorXMax, 0f, GroundClearHeight,
                new[] { GroundDoorAt(GroundRoomDoorLeftX), GroundDoorAt(GroundRoomDoorRightX) }, mats.WallBacking);

            // Ground-floor partitions between the two rooms on each side.
            BuildWall(groundRooms, "Partition_Ground_South", WallAxis.Z, PartitionX, PartitionThickness,
                InteriorZMin, -GroundCorridorRoomFace, 0f, GroundClearHeight, null, mats.WallBacking);
            BuildWall(groundRooms, "Partition_Ground_North", WallAxis.Z, PartitionX, PartitionThickness,
                GroundCorridorRoomFace, InteriorZMax, 0f, GroundClearHeight, null, mats.WallBacking);

            // Upper-floor corridor walls.
            BuildWall(upperCorridor, "Wall_UpperCorridor_South", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness,
                EastWingMinX, InteriorXMax, UpperFloorY, CeilingY,
                new[] { UpperDoorAt(UpperRoomDoorLeftX), UpperDoorAt(UpperRoomDoorRightX) }, mats.WallBacking);
            BuildWall(upperCorridor, "Wall_UpperCorridor_North", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness,
                EastWingMinX, InteriorXMax, UpperFloorY, CeilingY,
                new[] { UpperDoorAt(UpperRoomDoorLeftX), UpperDoorAt(UpperRoomDoorRightX) }, mats.WallBacking);

            // Upper-floor partitions.
            BuildWall(upperRooms, "Partition_Upper_South", WallAxis.Z, PartitionX, PartitionThickness,
                InteriorZMin, UpperSouthRoomFaceZ, UpperFloorY, CeilingY, null, mats.WallBacking);
            BuildWall(upperRooms, "Partition_Upper_North", WallAxis.Z, PartitionX, PartitionThickness,
                UpperNorthRoomFaceZ, InteriorZMax, UpperFloorY, CeilingY, null, mats.WallBacking);
        }

        // ---- Floors, ceilings, upper slab -------------------------------------

        void BuildFloorsAndCeilings()
        {
            float interiorW = InteriorXMax - InteriorXMin;
            float interiorD = InteriorZMax - InteriorZMin;
            float interiorCenterX = (InteriorXMin + InteriorXMax) * 0.5f;
            float wingCenterX = (EastWingMinX + InteriorXMax) * 0.5f;
            float wingWidth = InteriorXMax - EastWingMinX;
            float hallCenterX = (InteriorXMin + HallMaxX) * 0.5f;
            float hallCeilingCenterX = (InteriorXMin + EastWingMinX) * 0.5f;
            float hallCeilingWidth = EastWingMinX - InteriorXMin;

            // Continuous ground floor.
            OrphanageGeometry.WorldBox(shell, "Floor_Ground", new Vector3(interiorCenterX, -0.10f, 0f),
                new Vector3(interiorW, 0.20f, interiorD), mats.FloorWood, true);

            // Plaster ceiling over the whole ground-floor east wing (underside of the upper storey).
            OrphanageGeometry.WorldBox(shell, "Ceiling_Ground_EastWing", new Vector3(wingCenterX, 3.578f, 0f),
                new Vector3(wingWidth, 0.044f, interiorD), mats.Plaster);

            // Structural upper floor slab and its finished timber top.
            OrphanageGeometry.WorldBox(shell, "Floor_Upper_EastWing", new Vector3(wingCenterX, 3.725f, 0f),
                new Vector3(wingWidth, 0.25f, interiorD), mats.FloorUpperWood, true);

            // Stair landing slab (z -0.30..1.30, x -1.72..0.12) plus plaster soffit below it.
            float landingCenterX = (OrphanageLayout.StairWestX + EastWingMinX) * 0.5f;
            float landingCenterZ = (LandingMinZ + LandingMaxZ) * 0.5f;
            float landingWidth = EastWingMinX - OrphanageLayout.StairWestX;
            float landingDepth = LandingMaxZ - LandingMinZ;
            OrphanageGeometry.WorldBox(shell, "Floor_Upper_Landing", new Vector3(landingCenterX, 3.725f, landingCenterZ),
                new Vector3(landingWidth, 0.25f, landingDepth), mats.FloorUpperWood, true);
            OrphanageGeometry.WorldBox(shell, "Ceiling_Landing_Soffit", new Vector3(landingCenterX, 3.575f, landingCenterZ),
                new Vector3(landingWidth, 0.05f, landingDepth), mats.Plaster);

            // Upper-storey ceilings.
            OrphanageGeometry.WorldBox(shell, "Ceiling_Upper_EastWing", new Vector3(wingCenterX, 7.35f, 0f),
                new Vector3(wingWidth, 0.20f, interiorD), mats.Plaster, true);
            OrphanageGeometry.WorldBox(shell, "Ceiling_MainHall", new Vector3(hallCeilingCenterX, 7.35f, 0f),
                new Vector3(hallCeilingWidth, 0.20f, interiorD), mats.Plaster, true);

            // Victorian dark timber border inlaid around the Main Hall floor (visual only).
            float y = 0.003f;
            float border = 0.24f, thick = 0.004f;
            float hallXMin = OrphanageLayout.HallMinX, hallXMax = OrphanageLayout.HallMaxX;
            float hallZMin = OrphanageLayout.HallMinZ, hallZMax = OrphanageLayout.HallMaxZ;
            OrphanageGeometry.WorldBox(mainHall, "Floor_Border_West", new Vector3(hallXMin + border * 0.5f, y, 0f),
                new Vector3(border, thick, hallZMax - hallZMin), mats.FloorEdgeDark);
            OrphanageGeometry.WorldBox(mainHall, "Floor_Border_East", new Vector3(hallXMax - border * 0.5f, y, 0f),
                new Vector3(border, thick, hallZMax - hallZMin), mats.FloorEdgeDark);
            OrphanageGeometry.WorldBox(mainHall, "Floor_Border_South", new Vector3(hallCenterX, y, hallZMin + border * 0.5f),
                new Vector3(hallXMax - hallXMin, thick, border), mats.FloorEdgeDark);
            OrphanageGeometry.WorldBox(mainHall, "Floor_Border_North", new Vector3(hallCenterX, y, hallZMax - border * 0.5f),
                new Vector3(hallXMax - hallXMin, thick, border), mats.FloorEdgeDark);
        }

        // ---- Staircase --------------------------------------------------------

        void BuildStaircase()
        {
            Transform g = staircase;
            Transform treads = Group(g, "Steps");
            Transform balustrade = Group(g, "Balustrade");
            Transform colliders = Group(g, "Colliders");

            float rise = OrphanageLayout.StairRise;
            float going = OrphanageLayout.StairGoing;
            float totalRise = OrphanageLayout.UpperFloorY - OrphanageLayout.GroundFloorY;
            float stairX = OrphanageLayout.StairCenterX;
            float stairW = OrphanageLayout.StairWidth;
            float westX = OrphanageLayout.StairWestX;
            float bottomZ = OrphanageLayout.StairBottomZ;
            float topZ = OrphanageLayout.StairTopZ;

            // 19 treads and 20 risers (the 20th riser meets the upper landing edge).
            for (int i = 1; i <= 19; i++)
            {
                float zFront = bottomZ + (i - 1) * going;
                float topY = i * rise;
                OrphanageGeometry.WorldBox(treads, "Tread_" + i.ToString("00"),
                    new Vector3(stairX, topY - 0.0275f, zFront + (going - 0.02f) * 0.5f),
                    new Vector3(stairW, 0.055f, going + 0.02f), mats.TrimMahogany);
            }
            for (int i = 1; i <= 20; i++)
            {
                float zFront = bottomZ + (i - 1) * going;
                float yLo = (i - 1) * rise;
                OrphanageGeometry.WorldBox(treads, "Riser_" + i.ToString("00"),
                    new Vector3(stairX, (yLo + i * rise) * 0.5f, zFront + 0.0175f),
                    new Vector3(stairW, rise, 0.035f), mats.TrimDark);
            }

            // A smooth invisible ramp through the tread nosings (extended one going below the first riser).
            float rampStartZ = bottomZ - going; // -6.10, y = 0
            float rampRun = topZ - rampStartZ;  // 5.80
            float rampAngle = Mathf.Atan2(totalRise, rampRun);
            float rampAngleDeg = rampAngle * Mathf.Rad2Deg;
            float rampLen = Mathf.Sqrt(rampRun * rampRun + totalRise * totalRise);
            Vector3 rampMid = new Vector3(stairX, totalRise * 0.5f, (rampStartZ + topZ) * 0.5f);
            Vector3 normal = new Vector3(0f, Mathf.Cos(rampAngle), -Mathf.Sin(rampAngle));
            Quaternion rampRot = Quaternion.Euler(-rampAngleDeg, 0f, 0f);
            float rampTopOffset = -0.02f; // 2 cm below the nosing line: keeps feet close to the treads
            float rampThickness = 0.20f;
            Vector3 rampCenter = rampMid + normal * (rampTopOffset - rampThickness * 0.5f) + Vector3.right * 0f;
            rampCenter.x = stairX;

            var rampGO = new GameObject("Stair_RampCollider");
            rampGO.transform.SetParent(colliders, false);
            rampGO.transform.position = rampCenter;
            rampGO.transform.rotation = rampRot;
            var rampBox = rampGO.AddComponent<BoxCollider>();
            rampBox.size = new Vector3(stairW, rampThickness, rampLen);

            // Sloped timber stringer along the open (west) side.
            Vector3 stringerCenter = rampMid + normal * (-0.10f);
            stringerCenter.x = westX - 0.055f;
            OrphanageGeometry.WorldBox(treads, "Stringer_West", stringerCenter,
                new Vector3(0.11f, 0.26f, rampLen + 0.04f), mats.TrimDark, false, rampRot);

            // Handrail along the flight.
            Vector3 handrailCenter = rampMid + normal * 0.90f;
            handrailCenter.x = westX;
            OrphanageGeometry.WorldBox(balustrade, "Stair_Handrail", handrailCenter,
                new Vector3(0.085f, 0.075f, rampLen + 0.02f), mats.TrimMahogany, false, rampRot);

            // Balusters on the flight.
            int stairBalusters = 38;
            for (int k = 0; k <= stairBalusters; k++)
            {
                float z = Mathf.Lerp(rampStartZ + 0.10f, topZ - 0.10f, k / (float)stairBalusters);
                float lineY = (z - rampStartZ) / rampRun * totalRise;
                OrphanageGeometry.WorldBox(balustrade, "Stair_Baluster_" + k.ToString("00"),
                    new Vector3(westX, lineY + 0.385f, z), new Vector3(0.05f, 0.99f, 0.05f), mats.TrimDark);
                OrphanageGeometry.WorldBox(balustrade, "Stair_BalusterCollar_" + k.ToString("00"),
                    new Vector3(westX, lineY + 0.30f, z), new Vector3(0.078f, 0.11f, 0.078f), mats.TrimMahogany);
            }

            // Sloped guard collider on the open side of the flight.
            Vector3 guardCenter = rampMid + normal * (rampTopOffset + 0.54f);
            guardCenter.x = westX - 0.05f;
            OrphanageGeometry.ColliderBox(colliders, "Stair_GuardCollider", guardCenter,
                new Vector3(0.10f, 1.08f, rampLen + 0.04f), rampRot);

            // Newel posts.
            AddNewel(balustrade, "Newel_Stair_Bottom", westX, rampStartZ - 0.08f, 0f, 1.22f, true);
            AddNewel(balustrade, "Newel_Stair_Top", westX - 0.025f, OrphanageLayout.LandingMinZ - 0.05f, 3.85f, 5.14f, false);

            // Upper landing balustrade: west side (along the open stairwell) and north side.
            float landingTopRail = 3.85f + 0.95f; // 4.80
            float landingMinZ = LandingMinZ;
            float landingMaxZ = LandingMaxZ;
            float landingCenterZ = (landingMinZ + landingMaxZ) * 0.5f;

            // West side.
            OrphanageGeometry.WorldBox(balustrade, "Landing_Handrail_West", new Vector3(westX, landingTopRail, landingCenterZ),
                new Vector3(0.085f, 0.075f, 1.60f), mats.TrimMahogany);
            OrphanageGeometry.WorldBox(balustrade, "Landing_BaseRail_West", new Vector3(westX, 3.93f, landingCenterZ),
                new Vector3(0.07f, 0.07f, 1.50f), mats.TrimDark);
            for (int k = 0; k <= 10; k++)
            {
                float z = Mathf.Lerp(landingMinZ + 0.10f, landingMaxZ - 0.10f, k / 10f);
                OrphanageGeometry.WorldBox(balustrade, "Landing_Baluster_West_" + k.ToString("00"),
                    new Vector3(westX, 4.34f, z), new Vector3(0.048f, 0.88f, 0.048f), mats.TrimDark);
                OrphanageGeometry.WorldBox(balustrade, "Landing_Collar_West_" + k.ToString("00"),
                    new Vector3(westX, 4.14f, z), new Vector3(0.074f, 0.10f, 0.074f), mats.TrimMahogany);
            }
            OrphanageGeometry.ColliderBox(colliders, "Landing_GuardCollider_West",
                new Vector3(westX - 0.045f, 4.39f, landingCenterZ), new Vector3(0.09f, 1.08f, 1.62f));

            // North side.
            float landingMidX = (westX + OrphanageLayout.StairEastX) * 0.5f;
            OrphanageGeometry.WorldBox(balustrade, "Landing_Handrail_North", new Vector3(landingMidX, landingTopRail, landingMaxZ),
                new Vector3(1.60f, 0.075f, 0.085f), mats.TrimMahogany);
            OrphanageGeometry.WorldBox(balustrade, "Landing_BaseRail_North", new Vector3(landingMidX, 3.93f, landingMaxZ),
                new Vector3(1.50f, 0.07f, 0.07f), mats.TrimDark);
            for (int k = 0; k <= 10; k++)
            {
                float x = Mathf.Lerp(westX + 0.10f, OrphanageLayout.StairEastX - 0.10f, k / 10f);
                OrphanageGeometry.WorldBox(balustrade, "Landing_Baluster_North_" + k.ToString("00"),
                    new Vector3(x, 4.34f, landingMaxZ), new Vector3(0.048f, 0.88f, 0.048f), mats.TrimDark);
                OrphanageGeometry.WorldBox(balustrade, "Landing_Collar_North_" + k.ToString("00"),
                    new Vector3(x, 4.14f, landingMaxZ), new Vector3(0.074f, 0.10f, 0.074f), mats.TrimMahogany);
            }
            OrphanageGeometry.ColliderBox(colliders, "Landing_GuardCollider_North",
                new Vector3(landingMidX, 4.39f, landingMaxZ + 0.045f), new Vector3(1.62f, 1.08f, 0.09f));

            AddNewel(balustrade, "Newel_Landing_NorthWest", westX - 0.025f, landingMaxZ + 0.03f, 3.85f, 5.14f, false);
            // Small half newel where the north rail meets the wall.
            OrphanageGeometry.WorldBox(balustrade, "Newel_Landing_NorthWall",
                new Vector3(OrphanageLayout.StairEastX - 0.045f, 4.43f, landingMaxZ), new Vector3(0.11f, 1.16f, 0.13f), mats.TrimDark);
            OrphanageGeometry.WorldBox(balustrade, "Newel_Landing_NorthWall_Cap",
                new Vector3(OrphanageLayout.StairEastX - 0.045f, 5.035f, landingMaxZ), new Vector3(0.15f, 0.055f, 0.17f), mats.TrimMahogany);
        }

        void AddNewel(Transform parent, string name, float x, float z, float baseY, float topY, bool collider)
        {
            Transform g = Group(parent, name);
            OrphanageGeometry.WorldBox(g, "Post", new Vector3(x, (baseY + topY) * 0.5f, z),
                new Vector3(0.15f, topY - baseY, 0.15f), mats.TrimDark, collider);
            OrphanageGeometry.WorldBox(g, "BaseBlock", new Vector3(x, baseY + 0.10f, z),
                new Vector3(0.18f, 0.20f, 0.18f), mats.TrimDark);
            OrphanageGeometry.WorldBox(g, "Cap", new Vector3(x, topY + 0.0275f, z),
                new Vector3(0.195f, 0.055f, 0.195f), mats.TrimMahogany);
            OrphanageGeometry.Knob(g, "Finial", new Vector3(x, topY + 0.105f, z), 0.13f, mats.TrimMahogany);
        }

        // ---- Main Hall finishes ------------------------------------------------

        void DressMainHall()
        {
            var faces = new[]
            {
                new FaceDressing("Finish_MainHall_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness, 1, OrphanageLayout.HallMinX, OrphanageLayout.HallMaxX,
                    TallAt(OrphanageLayout.HallSouthNorthWindowX)),
                new FaceDressing("Finish_MainHall_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness, -1, OrphanageLayout.HallMinX, OrphanageLayout.HallMaxX,
                    TallAt(OrphanageLayout.HallSouthNorthWindowX)),
                new FaceDressing("Finish_MainHall_WestWall", WallAxis.Z, ExteriorWestWallCenterX, ExteriorThickness, 1, OrphanageLayout.HallMinZ, OrphanageLayout.HallMaxZ,
                    TallAt(-OrphanageLayout.HallWestWindowZ), MainEntranceOpening(), TallAt(OrphanageLayout.HallWestWindowZ)),
                new FaceDressing("Finish_MainHall_EastWall", WallAxis.Z, CenterWallX, CenterWallThickness, -1, OrphanageLayout.HallMinZ, OrphanageLayout.HallMaxZ,
                    new WallOpening(-MainOpeningHalfWidth, MainOpeningHalfWidth, 0f, MainOpeningHeight),
                    new WallOpening(LandingOpeningMinZ, LandingOpeningMaxZ, UpperFloorY, UpperFloorY + LandingOpeningHeight))
            };
            DressFaces(mainHall, 0f, OrphanageLayout.CeilingY, faces,
                mats.HallDamask, mats.TrimDark, mats.TrimDark, 1.18f, true, 0.95f);

            // Dark timber beams across the tall hall ceiling, spaced with the longer hall.
            float hallCenterX = (OrphanageLayout.HallMinX + OrphanageLayout.HallMaxX) * 0.5f;
            float hallLenX = OrphanageLayout.HallMaxX - OrphanageLayout.HallMinX;
            float hallLenZ = OrphanageLayout.HallMaxZ - OrphanageLayout.HallMinZ;
            foreach (float t in new[] { -0.25f, 0f, 0.25f })
            {
                float z = t * hallLenZ;
                OrphanageGeometry.WorldBox(mainHall, "Ceiling_Beam_Cross_" + z.ToString("F1"),
                    new Vector3(hallCenterX, 7.14f, z), new Vector3(hallLenX, 0.22f, 0.20f), mats.TrimDark);
            }
            OrphanageGeometry.WorldBox(mainHall, "Ceiling_Beam_Longitudinal",
                new Vector3(hallCenterX, 7.11f, 0f), new Vector3(0.20f, 0.18f, hallLenZ), mats.TrimDark);
        }

        // ---- Ground-floor east wing -------------------------------------------

        void BuildGroundWing()
        {
            // Corridor finishes.
            var corridorFaces = new[]
            {
                new FaceDressing("Finish_GroundCorridor_SouthWall", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness, 1, EastWingMinX, InteriorXMax,
                    GroundDoorAt(GroundRoomDoorLeftX), GroundDoorAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_GroundCorridor_NorthWall", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness, -1, EastWingMinX, InteriorXMax,
                    GroundDoorAt(GroundRoomDoorLeftX), GroundDoorAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_GroundCorridor_WestEnd", WallAxis.Z, CenterWallX, CenterWallThickness, 1, -GroundCorridorHalfWidth, GroundCorridorHalfWidth,
                    new WallOpening(-MainOpeningHalfWidth, MainOpeningHalfWidth, 0f, MainOpeningHeight)),
                new FaceDressing("Finish_GroundCorridor_EastEnd", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, -GroundCorridorHalfWidth, GroundCorridorHalfWidth,
                    CorridorEndAt(0f, 0.90f))
            };
            DressFaces(groundCorridor, 0f, 3.60f, corridorFaces,
                mats.CorridorDamask, mats.TrimDark, mats.TrimDark, 1.00f, false, 0.90f);

            // Parlour (SW): red and gold wallpaper, dark panelled wainscot.
            Transform parlour = Group(groundRooms, OrphanageLayout.Parlour.Name);
            DressFaces(parlour, 0f, 3.60f, new[]
            {
                new FaceDressing("Finish_Parlour_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness, 1, Parlour.XMin, Parlour.XMax,
                    GroundSashAt(GroundRoomDoorLeftX)),
                new FaceDressing("Finish_Parlour_NorthWall", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness, -1, Parlour.XMin, Parlour.XMax,
                    GroundDoorAt(GroundRoomDoorLeftX)),
                new FaceDressing("Finish_Parlour_WestWall", WallAxis.Z, CenterWallX, CenterWallThickness, 1, Parlour.ZMin, Parlour.ZMax),
                new FaceDressing("Finish_Parlour_EastWall", WallAxis.Z, PartitionX, PartitionThickness, -1, Parlour.ZMin, Parlour.ZMax)
            }, mats.RedGold, mats.TrimDark, mats.TrimDark, 1.05f, false, 0.95f);

            // Refectory (SE): dark green damask wallpaper.
            Transform refectory = Group(groundRooms, OrphanageLayout.Refectory.Name);
            DressFaces(refectory, 0f, 3.60f, new[]
            {
                new FaceDressing("Finish_Refectory_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness, 1, Refectory.XMin, Refectory.XMax,
                    GroundSashAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_Refectory_NorthWall", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness, -1, Refectory.XMin, Refectory.XMax,
                    GroundDoorAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_Refectory_WestWall", WallAxis.Z, PartitionX, PartitionThickness, 1, Refectory.ZMin, Refectory.ZMax),
                new FaceDressing("Finish_Refectory_EastWall", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, Refectory.ZMin, Refectory.ZMax,
                    GroundSashAt(-OrphanageLayout.EastWindowZ))
            }, mats.DarkGreen, mats.TrimDark, mats.TrimDark, 1.05f, false, 0.95f);

            // Kitchen / Scullery (NW): light green wallpaper with painted cream joinery.
            Transform kitchen = Group(groundRooms, OrphanageLayout.Kitchen.Name);
            DressFaces(kitchen, 0f, 3.60f, new[]
            {
                new FaceDressing("Finish_Kitchen_SouthWall", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness, 1, Kitchen.XMin, Kitchen.XMax,
                    GroundDoorAt(GroundRoomDoorLeftX)),
                new FaceDressing("Finish_Kitchen_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness, -1, Kitchen.XMin, Kitchen.XMax,
                    GroundSashAt(GroundRoomDoorLeftX)),
                new FaceDressing("Finish_Kitchen_WestWall", WallAxis.Z, CenterWallX, CenterWallThickness, 1, Kitchen.ZMin, Kitchen.ZMax),
                new FaceDressing("Finish_Kitchen_EastWall", WallAxis.Z, PartitionX, PartitionThickness, -1, Kitchen.ZMin, Kitchen.ZMax)
            }, mats.LightGreen, mats.TrimCream, mats.TrimCream, 1.15f, false, 0.95f);

            // Washroom / Linen (NE): light blue wallpaper with taller painted dado.
            Transform washroom = Group(groundRooms, OrphanageLayout.Washroom.Name);
            DressFaces(washroom, 0f, 3.60f, new[]
            {
                new FaceDressing("Finish_Washroom_SouthWall", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness, 1, Washroom.XMin, Washroom.XMax,
                    GroundDoorAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_Washroom_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness, -1, Washroom.XMin, Washroom.XMax,
                    GroundSashAt(GroundRoomDoorRightX)),
                new FaceDressing("Finish_Washroom_WestWall", WallAxis.Z, PartitionX, PartitionThickness, 1, Washroom.ZMin, Washroom.ZMax),
                new FaceDressing("Finish_Washroom_EastWall", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, Washroom.ZMin, Washroom.ZMax,
                    GroundSashAt(OrphanageLayout.EastWindowZ))
            }, mats.LightBlue, mats.TrimCream, mats.TrimCream, 1.32f, false, 0.95f);

            // Cased opening and double doors between Main Hall and wider ground corridor.
            AddOpeningCasing(doorsRoot, "Opening_MainHallToGroundCorridor", WallAxis.Z, CenterWallX, CenterWallThickness,
                -MainOpeningHalfWidth, MainOpeningHalfWidth, 0f, MainOpeningHeight, 0.155f, 0.040f, 0.05f, 0.06f, mats.TrimDark);

            float leafW = MainOpeningHalfWidth - 0.08f; // 1.32 m per leaf
            float leafH = MainOpeningHeight - 0.06f - 0.012f;
            float hingeZ = leafW;
            Vector3 northOpen = new Vector3(1f, 0f, -0.025f).normalized;
            Vector3 southOpen = new Vector3(1f, 0f, 0.025f).normalized;
            GameObject hallDoorNorth = CreateHingedLeaf("MainHallDouble_North", new Vector3(EastWingMinX, 0.006f, hingeZ), Vector3.back, northOpen, leafW, leafH, true);
            GameObject hallDoorSouth = CreateHingedLeaf("MainHallDouble_South", new Vector3(EastWingMinX, 0.006f, -hingeZ), Vector3.forward, southOpen, leafW, leafH, true);
            PairDoors(hallDoorNorth, hallDoorSouth);

            // Room doors: wider 1.40 m openings, recentred on each room.
            var d = mats.TrimDark;
            float gDoorHalf = GroundDoorWidth * 0.5f;
            AddHingedDoor("Ground_Parlour", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness,
                GroundRoomDoorLeftX - gDoorHalf, GroundRoomDoorLeftX + gDoorHalf, 0f, GroundDoorHeight, -1, d);
            AddHingedDoor("Ground_Refectory", WallAxis.X, -GroundCorridorWallCenter, GroundCorridorWallThickness,
                GroundRoomDoorRightX - gDoorHalf, GroundRoomDoorRightX + gDoorHalf, 0f, GroundDoorHeight, -1, d);
            AddHingedDoor("Ground_Kitchen", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness,
                GroundRoomDoorLeftX - gDoorHalf, GroundRoomDoorLeftX + gDoorHalf, 0f, GroundDoorHeight, 1, d);
            AddHingedDoor("Ground_Washroom", WallAxis.X, GroundCorridorWallCenter, GroundCorridorWallThickness,
                GroundRoomDoorRightX - gDoorHalf, GroundRoomDoorRightX + gDoorHalf, 0f, GroundDoorHeight, 1, d);
        }

        // ---- Upper-floor east wing --------------------------------------------

        void BuildUpperWing()
        {
            float fy = UpperFloorY, h = UpperClearHeight;

            var corridorFaces = new[]
            {
                new FaceDressing("Finish_UpperCorridor_SouthWall", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness, 1, EastWingMinX, InteriorXMax,
                    UpperDoorAt(UpperRoomDoorLeftX), UpperDoorAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_UpperCorridor_NorthWall", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness, -1, EastWingMinX, InteriorXMax,
                    UpperDoorAt(UpperRoomDoorLeftX), UpperDoorAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_UpperCorridor_WestEnd", WallAxis.Z, CenterWallX, CenterWallThickness, 1, UpperCorridorMinZ, UpperCorridorMaxZ,
                    new WallOpening(LandingOpeningMinZ, LandingOpeningMaxZ, UpperFloorY, UpperFloorY + LandingOpeningHeight)),
                new FaceDressing("Finish_UpperCorridor_EastEnd", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, UpperCorridorMinZ, UpperCorridorMaxZ,
                    CorridorEndAt(UpperCorridorCenterZ, 4.75f))
            };
            DressFaces(upperCorridor, fy, h, corridorFaces,
                mats.CorridorDamask, mats.TrimDark, mats.TrimDark, 1.00f, false, 0.90f);

            // Infirmary (SW): light blue.
            Transform infirmary = Group(upperRooms, OrphanageLayout.Infirmary.Name);
            DressFaces(infirmary, fy, h, new[]
            {
                new FaceDressing("Finish_Infirmary_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness, 1, Infirmary.XMin, Infirmary.XMax,
                    UpperSashAt(UpperRoomDoorLeftX)),
                new FaceDressing("Finish_Infirmary_NorthWall", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness, -1, Infirmary.XMin, Infirmary.XMax,
                    UpperDoorAt(UpperRoomDoorLeftX)),
                new FaceDressing("Finish_Infirmary_WestWall", WallAxis.Z, CenterWallX, CenterWallThickness, 1, Infirmary.ZMin, Infirmary.ZMax),
                new FaceDressing("Finish_Infirmary_EastWall", WallAxis.Z, PartitionX, PartitionThickness, -1, Infirmary.ZMin, Infirmary.ZMax)
            }, mats.LightBlue, mats.TrimCream, mats.TrimCream, 1.10f, false, 0.95f);

            // Matron's Room (SE): red and gold.
            Transform matron = Group(upperRooms, OrphanageLayout.Matron.Name);
            DressFaces(matron, fy, h, new[]
            {
                new FaceDressing("Finish_Matron_SouthWall", WallAxis.X, ExteriorSouthWallCenterZ, ExteriorThickness, 1, Matron.XMin, Matron.XMax,
                    UpperSashAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_Matron_NorthWall", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness, -1, Matron.XMin, Matron.XMax,
                    UpperDoorAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_Matron_WestWall", WallAxis.Z, PartitionX, PartitionThickness, 1, Matron.ZMin, Matron.ZMax),
                new FaceDressing("Finish_Matron_EastWall", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, Matron.ZMin, Matron.ZMax,
                    UpperSashAt(-OrphanageLayout.EastWindowZ))
            }, mats.RedGold, mats.TrimDark, mats.TrimDark, 1.05f, false, 0.95f);

            // Girls' Dormitory (NW): multi-colour floral.
            Transform girls = Group(upperRooms, OrphanageLayout.GirlsDormitory.Name);
            DressFaces(girls, fy, h, new[]
            {
                new FaceDressing("Finish_Girls_SouthWall", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness, 1, GirlsDormitory.XMin, GirlsDormitory.XMax,
                    UpperDoorAt(UpperRoomDoorLeftX)),
                new FaceDressing("Finish_Girls_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness, -1, GirlsDormitory.XMin, GirlsDormitory.XMax,
                    UpperSashAt(UpperRoomDoorLeftX)),
                new FaceDressing("Finish_Girls_WestWall", WallAxis.Z, CenterWallX, CenterWallThickness, 1, GirlsDormitory.ZMin, GirlsDormitory.ZMax),
                new FaceDressing("Finish_Girls_EastWall", WallAxis.Z, PartitionX, PartitionThickness, -1, GirlsDormitory.ZMin, GirlsDormitory.ZMax)
            }, mats.MultiColor, mats.TrimDark, mats.TrimDark, 1.05f, false, 0.95f);

            // Boys' Dormitory (NE): dark green.
            Transform boys = Group(upperRooms, OrphanageLayout.BoysDormitory.Name);
            DressFaces(boys, fy, h, new[]
            {
                new FaceDressing("Finish_Boys_SouthWall", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness, 1, BoysDormitory.XMin, BoysDormitory.XMax,
                    UpperDoorAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_Boys_NorthWall", WallAxis.X, ExteriorNorthWallCenterZ, ExteriorThickness, -1, BoysDormitory.XMin, BoysDormitory.XMax,
                    UpperSashAt(UpperRoomDoorRightX)),
                new FaceDressing("Finish_Boys_WestWall", WallAxis.Z, PartitionX, PartitionThickness, 1, BoysDormitory.ZMin, BoysDormitory.ZMax),
                new FaceDressing("Finish_Boys_EastWall", WallAxis.Z, ExteriorEastWallCenterX, ExteriorThickness, -1, BoysDormitory.ZMin, BoysDormitory.ZMax,
                    UpperSashAt(OrphanageLayout.EastWindowZ))
            }, mats.DarkGreen, mats.TrimDark, mats.TrimDark, 1.05f, false, 0.95f);

            // Cased opening from the landing into the wider upper corridor (no leaf).
            AddOpeningCasing(doorsRoot, "Opening_UpperLandingToCorridor", WallAxis.Z, CenterWallX, CenterWallThickness,
                LandingOpeningMinZ, LandingOpeningMaxZ, UpperFloorY, UpperFloorY + LandingOpeningHeight,
                0.12f, 0.038f, JambWidth, HeadLiner, mats.TrimDark);

            var d = mats.TrimDark;
            float uDoorHalf = UpperRoomDoorWidth * 0.5f;
            AddHingedDoor("Upper_Infirmary", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness,
                UpperRoomDoorLeftX - uDoorHalf, UpperRoomDoorLeftX + uDoorHalf, fy, fy + UpperRoomDoorHeight, -1, d);
            AddHingedDoor("Upper_Matron", WallAxis.X, UpperSouthWallCenterZ, UpperCorridorWallThickness,
                UpperRoomDoorRightX - uDoorHalf, UpperRoomDoorRightX + uDoorHalf, fy, fy + UpperRoomDoorHeight, -1, d);
            AddHingedDoor("Upper_Girls", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness,
                UpperRoomDoorLeftX - uDoorHalf, UpperRoomDoorLeftX + uDoorHalf, fy, fy + UpperRoomDoorHeight, 1, d);
            AddHingedDoor("Upper_Boys", WallAxis.X, UpperNorthWallCenterZ, UpperCorridorWallThickness,
                UpperRoomDoorRightX - uDoorHalf, UpperRoomDoorRightX + uDoorHalf, fy, fy + UpperRoomDoorHeight, 1, d);
        }

        // ---- Windows -----------------------------------------------------------

        void BuildWindows()
        {
            const float t = OrphanageLayout.ExteriorThickness;
            // Main Hall: reduced from 9 tall windows to 4 (one per south/north wall, two flanking
            // the grand entrance on the west wall) for an atmospheric Victorian lobby.
            AddWindow("Win_Hall_South", WallAxis.X, ExteriorSouthWallCenterZ, t,
                OrphanageLayout.HallSouthNorthWindowX - 0.8f, OrphanageLayout.HallSouthNorthWindowX + 0.8f, 1f, 5f, 1, 3, 6);
            AddWindow("Win_Hall_North", WallAxis.X, ExteriorNorthWallCenterZ, t,
                OrphanageLayout.HallSouthNorthWindowX - 0.8f, OrphanageLayout.HallSouthNorthWindowX + 0.8f, 1f, 5f, -1, 3, 6);
            AddWindow("Win_Hall_West_South", WallAxis.Z, ExteriorWestWallCenterX, t,
                -OrphanageLayout.HallWestWindowZ - 0.8f, -OrphanageLayout.HallWestWindowZ + 0.8f, 1f, 5f, 1, 3, 6);
            AddWindow("Win_Hall_West_North", WallAxis.Z, ExteriorWestWallCenterX, t,
                OrphanageLayout.HallWestWindowZ - 0.8f, OrphanageLayout.HallWestWindowZ + 0.8f, 1f, 5f, 1, 3, 6);

            // Ground-floor rooms.
            AddSashWindow("Win_Parlour_South", WallAxis.X, ExteriorSouthWallCenterZ, GroundRoomDoorLeftX, 0.90f, 1);
            AddSashWindow("Win_Refectory_South", WallAxis.X, ExteriorSouthWallCenterZ, GroundRoomDoorRightX, 0.90f, 1);
            AddSashWindow("Win_Kitchen_North", WallAxis.X, ExteriorNorthWallCenterZ, GroundRoomDoorLeftX, 0.90f, -1);
            AddSashWindow("Win_Washroom_North", WallAxis.X, ExteriorNorthWallCenterZ, GroundRoomDoorRightX, 0.90f, -1);
            AddSashWindow("Win_Refectory_East", WallAxis.Z, ExteriorEastWallCenterX, -OrphanageLayout.EastWindowZ, 0.90f, -1);
            AddSashWindow("Win_Washroom_East", WallAxis.Z, ExteriorEastWallCenterX, OrphanageLayout.EastWindowZ, 0.90f, -1);
            AddWindow("Win_GroundCorridor_End", WallAxis.Z, ExteriorEastWallCenterX, t, -0.60f, 0.60f, 0.90f, 2.90f, -1, 2, 4);

            // Upper-floor rooms.
            AddSashWindow("Win_Infirmary_South", WallAxis.X, ExteriorSouthWallCenterZ, UpperRoomDoorLeftX, 4.75f, 1);
            AddSashWindow("Win_Matron_South", WallAxis.X, ExteriorSouthWallCenterZ, UpperRoomDoorRightX, 4.75f, 1);
            AddSashWindow("Win_Girls_North", WallAxis.X, ExteriorNorthWallCenterZ, UpperRoomDoorLeftX, 4.75f, -1);
            AddSashWindow("Win_Boys_North", WallAxis.X, ExteriorNorthWallCenterZ, UpperRoomDoorRightX, 4.75f, -1);
            AddSashWindow("Win_Matron_East", WallAxis.Z, ExteriorEastWallCenterX, -OrphanageLayout.EastWindowZ, 4.75f, -1);
            AddSashWindow("Win_Boys_East", WallAxis.Z, ExteriorEastWallCenterX, OrphanageLayout.EastWindowZ, 4.75f, -1);
            AddWindow("Win_UpperCorridor_End", WallAxis.Z, ExteriorEastWallCenterX, t,
                UpperCorridorCenterZ - 0.6f, UpperCorridorCenterZ + 0.6f, 4.75f, 6.75f, -1, 2, 4);
        }

        void AddSashWindow(string name, WallAxis axis, float wallCenter, float uCenter, float sillY, int roomSideSign)
        {
            float half = OrphanageLayout.SashWindowWidth * 0.5f;
            AddWindow(name, axis, wallCenter, OrphanageLayout.ExteriorThickness, uCenter - half, uCenter + half,
                sillY, sillY + OrphanageLayout.SashWindowHeight, roomSideSign, 2, 4);
        }
    }
}

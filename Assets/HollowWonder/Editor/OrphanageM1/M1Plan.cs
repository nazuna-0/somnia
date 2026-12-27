using System.Collections.Generic;
using UnityEngine;

namespace HollowWonder.OrphanageM1
{
    /// <summary>An opening (door, cased arch, window) cut into a wall run.</summary>
    public class OpenDef
    {
        public string Id;
        public string Kind;   // "Door", "Arch", "Window", "WindowInt"
        public string Swing;  // "+" or "-" (only for Door): leaf swings to prefab-local -Z / +Z
        public float A0, A1;  // extents along the wall run
        public float Bottom, Top; // relative to the storey floor level

        public float Center => (A0 + A1) * 0.5f;
        public float Width => A1 - A0;
        public float Height => Top - Bottom;
    }

    /// <summary>A straight wall run with two leaves (negative / positive side of its thickness axis).</summary>
    public class WallDef
    {
        public string Name;
        public int Floor;          // 0 = ground, 1 = upper
        public bool AlongX;        // true: run along X at Z in [C0,C1]; false: run along Z at X in [C0,C1]
        public float A0, A1;       // run extents (X if AlongX, else Z)
        public float C0, C1;       // thickness extents (Z if AlongX, else X)
        public string MatNeg;      // material key for the negative-side leaf (south / west)
        public string MatPos;      // material key for the positive-side leaf (north / east)
        public bool WainNeg;       // wainscot cladding on the negative-side face (lobby / hallway zones only)
        public bool WainPos;
        public readonly List<OpenDef> Openings = new List<OpenDef>();

        public float Y0 => M1Plan.FloorY(Floor);
        public float Y1 => M1Plan.FloorY(Floor) + M1Plan.ClearHeight(Floor);

        public OpenDef Add(string id, string kind, float a0, float a1, float bottom, float top, string swing = "")
        {
            var o = new OpenDef { Id = id, Kind = kind, A0 = a0, A1 = a1, Bottom = bottom, Top = top, Swing = swing };
            Openings.Add(o);
            return o;
        }
    }

    /// <summary>A room / circulation area definition used by the validator and the report.</summary>
    public class RoomDef
    {
        public string Id;
        public string Label;
        public int Floor;
        public string Zone;     // "Lobby", "Hall", "Stairhall", "Room"
        public bool IsHall;     // lobby or hallway (wainscot zone)
        public readonly List<Rect> Parts = new List<Rect>(); // Rect(x, z, width, depth)

        public RoomDef Part(float x, float z, float w, float d)
        {
            Parts.Add(new Rect(x, z, w, d));
            return this;
        }
    }

    /// <summary>
    /// Single source of truth for the Milestone 1 layout of SCENE1 (two-storey Victorian orphanage).
    /// Coordinates: X = west(0) -> east(34), Z = south(0) -> north(19), metres.
    /// Milestone 1 adjustment pass: double-height lobby void + balcony, grand lobby staircase,
    /// slightly wider hallways, larger lobby windows. All other rooms keep their arrangement.
    /// </summary>
    public static class M1Plan
    {
        public const float Width = 34.0f;
        public const float Depth = 19.0f;
        public const float Ext = 0.45f;
        public const float T = 0.22f;

        public const float GF = 0.0f;       // ground floor level
        public const float UF = 3.75f;      // upper floor level
        public const float ClearG = 3.40f;  // ground clear height
        public const float ClearU = 3.20f;  // upper clear height
        public const float GroundCeil = GF + ClearG;      // 3.40
        public const float UpperCeil = UF + ClearU;       // 6.95
        public const float SlabTopG = GF;                 // 0.00
        public const float SlabBotG = GF - 0.35f;         // -0.35
        public const float SlabTopU = UF;                 // 3.75
        public const float SlabBotU = UF - 0.33f;         // 3.42
        public const float RoofBot = UpperCeil + 0.02f;   // 6.97
        public const float RoofTop = RoofBot + 0.33f;     // 7.30

        public const float DoorW = 1.20f;
        public const float DoorH = 2.40f;
        public const float EntranceW = 1.44f;
        public const float EntranceH = 2.80f;
        public const float ArchW = 1.20f;
        public const float ArchH = 2.40f;
        public const float StairArchW = 1.50f;
        public const float StairArchH = 2.60f;

        // Standard (non-lobby) windows: unchanged size / placement.
        public const float WinW = 0.88f;
        public const float WinH = 2.08f;
        public const float WinSill = 0.82f;
        public const float WinTop = WinSill + WinH; // 2.90
        public const float WinInteriorW = 0.54f;
        public const float WinInteriorH = 1.24f;
        public const float WinInteriorSill = 1.80f;
        public const float WinInteriorTop = WinInteriorSill + WinInteriorH; // 3.04

        // Grand lobby windows: taller and wider, using the imported wooden window frame.
        public const float LobbyWinW = 1.40f;
        public const float LobbyWinH = 2.75f;
        public const float LobbyWinSill = 0.35f;
        public const float LobbyWinTop = LobbyWinSill + LobbyWinH; // 3.10

        // Lobby footprint (slightly enlarged eastwards) and double-height void above it.
        public const float LobbyX1 = 10.20f;            // lobby interior X[0..10.20]
        public const float HoleX0 = 7.10f;              // upper-floor void / double-height opening
        public const float HoleX1 = 10.20f;
        public const float HoleZ0 = 5.00f;
        public const float HoleZ1 = 15.60f;
        public const float HoleW = HoleX1 - HoleX0;     // 3.10
        public const float HoleD = HoleZ1 - HoleZ0;     // 10.60

        // Grand lobby staircase: imported modular straight flight, uniformly scaled 1.25 in Y/Z
        // (rise 3.0 -> 3.75 m, run 4.764 -> 5.955 m) and widened 1.5x in X (~2.17 m wide).
        // It rises from the lobby floor at StairFootZ up to the south balcony edge at HoleZ0.
        public const float StairCenterX = 8.95f;
        public const float StairScale = 1.25f;
        public const float StairWidthScale = 1.5f;
        public const float StairAssetWidth = 1.156f;    // source X span at scale 1
        public const float StairAssetRun = 4.764f;      // source Z span at scale 1
        public const float StairAssetRise = 3.0f;       // source tread-top height at scale 1
        public static float StairScaleX => StairScale * StairWidthScale; // 1.875
        public static float StairScaleY => StairScale;                   // 1.25
        public static float StairScaleZ => StairScale;                   // 1.25
        public static float StairWidth => StairAssetWidth * StairScaleX; // 2.1675
        public static float StairRun => StairAssetRun * StairScaleZ;     // 5.955
        public static float StairTopZ => HoleZ0;                         // 5.000
        public static float StairFootZ => HoleZ0 + StairRun;             // 10.955
        public static float StairMinX => StairCenterX - StairWidth * 0.5f;
        public static float StairMaxX => StairCenterX + StairWidth * 0.5f;

        // Imported asset metric sizes (source units at prefab scale 1).
        public const float DoorAssetWidth = 269.835f;   // legacy reference (old door); new door is measured at runtime
        public const float DoorAssetHeight = 531.015f;
        public const float WindowScale = 1.55f;
        public const float WindowInteriorScale = 0.90f;

        public static readonly List<WallDef> Walls = new List<WallDef>();
        public static readonly List<RoomDef> Rooms = new List<RoomDef>();

        public static float FloorY(int floor) => floor == 0 ? GF : UF;
        public static float ClearHeight(int floor) => floor == 0 ? ClearG : ClearU;
        public static float CeilY(int floor) => FloorY(floor) + ClearHeight(floor);

        static M1Plan()
        {
            BuildGroundWalls();
            BuildUpperWalls();
            BuildRooms();
        }

        // ---------------------------------------------------------------- helpers
        static WallDef W(string name, int floor, bool alongX, float a0, float a1, float c0, float c1,
            string matNeg, string matPos, bool wainNeg = false, bool wainPos = false)
        {
            var w = new WallDef
            {
                Name = name, Floor = floor, AlongX = alongX, A0 = a0, A1 = a1, C0 = c0, C1 = c1,
                MatNeg = matNeg, MatPos = matPos, WainNeg = wainNeg, WainPos = wainPos
            };
            Walls.Add(w);
            return w;
        }

        static void Win(WallDef w, string id, float center, float width, float sill, float top)
        {
            w.Add(id, "Window", center - width * 0.5f, center + width * 0.5f, sill, top);
        }

        static void LobbyWin(WallDef w, string id, float center)
        {
            Win(w, id, center, LobbyWinW, LobbyWinSill, LobbyWinTop);
        }

        static void WinInt(WallDef w, string id, float center, float width, float sill, float top)
        {
            w.Add(id, "WindowInt", center - width * 0.5f, center + width * 0.5f, sill, top);
        }

        static void Door(WallDef w, string id, float center, float width, float height, string swing)
        {
            w.Add(id, "Door", center - width * 0.5f, center + width * 0.5f, 0f, height, swing);
        }

        static void Arch(WallDef w, string id, float center, float width, float height)
        {
            w.Add(id, "Arch", center - width * 0.5f, center + width * 0.5f, 0f, height);
        }

        // ---------------------------------------------------------------- ground floor
        static void BuildGroundWalls()
        {
            const int F = 0;

            // Exterior walls
            var west = W("G_Ext_West", F, false, -Ext, Depth + Ext, -Ext, 0f, "Ext", "Lobby", false, true);
            Door(west, "Entrance", 9.80f, EntranceW, EntranceH, "-");
            LobbyWin(west, "Lobby_W1", 17.0f);
            LobbyWin(west, "Lobby_W2", 14.6f);
            LobbyWin(west, "Lobby_W3", 12.2f);
            LobbyWin(west, "Lobby_W4", 7.0f);
            LobbyWin(west, "Lobby_W5", 4.6f);
            LobbyWin(west, "Lobby_W6", 2.2f);

            W("G_Ext_East", F, false, -Ext, Depth + Ext, Width, Width + Ext, "Rough", "Ext");

            var southLobby = W("G_Ext_South_Lobby", F, true, 0f, LobbyX1, -Ext, 0f, "Ext", "Lobby", false, true);
            LobbyWin(southLobby, "Lobby_S", 5.2f);
            var southLobbyHall = W("G_Ext_South_LobbyHall", F, true, LobbyX1, 14.64f, -Ext, 0f, "Ext", "HallPaper", false, true);
            var southLower = W("G_Ext_South_Lower", F, true, 14.64f, 20.32f, -Ext, 0f, "Ext", "Rough");
            Win(southLower, "Prep_S", 16.7f, WinW, WinSill, WinTop);
            var southPlay = W("G_Ext_South_Playroom", F, true, 20.32f, 27.50f, -Ext, 0f, "Ext", "Rough");
            Win(southPlay, "Playroom_S", 24.3f, WinW, WinSill, WinTop);
            W("G_Ext_South_Stairhall", F, true, 27.50f, Width, -Ext, 0f, "Ext", "Rough");

            var northLobby = W("G_Ext_North_Lobby", F, true, 0f, 10.42f, Depth, Depth + Ext, "Lobby", "Ext", true, false);
            LobbyWin(northLobby, "Lobby_N", 5.0f);
            W("G_Ext_North_Office", F, true, 10.42f, 17.32f, Depth, Depth + Ext, "Rough", "Ext");
            var northHall = W("G_Ext_North_UpperHall", F, true, 17.32f, 27.50f, Depth, Depth + Ext, "HallPaper", "Ext", true, false);
            Win(northHall, "UpperHall_N", 23.8f, WinW, WinSill, WinTop);
            W("G_Ext_North_Stairhall", F, true, 27.50f, Width, Depth, Depth + Ext, "Rough", "Ext");

            // Lobby / central hallway dividing wall (lobby X0..10.20, central hallway X10.42..14.42).
            // The lobby/hall swing door sits north of the grand staircase foot.
            var lobbyHallA = W("G_W_LobbyHall_A", F, false, 0f, 13.78f, 10.20f, 10.42f, "Lobby", "HallPaper", true, true);
            Door(lobbyHallA, "LobbyHall", 12.60f, DoorW, DoorH, "+");
            W("G_W_LobbyHall_B", F, false, 13.78f, 19.0f, 10.20f, 10.42f, "Lobby", "Rough", true, false);

            // Central hallway north wall (office south wall) with the office door.
            var hallNorth = W("G_W_HallNorth", F, true, 10.42f, 14.42f, 13.78f, 14.00f, "HallPaper", "Rough", true, false);
            Door(hallNorth, "Office", 12.42f, DoorW, DoorH, "-");

            // Office leg walls
            W("G_W_OfficeLegWest", F, false, 10.55f, 14.00f, 14.42f, 14.64f, "HallPaper", "Rough", true, false);
            W("G_W_OfficeLegSouth", F, true, 14.42f, 17.32f, 10.55f, 10.77f, "HallPaper", "Rough", true, false);
            W("G_W_OfficeEast", F, false, 10.55f, 19.0f, 17.10f, 17.32f, "Rough", "HallPaper", false, true);

            // Cross passage south wall (north wall of washroom / prep room).
            var crossSouthW = W("G_W_CrossSouth_West", F, true, 14.42f, 20.10f, 6.90f, 7.12f, "Rough", "HallPaper", false, true);
            Door(crossSouthW, "Prep_North", 18.20f, DoorW, DoorH, "+");
            W("G_W_CrossSouth_East", F, true, 20.32f, 27.28f, 7.20f, 7.42f, "Rough", "Rough");

            // Washroom / prep room west wall
            var lowerWest = W("G_W_LowerWest", F, false, 0f, 7.12f, 14.42f, 14.64f, "HallPaper", "Rough", true, false);
            Door(lowerWest, "Prep_West", 3.40f, DoorW, DoorH, "-");

            // Wall between lower-middle / passage and Playroom / Dormitory
            var eastSouth = W("G_W_EastRooms_South", F, false, 0f, 7.42f, 20.10f, 20.32f, "Rough", "Rough");
            Door(eastSouth, "Playroom", 3.60f, DoorW, DoorH, "-");
            var eastNorth = W("G_W_EastRooms_North", F, false, 7.42f, 14.60f, 20.10f, 20.32f, "HallPaper", "Rough", true, false);
            Door(eastNorth, "Dormitory", 10.60f, DoorW, DoorH, "-");

            // Dormitory north wall (against Upper Hallway) with borrowed-light interior window
            var dormNorth = W("G_W_DormNorth", F, true, 20.10f, 27.28f, 14.60f, 14.82f, "Rough", "HallPaper", false, true);
            WinInt(dormNorth, "Dormitory_N_Interior", 22.20f, WinInteriorW, WinInteriorSill, WinInteriorTop);

            // Stairhall west wall with cased opening from Upper Hallway
            var stairWall = W("G_W_Stairhall", F, false, 0f, 19.0f, 27.28f, 27.50f, "Rough", "Rough");
            Arch(stairWall, "Arch_Stairhall", 17.40f, StairArchW, StairArchH);
        }

        // ---------------------------------------------------------------- upper floor
        static void BuildUpperWalls()
        {
            const int F = 1;

            // Exterior walls
            var west = W("U_Ext_West", F, false, -Ext, Depth + Ext, -Ext, 0f, "Ext", "Rough");
            Win(west, "Dorm_W1", 16.1f, WinW, WinSill, WinTop);
            Win(west, "Dorm_W2", 11.7f, WinW, WinSill, WinTop);
            Win(west, "Alice_W", 7.0f, WinW, WinSill, WinTop);

            W("U_Ext_East", F, false, -Ext, Depth + Ext, Width, Width + Ext, "Rough", "Ext");

            var south = W("U_Ext_South", F, true, 0f, Width, -Ext, 0f, "Ext", "Rough");
            Win(south, "SWRoom_S", 4.8f, WinW, WinSill, WinTop);
            Win(south, "BlockBL_S", 15.0f, WinW, WinSill, WinTop);
            Win(south, "BlockBR_S", 20.9f, WinW, WinSill, WinTop);
            Win(south, "Stairhall_S", 28.8f, WinW, WinSill, WinTop);

            W("U_Ext_North_West", F, true, 0f, 5.60f, Depth, Depth + Ext, "Rough", "Ext");
            W("U_Ext_North_Hall", F, true, 5.60f, Width, Depth, Depth + Ext, "HallPaper", "Ext", true, false);

            // West column rooms. The Big Dormitory is trimmed on its east side so the double-height
            // lobby void can rise through both storeys; the upper hallway becomes a balcony gallery.
            var dormEast = W("U_W_DormEast", F, false, 9.20f, 19.0f, 5.60f, 5.82f, "Rough", "HallPaper", false, true);
            Door(dormEast, "Upper_Dormitory", 17.50f, DoorW, DoorH, "-");

            W("U_W_DormSouth", F, true, 0f, 5.82f, 9.00f, 9.20f, "Rough", "Rough");

            var aliceEast = W("U_W_AliceEast", F, false, 5.00f, 9.00f, 5.60f, 5.82f, "Rough", "HallPaper", false, true);
            Door(aliceEast, "Upper_Alice", 7.10f, DoorW, DoorH, "-");

            W("U_W_BottomLeftNorth_A", F, true, 0f, 5.60f, 4.80f, 5.00f, "Rough", "Rough");
            W("U_W_BottomLeftNorth_B", F, true, 5.60f, 7.60f, 4.80f, 5.00f, "Rough", "HallPaper", false, true);

            var bottomLeftEast = W("U_W_BottomLeftEast", F, false, 0f, 5.00f, 7.60f, 7.80f, "Rough", "HallPaper", false, true);
            Door(bottomLeftEast, "Upper_SWRoom", 2.40f, DoorW, DoorH, "+");

            // Central 2x2 block (west wall moved 0.60 m east to widen the balcony-side hallway).
            var blockWest = W("U_W_BlockWest", F, false, 0f, 15.52f, 11.80f, 12.02f, "HallPaper", "Rough", true, false);
            Door(blockWest, "Upper_BlockBL", 4.60f, DoorW, DoorH, "-");
            var blockEast = W("U_W_BlockEast", F, false, 0f, 15.52f, 24.48f, 24.70f, "Rough", "Rough");
            Door(blockEast, "Upper_BlockBR", 4.40f, DoorW, DoorH, "+");

            var blockNorth = W("U_W_BlockNorth", F, true, 11.80f, 24.70f, 15.30f, 15.52f, "Rough", "HallPaper", false, true);
            Door(blockNorth, "Upper_BlockTL", 13.40f, DoorW, DoorH, "+");
            Door(blockNorth, "Upper_BlockTR", 19.40f, DoorW, DoorH, "+");

            W("U_W_BlockMidZ_W", F, true, 12.02f, 17.28f, 8.90f, 9.12f, "Rough", "Rough");
            W("U_W_BlockMidZ_E", F, true, 17.50f, 24.48f, 8.90f, 9.12f, "Rough", "Rough");
            W("U_W_BlockMidX", F, false, 0f, 15.52f, 17.28f, 17.50f, "Rough", "Rough");
        }

        // ---------------------------------------------------------------- rooms
        static RoomDef R(string id, string label, int floor, string zone, bool isHall)
        {
            var r = new RoomDef { Id = id, Label = label, Floor = floor, Zone = zone, IsHall = isHall };
            Rooms.Add(r);
            return r;
        }

        static void BuildRooms()
        {
            // Ground floor
            R("G_Lobby", "Common Room / Lobby (double-height)", 0, "Lobby", true).Part(0f, 0f, LobbyX1, 19.0f);
            R("G_CentralHall", "Central Hallway", 0, "Hall", true).Part(10.42f, 0f, 4.00f, 13.78f);
            R("G_CrossPassage", "Cross Passage", 0, "Hall", true).Part(14.42f, 7.12f, 5.68f, 3.43f);
            R("G_NorthPassage", "North Passage", 0, "Hall", true).Part(17.32f, 10.55f, 2.78f, 4.27f);
            R("G_Office", "Dr. Bumby's Office (L-shaped)", 0, "Room", false)
                .Part(10.42f, 14.00f, 6.68f, 5.00f)
                .Part(14.64f, 10.77f, 2.46f, 3.23f);
            R("G_Dormitory", "Dormitory", 0, "Room", false).Part(20.32f, 7.42f, 6.96f, 7.18f);
            R("G_Playroom", "Playroom / Study", 0, "Room", false).Part(20.32f, 0f, 6.96f, 7.20f);
            R("G_Washroom", "Unlabelled Lower-Middle Room (Washroom / Prep Room)", 0, "Room", false).Part(14.64f, 0f, 5.46f, 6.90f);
            R("G_UpperHall", "Upper Hallway", 0, "Hall", true).Part(17.32f, 14.82f, 9.96f, 4.18f);
            R("G_Stairhall", "East Stairhall / Rear Hall", 0, "Stairhall", false).Part(27.50f, 0f, 6.50f, 19.0f);

            // Upper floor
            R("U_BigDorm", "Dormitory (north-west)", 1, "Room", false).Part(0f, 9.20f, 5.60f, 9.80f);
            R("U_Alice", "Alice's Room", 1, "Room", false).Part(0f, 5.00f, 5.60f, 4.00f);
            R("U_SWRoom", "Unlabelled South-West Room", 1, "Room", false).Part(0f, 0f, 7.60f, 4.80f);
            R("U_HallStrip", "Balcony Gallery + Hallway Strip", 1, "Hall", true)
                .Part(7.80f, 0f, 4.00f, 5.00f)        // south hall strip
                .Part(10.20f, 5.00f, 1.60f, 10.60f)   // east balcony overlooking lobby
                .Part(5.82f, 5.00f, 1.28f, 10.60f)    // west gallery in front of Alice's Room
                .Part(5.82f, 15.60f, 5.98f, 3.40f);   // north bridge
            R("U_TopHall", "Top Hallway", 1, "Hall", true).Part(11.80f, 15.52f, 22.20f, 3.48f);
            R("U_BlockTL", "Common Sleeping Quarters - Top Left", 1, "Room", false).Part(12.02f, 9.12f, 5.26f, 6.18f);
            R("U_BlockTR", "Common Sleeping Quarters - Top Right", 1, "Room", false).Part(17.50f, 9.12f, 6.98f, 6.18f);
            R("U_BlockBL", "Common Sleeping Quarters - Bottom Left", 1, "Room", false).Part(12.02f, 0f, 5.26f, 8.90f);
            R("U_BlockBR", "Common Sleeping Quarters - Bottom Right", 1, "Room", false).Part(17.50f, 0f, 6.98f, 8.90f);
            R("U_Stairhall", "East Stairhall / Rear Hall (upper)", 1, "Stairhall", false).Part(24.70f, 0f, 9.30f, 19.0f);
        }

        public static IEnumerable<OpenDef> AllOpenings(string kind = null)
        {
            foreach (WallDef w in Walls)
                foreach (OpenDef o in w.Openings)
                    if (kind == null || o.Kind == kind) yield return o;
        }

        public static int CountOpenings(string kind)
        {
            int n = 0;
            foreach (var o in AllOpenings(kind)) n++;
            return n;
        }

        public static bool IsLobbyWindow(OpenDef o)
        {
            return o.Kind == "Window" && o.Id != null && o.Id.StartsWith("Lobby_");
        }
    }
}

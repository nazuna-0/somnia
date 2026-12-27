using UnityEngine;

namespace HollowWonder.OrphanageEditor
{
    /// <summary>
    /// Single source of truth for Scene 1 (Victorian orphanage) dimensions.
    /// X runs east, Z runs north, Y is up. Ground FFL y=0, upper FFL y=3.85.
    /// </summary>
    public static class OrphanageLayout
    {
        public const string ScenePath = "Assets/Scenes/Scene1_Orphanage.unity";
        public const string RootFolder = "Assets/HollowWonder/Orphanage";
        public const string MaterialFolder = RootFolder + "/Materials";
        public const string GeneratedFolder = RootFolder + "/Generated";
        public const string AnimationsFolder = RootFolder + "/Animations";
        public const string MeshAssetPath = GeneratedFolder + "/OrphanageGeometry.asset";
        public const string AnimatorControllerPath = AnimationsFolder + "/AC_AliceLondon.controller";
        public const string IdleClipPath = AnimationsFolder + "/Alice_Idle_Pose.anim";
        public const string AliceModelPath = "Assets/Scene 1/assets/Alice London/Alice.DAE";
        public const string WalkAnimPath = "Assets/Scene 1/animation/Female Start Walking.fbx";
        public const string JogAnimPath = "Assets/Scene 1/animation/Jogging.fbx";
        public const string JumpAnimPath = "Assets/Scene 1/animation/Jump.fbx";

        // Overall footprint (slightly enlarged from the initial 24 x 16 m block so the rooms
        // and corridors feel less cramped while keeping the same room arrangement).
        public const float MinX = -12f, MaxX = 12.8f, MinZ = -8.9f, MaxZ = 8.9f;
        public const float ExteriorThickness = 0.40f;
        public const float InteriorXMin = -11.6f, InteriorXMax = 12.4f;
        public const float InteriorZMin = -8.5f, InteriorZMax = 8.5f;
        public const float ExteriorWestWallCenterX = -11.8f;
        public const float ExteriorEastWallCenterX = 12.6f;
        public const float ExteriorSouthWallCenterZ = -8.7f;
        public const float ExteriorNorthWallCenterZ = 8.7f;

        // Storey heights.
        public const float GroundFloorY = 0f;
        public const float GroundClearHeight = 3.60f;
        public const float UpperFloorY = 3.85f;
        public const float UpperClearHeight = 3.40f;
        public const float CeilingY = 7.25f;

        // Main Hall and the dividing wall between hall and east wing.
        public const float HallMinX = InteriorXMin;
        public const float HallMaxX = -0.12f;
        public const float HallMinZ = InteriorZMin;
        public const float HallMaxZ = InteriorZMax;
        public const float CenterWallX = 0f;
        public const float CenterWallThickness = 0.24f;
        public const float EastWingMinX = 0.12f;

        // Ground-floor east wing (corridor widened from 2.28 m to 3.00 m clear).
        public const float GroundCorridorHalfWidth = 1.50f; // clear 3.00 m
        public const float GroundCorridorWallCenter = 1.62f;
        public const float GroundCorridorWallThickness = 0.24f;
        public const float GroundCorridorRoomFace = 1.74f;
        public const float PartitionX = 6.00f;
        public const float PartitionThickness = 0.20f;
        public const float WestRoomsMaxX = 5.90f;
        public const float EastRoomsMinX = 6.10f;
        public const float GroundDoorWidth = 1.40f;
        public const float GroundDoorHeight = 2.20f;
        public const float GroundRoomDoorLeftX = 3.01f;  // centre of west rooms (0.12..5.90)
        public const float GroundRoomDoorRightX = 9.25f; // centre of east rooms (6.10..12.40)
        public const float MainOpeningHalfWidth = 1.40f; // clear 2.80 m double doors
        public const float MainOpeningHeight = 2.60f;
        public const float EastWindowZ = 5.10f;

        // Upper-floor east wing (corridor widened from 2.80 m to 3.20 m clear).
        public const float UpperCorridorMinZ = -1.10f;
        public const float UpperCorridorMaxZ = 2.10f;
        public const float UpperCorridorCenterZ = 0.50f;
        public const float UpperSouthWallCenterZ = -1.22f;
        public const float UpperNorthWallCenterZ = 2.22f;
        public const float UpperCorridorWallThickness = 0.24f;
        public const float UpperSouthRoomFaceZ = -1.34f;
        public const float UpperNorthRoomFaceZ = 2.34f;
        public const float UpperRoomDoorWidth = 1.40f;
        public const float UpperRoomDoorHeight = 2.20f;
        public const float UpperRoomDoorLeftX = 3.01f;
        public const float UpperRoomDoorRightX = 9.25f;
        public const float LandingOpeningMinZ = -0.30f;
        public const float LandingOpeningMaxZ = 1.30f;
        public const float LandingOpeningHeight = 2.40f;

        // Staircase (20 risers, 19 goings).
        public const float StairRisers = 20f;
        public const float StairRise = 0.1925f; // 20 * 0.1925 = 3.85
        public const float StairGoing = 0.29f;
        public const float StairTreadCount = 19f;
        public const float StairBottomZ = -5.81f;
        public const float StairTopZ = StairBottomZ + StairTreadCount * StairGoing; // -0.30
        public const float StairWestX = -1.72f;
        public const float StairEastX = -0.12f;
        public const float StairWidth = StairEastX - StairWestX; // 1.60
        public const float StairCenterX = (StairWestX + StairEastX) * 0.5f;
        public const float LandingMinZ = -0.30f;
        public const float LandingMaxZ = 1.30f;
        public const float LandingMinX = StairWestX;
        public const float LandingMaxX = EastWingMinX; // 0.12

        // Standard and hall window sizes.
        public const float SashWindowWidth = 1.30f;
        public const float SashWindowHeight = 2.00f;
        public const float SashSillGroundY = 0.90f;
        public const float SashSillUpperY = 4.75f;
        public const float TallWindowWidth = 1.60f;
        public const float TallWindowMinY = 1.00f;
        public const float TallWindowMaxY = 5.00f;

        // Main Hall reduced tall-window positions (down from 3 per wall / 9 total to 4 total).
        public const float HallSouthNorthWindowX = -5.80f;
        public const float HallWestWindowZ = 5.00f;

        // Grand Victorian main entrance in the Main Hall west wall (centred on z = 0).
        public const float MainEntranceCenterZ = 0f;
        public const float MainEntranceWidth = 2.20f;
        public const float MainEntranceHeight = 2.96f;
        public const float MainEntranceLeafHeight = 2.42f;
        public const float MainEntranceTransomBottom = 2.50f;
        public const float PorchDepth = 2.60f;      // porch extends from exterior face x=-12 out to x=-14.6
        public const float PorchHalfWidth = 1.95f;
        public const float PorchHeight = 3.20f;

        // Player.
        public const float AliceTargetHeight = 1.62f;
        public const float PlayerControllerHeight = 1.65f;
        public const float PlayerControllerRadius = 0.29f;
        public static readonly Vector3 SpawnPosition = new Vector3(-5.2f, 0f, -2.6f);
        public const float SpawnYaw = 90f; // facing east towards the staircase and corridor opening

        public struct RoomArea
        {
            public string Name;
            public float XMin, XMax, ZMin, ZMax;
            public float FloorY, Height;

            public RoomArea(string name, float xMin, float xMax, float zMin, float zMax, float floorY, float height)
            {
                Name = name; XMin = xMin; XMax = xMax; ZMin = zMin; ZMax = zMax; FloorY = floorY; Height = height;
            }

            public Vector3 Center => new Vector3((XMin + XMax) * 0.5f, FloorY, (ZMin + ZMax) * 0.5f);
            public Vector3 Size => new Vector3(XMax - XMin, Height, ZMax - ZMin);
        }

        // Room interiors (between structural wall faces).
        public static readonly RoomArea MainHall = new RoomArea("MainHall", HallMinX, HallMaxX, HallMinZ, HallMaxZ, 0f, CeilingY);
        public static readonly RoomArea Parlour = new RoomArea("Parlour", InteriorXMin, WestRoomsMaxX, InteriorZMin, -GroundCorridorRoomFace, 0f, 3.60f);
        public static readonly RoomArea Refectory = new RoomArea("Refectory", EastRoomsMinX, InteriorXMax, InteriorZMin, -GroundCorridorRoomFace, 0f, 3.60f);
        public static readonly RoomArea Kitchen = new RoomArea("KitchenScullery", InteriorXMin, WestRoomsMaxX, GroundCorridorRoomFace, InteriorZMax, 0f, 3.60f);
        public static readonly RoomArea Washroom = new RoomArea("WashroomLinen", EastRoomsMinX, InteriorXMax, GroundCorridorRoomFace, InteriorZMax, 0f, 3.60f);
        public static readonly RoomArea GroundCorridor = new RoomArea("GroundCorridor", InteriorXMin, InteriorXMax, -GroundCorridorHalfWidth, GroundCorridorHalfWidth, 0f, 3.60f);

        public static readonly RoomArea Infirmary = new RoomArea("Infirmary", InteriorXMin, WestRoomsMaxX, InteriorZMin, UpperSouthRoomFaceZ, 3.85f, 3.40f);
        public static readonly RoomArea Matron = new RoomArea("MatronsRoom", EastRoomsMinX, InteriorXMax, InteriorZMin, UpperSouthRoomFaceZ, 3.85f, 3.40f);
        public static readonly RoomArea GirlsDormitory = new RoomArea("GirlsDormitory", InteriorXMin, WestRoomsMaxX, UpperNorthRoomFaceZ, InteriorZMax, 3.85f, 3.40f);
        public static readonly RoomArea BoysDormitory = new RoomArea("BoysDormitory", EastRoomsMinX, InteriorXMax, UpperNorthRoomFaceZ, InteriorZMax, 3.85f, 3.40f);
        public static readonly RoomArea UpperCorridor = new RoomArea("UpperLandingAndCorridor", InteriorXMin, InteriorXMax, UpperCorridorMinZ, UpperCorridorMaxZ, 3.85f, 3.40f);

        public static readonly RoomArea[] GroundRooms = { Parlour, Refectory, Kitchen, Washroom };
        public static readonly RoomArea[] UpperRooms = { Infirmary, Matron, GirlsDormitory, BoysDormitory };

        public static float StairAngleDeg => Mathf.Atan2(UpperFloorY - GroundFloorY, StairTopZ - StairBottomZ) * Mathf.Rad2Deg;
        public static float StairRunLength(Vector3 a, Vector3 b) => Vector3.Distance(a, b);
    }
}

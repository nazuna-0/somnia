# Hollow Wonder — Project Status

**Last updated:** 13 December 2026
**Checkpoint:** Milestone 4 — Enemy AI prototype
**Repository branch:** `prototype-v1`
**Unity version:** 2022.3.62f3 (Built-in Render Pipeline)

This document describes what is **actually implemented and verified** in the project at this checkpoint. It is written for a beginner reader and for viva preparation. Each feature is marked as:

- ✅ **Completed and tested** — implemented, and verified by the automated checks or by an approved play test.
- 🟡 **Implemented but not fully verified** — code exists, but the current test set does not prove it works in every situation.
- ⏳ **Planned / not implemented** — described in the original project plan or README, but no code exists yet.

> **Important:** the original `README.md` describes the long-term FYP plan (A* pathfinding on a dynamic grid, telegraphed attacks, shifting platforms, dodge). Those systems are **not built yet**. The current prototype is a small playable horror-asylum demo with Alice, third-person movement, two Victorian hallways, and a patrolling/chasing enemy prototype.

---

## 1. Project overview and progress

**Hollow Wonder** is a third-person psychological horror and puzzle game prototype made in Unity for the FYP module 6CS007 Project and Professionalism.

At this checkpoint the project contains:

- A small asylum environment with three rooms connected by two Victorian-style hallways.
- A third-person player character, Alice, with camera-relative WASD movement.
- A custom orbit camera with wall-collision handling.
- An imported hospital/asylum furniture set used to dress the rooms.
- A dark-red capsule enemy prototype with Patrol, Chase and Return states.
- A separate minimal test scene for the enemy's patrol route.

### Milestone progress

| Milestone | Work | Status |
|---|---|---|
| 0 | Project/Unity setup, imported assets, original scene | ✅ Completed |
| 1 | Alice imported, scaled to 1.57 m, placed on the floor | ✅ Completed |
| 2 | Third-person movement/camera, room furniture, hallways planned | ✅ Completed and approved |
| 3 | Victorian hallway rebuild (doors, panelling, sconces, posters, furniture) | ✅ Completed, visually checked, approved |
| 4 | Enemy AI prototype + isolated `EnemyTest` scene + documentation | ✅ Completed; automated tests passed, manual Play-mode check still recommended |
| 5+ | Combat, health, attacks, animations, audio, UI, A* / dynamic level | ⏳ Not started |

### Current playable content in `AsylumDemo`

1. Alice spawns in the Reception room at `(0, 0, 0)`.
2. The player can walk through the Reception, Hallway 1, Patient Ward, Hallway 2 and Treatment Room.
3. A capsule enemy patrols the open centre aisle of the Patient Ward.
4. If Alice enters the Ward and is visible within 7 m, the enemy chases her at 3.2 m/s; it stops 1.15 m away.
5. If Alice breaks line of sight for 3 seconds or moves more than 12 m away, the enemy returns to its patrol route.
6. There is **no attack, damage, health or combat** yet.

### Key verified numbers (latest scene)

- 352 GameObjects
- 153 renderers
- 146 colliders
- 5 lights (1 directional + 4 candle sconces)
- 1 camera
- 0 missing scripts, 0 null materials, 0 null shaders
- 153 renderers use the Standard shader family: 149 `Standard`, 4 `Standard (Specular setup)`

---

## 2. Unity version, render pipeline and packages

| Item | Value |
|---|---|
| Unity Editor | **2022.3.62f3** |
| Render pipeline | **Built-in** (no URP/HDRP package installed) |
| Colour space | Linear |
| Active Input Handling | Both (old + new Input System) |
| Main input API used by scripts | `UnityEngine.InputSystem` (new Input System) |
| Primary build target tested | Windows Editor / batch mode |

### Packages in `Packages/manifest.json`

| Package | Version | Used by the prototype? |
|---|---|---|
| `com.unity.inputsystem` | 1.14.2 | ✅ Yes — `PlayerController` and `ThirdPersonCamera` read the keyboard/mouse |
| `com.unity.cinemachine` | 2.10.7 | ⏳ Installed but **not used**; the camera is a custom script |
| `com.unity.textmeshpro` | 3.0.7 | ⏳ Installed, not used yet |
| `com.unity.timeline` | 1.7.7 | ⏳ Installed, not used yet |
| `com.unity.visualscripting` | 1.9.4 | ⏳ Installed, not used yet |
| `com.unity.collab-proxy` | 2.12.4 | Tooling only |
| `com.unity.feature.development` | 1.0.1 | Editor tooling |
| `com.unity.ugui` | 1.0.0 | Installed, no UI built yet |
| Unity built-in modules | 1.0.0 each | Physics, animation, audio, terrain, UI, etc. |

No NavMesh package, combat package or AI package is used. The enemy uses plain `CharacterController` movement plus raycasts.

---

## 3. Alice: imported model, rig and scaling

### Source files

| File | Role |
|---|---|
| `Assets/Models/Unused Alice/UnusedAlice.DAE` | Alice's 3D model imported from Collada |
| `Assets/Models/Unused Alice/UnusedAlice.obj` | Alternative OBJ copy; not used in the scene |
| `Assets/Models/Unused Alice/UnusedAlice.mtl` | Material definitions for the OBJ/DAE |
| `Assets/Models/Unused Alice/images/Alice_DM.png` | Diffuse/main colour texture |
| `Assets/Models/Unused Alice/images/Alice_NM.png` | Normal map (imported; not confirmed as connected) |
| `Assets/Models/Unused Alice/images/Alice_SM.png` | Specular/smoothness map (imported; not confirmed as connected) |

### What the imported model actually contains

A Unity editor probe at this checkpoint found:

- **2 skinned mesh renderers** (dress/body pieces).
- **336 bone references** across those skinned meshes (a rig is present).
- **No `Animator` component and no Avatar.**
- **No animation clips inside the DAE.**
- Imported material name: `Material__27`.
- Main texture: `Alice_DM`.

The extra files in `Assets/Animations/` (`walk-alice.glb`, `jump-alice.glb`, `dodge-alice.glb`) are imported GLB animation assets, but **no Animator Controller connects them to Alice yet**. Alice therefore moves without a walk animation at this checkpoint.

### Scaling process

The DAE is very large in its raw import units: it measures about **164.55 units** tall at scale 1. The builder script:

1. Instantiates the model as a child named `AliceVisual` under the `Player` root.
2. Removes any colliders from the visual so it cannot fight the player's `CharacterController`.
3. Measures the real skinned vertices with `SkinnedMeshRenderer.BakeMesh`, not just the loose renderer bounds.
4. Calculates `scale = 1.57 / 164.55 ≈ 0.0095`.
5. Applies that scale to **the visual child only**, so the `Player` root stays at scale `(1,1,1)`.
6. Re-measures the scaled model and shifts the visual down/up so its lowest vertex sits exactly on the floor (`y = 0`).

Verified result: Alice is **1.57 m tall**, her feet are at **y = 0**, and the Player root remains at position `(0, 0, 0)`.

### Why scale only the visual?

The `CharacterController` height and radius are set in world units on the `Player` root. If the root itself were scaled to 0.0095, those values would also be scaled and collision would break. Keeping the root at scale 1 and scaling only the model is the safer approach.

---

## 4. WASD movement (`PlayerController.cs`)

File: `Assets/Models/PlayerController.cs`

✅ Completed and used in both `AsylumDemo` and the original test scene.

### What it does

- Requires a `CharacterController` component.
- Reads `W`, `A`, `S`, `D` with the new Input System (`Keyboard.current`).
- Builds a movement vector relative to the camera:
  - forward/back from `W`/`S`,
  - left/right from `A`/`D`.
- Flattens the camera directions on the XZ plane so looking up/down does not slow movement.
- Normalises diagonal movement so W+D is not faster than W.
- Moves the `CharacterController` by `speed * Time.deltaTime`.
- Applies gravity every frame.
- Supports a jump with `Space` when grounded (present in code, not part of the enemy milestone tests).
- Sends a `Speed` float to an Animator **if one exists**. Alice currently has no Animator, so this branch does nothing.

### Values used

| Setting | Value |
|---|---|
| Walk speed | 5 m/s |
| Turn smoothing | 12 |
| Jump height | 1.5 m |
| Gravity | -9.81 m/s² |

### In plain terms

The script asks "which keys are held?", turns those into a direction on the floor, then asks the CharacterController to move that way. The CharacterController handles collision, sliding along walls and small steps.

> Sprint, dodge and attack are **not** implemented. The old README lists them as planned controls, but the current code only implements WASD, Space jump and mouse look.

---

## 5. Camera-relative movement and character turning

✅ Completed and used.

- `cam.forward` and `cam.right` come from `Camera.main` (the third-person camera).
- Both vectors are flattened (`y = 0`) and normalised.
- The input vector is combined as `forward * inputY + right * inputX`.
- This means "W" always moves away from the camera and "D" always moves to the camera's right, even after the player rotates the camera.
- When there is movement input, the player root rotates toward the movement direction using `Quaternion.LookRotation` and `Quaternion.Slerp` with `turnSpeed = 12`.
- The CharacterController moves in the same direction, so the visible character faces where she walks.

---

## 6. Third-person camera (`ThirdPersonCamera.cs`)

File: `Assets/HollowWonder/Scripts/Camera/ThirdPersonCamera.cs`

✅ Completed, used in `AsylumDemo`; the camera values below are verified from the saved scene.

### How it works

| Feature | Implementation |
|---|---|
| Follow target | The `Player` root transform (assigned in the builder) |
| Height offset | `1.45 m` above the player's feet |
| Orbit distance | `4.2 m` behind the target |
| Mouse sensitivity | `0.15` |
| Vertical pitch range | `-30°` to `+70°` |
| Start pitch | `12°` |
| Smoothing | `14` (frame-rate-independent `Lerp` on the pivot) |
| Collision radius | `0.25 m` sphere cast |
| Minimum pulled-in distance | `0.4 m` |
| Cursor | Locked on start; `Esc` releases it; left click recaptures it |

### Update order

- `LateUpdate` is used so the camera moves **after** the player has moved in `Update`.
- The camera calculates a pivot at `player.position + Vector3.up * heightOffset`.
- Mouse delta changes yaw and pitch.
- The desired camera position is `pivot - rotation * Vector3.forward * distance`.
- A `Physics.SphereCastAll` from the pivot toward the desired position checks for walls/furniture.
- Hits that belong to the player are ignored.
- If something is closer than 4.2 m, the camera is pulled in to `max(0.4, hitDistance)`.
- The camera rotation is set directly from pitch/yaw.

### In plain terms

The camera sits behind Alice on an invisible arm. Moving the mouse swings the arm around her. If a wall is in the way, the arm shortens so the camera does not go through the wall.

### Verified state

- Camera height offset `1.45`, distance `4.2` — confirmed in the saved scene.
- One camera in `AsylumDemo`.
- This was approved during the earlier movement/camera milestone. It has not been changed for the enemy milestone.

---

## 7. CharacterController configuration

The Player root has a `CharacterController` (not a Rigidbody).

| Setting | Value | Meaning |
|---|---|---|
| Height | `1.6 m` | Collision capsule height |
| Radius | `0.3 m` | Capsule thickness |
| Center | `(0, 0.8, 0)` | Capsule centred so its bottom is at the Player's feet |
| Slope limit | `45°` | Steepest walkable slope |
| Step offset | `0.3 m` | Allows small steps/kerbs |
| Position | `(0, 0, 0)` | Spawns on the Reception floor |
| Rotation | Identity | Facing +Z (north) |

The enemy uses a similar controller with **height 1.7 m**, **radius 0.35 m**, centre `(0, 0.85, 0)`.

### In plain terms

A `CharacterController` is a physics capsule that the game moves manually. It does not fall over or spin like a Rigidbody. It stops at walls, slides along them, and can climb small steps. That is why both the player and the enemy use one.

---

## 8. Scenes created and what they contain

| Scene path | Purpose | Contents | Status |
|---|---|---|---|
| `Assets/Scenes/AsylumDemo.unity` | Main prototype | 3 rooms, 2 hallways, Alice, camera, 20 furniture instances, doors, sconces, posters, runners, enemy capsule + 4 waypoints | ✅ Main scene, first in Build Settings |
| `Assets/Scenes/EnemyTest.unity` | Isolated patrol test | 1 plane (`TestPlane`, 20 × 20 m), 1 capsule enemy with a CharacterController + EnemyAI, 1 PatrolRoute with 4 waypoints. No target, camera, lights or asylum geometry | ✅ Test scene, second in Build Settings |
| `Assets/Scenes/SampleScene.unity` | Original/user test scene | Original Unity prototype scene (`Main Camera`, `Directional Light`, `Plane`, `CamTarget`, `Player1`) | Preserved, not modified |
| `Assets/Scenes/hallway.unity` | User's personal hall test | Camera, light and `DioramaFinal` FBX miniature | Preserved, not modified |
| `Assets/PlayerController/SampleScene.unity` | Imported package demo scene | Not part of the prototype | Preserved |

### `AsylumDemo` hierarchy (root objects)

- `Directional Light`
- `Room_01_Reception`
- `Corridor_01`
- `Room_02_PatientWard`
- `Corridor_02`
- `Room_03_TreatmentRoom`
- `Player`
- `Main Camera`

The enemy is a child of `Room_02_PatientWard`:

- `Enemy` — CharacterController + `EnemyAI`
  - `EnemyVisual` — dark-red capsule mesh, no collider
- `PatrolRoute` — `EnemyPatrolRoute`
  - `Waypoint_01` … `Waypoint_04` — empty transforms

### `EnemyTest` hierarchy (root objects)

- `TestPlane`
- `PatrolRoute`
  - `Waypoint_01` … `Waypoint_04`
  - `Enemy` — CharacterController + `EnemyAI`
    - `EnemyVisual` — dark-red capsule mesh, no collider

The test scene intentionally has **no target**. `EnemyAI` simply patrols. Chasing is tested in `AsylumDemo` with Alice, as requested.

---

## 9. Environment construction and furniture placement

The whole `AsylumDemo` environment is generated by `Assets/HollowWonder/Editor/AsylumDemoBuilder.cs`. This keeps the layout consistent and reproducible.

### Room layout

| Volume | X range | Z range | Size | Floor area |
|---|---|---|---|---|
| Reception | -4 … 4 | -4 … 4 | 8 × 8 m | 64 m² |
| Corridor 1 | -1 … 1 | 4 … 7 | 2 × 3 m | 6 m² |
| Patient Ward | -5 … 5 | 7 … 16 | 10 × 9 m | 90 m² |
| Corridor 2 | -1 … 1 | 16 … 19 | 2 × 3 m | 6 m² |
| Treatment Room | -4 … 4 | 19 … 27 | 8 × 8 m | 64 m² |

- Walls are **3 m high** and **0.2 m thick**.
- Floors are **0.2 m thick** boxes with their top surface at `y = 0`.
- Rooms have **no ceilings**; the two corridors do have ceilings. This is an intentional prototype choice and is listed as a limitation below.
- Wall openings are **1.8 m** wide. The pack's door frames are **1.27 m** wide, so the builder adds matching filler panels and a header around each frame.
- Doors are opened into the adjacent room (leaf rotated -90° locally), keeping the corridor clear.
- A threshold strip sits at each doorway.

### Victorian hallway dressing (Milestone 3)

Both corridors use:

- Plaster ceiling at 2.95 m, flush with the wall tops.
- Wood cornice band at 2.9 m.
- Wainscot: 0.89 m dado panels, 0.16 m skirting, 0.07 m chair rail, vertical stiles every 0.92 m.
- 1.2 m wide carpet runner (scaled `Carpet` prefab).
- 2 wall sconces per corridor (`LampWall` prefab) on the east wall, with the point light moved onto the candle flame.
- 1 anatomical poster (`PosterHuman`) on the west wall above the wainscot.
- Bench on Hallway 1's west side; console table on Hallway 2's east side.
- Doors: `Door_V1` (Reception end and Treatment end), `Door_V2` (Ward end of Hallway 1), `Door_V3` (Ward end of Hallway 2).

### Furniture placements

| Room | Prefab | Position (x, z) | Yaw | Notes |
|---|---|---|---|---|
| Reception | `Bench` | -3.75, -1.20 | -90° | Back against west wall |
| Reception | `TableWhite` | 3.45, -1.50 | -90° | Long side along east wall |
| Reception | `ChairSchool` | 2.55, -0.40 | -40° | Faces the table |
| Reception | `Cupboard` | -3.30, 2.70 | -90° | Doors face into the room |
| Ward | `Bed` | -3.80, 8.60 | 90° | West wall, headboard against wall |
| Ward | `Bed` | -3.80, 12.20 | 90° | West wall |
| Ward | `Bed` | 3.80, 9.80 | -90° | East wall |
| Ward | `Bed` | 3.80, 13.40 | -90° | East wall |
| Ward | `MedRack` | -1.90, 15.30 | 0° | North end |
| Ward | `TableSmall` | 1.90, 15.30 | 180° | North end |
| Ward | `Cupboard` | 4.58, 7.90 | 90° | North-east corner |
| Ward | `WheelChair` | -2.60, 10.40 | -90° | Facing the aisle |
| Treatment | `MorgueWheelBed` | -1.60, 23.20 | 90° | Stretcher |
| Treatment | `SurgeryTable` | 2.00, 20.90 | 0° | Instrument trolley |
| Treatment | `SurgeryWheelBad` | 1.90, 24.90 | 0° | Wheeled stretcher |
| Treatment | `SheetRack` | 3.62, 21.20 | 90° | East wall |
| Treatment | `Sink_V1` | -3.40, 25.80 | -90° | West wall |
| Treatment | `Cupboard` | 3.40, 26.00 | 90° | East wall |
| Treatment | `SmallMetalicCase` | 2.40, 22.20 | 180° | Latches face the entrance |
| Hallway 1 | `Bench` | -0.68, 5.50 | -90° | Against west panelling |
| Hallway 2 | `TableSmall` | 0.51, 17.50 | 90° | Against east panelling |

All placed props were clamped inside their room's inner wall bounds and snapped so their lowest vertex sits on the floor. Validation reported **0 furniture overlaps** in the approved Milestone 2 layout.

---

## 10. Imported assets, prefabs, materials and textures actually used

### Used asset packs / folders

| Folder | What is used |
|---|---|
| `Assets/Abandoned_Asylum/Prefabs` | Furniture, doors, lamp, poster, carpet prefabs (see list below) |
| `Assets/Abandoned_Asylum/Models` and `/Textures` | Meshes/materials/textures pulled in by those prefabs |
| `Assets/PlayerController/Hallways/victorian-mansion-hallway/textures` | `Wallpaper_BC.jpg`, `TrimSheet_BC.jpg`, `Plaster_BC.jpg`, `Woodfloor_BC.jpg` |
| `Assets/VintageVictorianWallpapersFree/Textures/Wallpapers/Wallpaper_04_RedGold 1` | Red/gold room wallpaper base colour |
| `Assets/Models/Unused Alice` | Alice DAE, material and textures |
| `Assets/Animations` | Walk/jump/dodge GLB files imported but **not connected to Alice yet** |

### Prefabs used (all from `Assets/Abandoned_Asylum/Prefabs/`)

`Bench`, `TableWhite`, `ChairSchool`, `Cupboard`, `Bed`, `MedRack`, `TableSmall`, `WheelChair`, `MorgueWheelBed`, `SurgeryTable`, `SurgeryWheelBad`, `SheetRack`, `Sink_V1`, `SmallMetalicCase`, `Carpet`, `LampWall`, `PosterHuman`, `Door_V1`, `Door_V2`, `Door_V3`.

### Project-created materials

| Material asset | Shader | Texture / colour | Used on |
|---|---|---|---|
| `Assets/HollowWonder/Materials/M_Wall_Victorian.mat` | Standard | `Wallpaper_04_RedGold_BaseColor.png`, tiled (2, 1.5) | Room walls |
| `Assets/HollowWonder/Materials/M_Floor_Wood.mat` | Standard | `Woodfloor_BC.jpg`, tiled (2, 2) | All floors |
| `Assets/HollowWonder/Materials/M_Hall_Wallpaper.mat` | Standard | `Wallpaper_BC.jpg`, tiled (1.6, 1.05), dark green tint | Corridor walls |
| `Assets/HollowWonder/Materials/M_Hall_Trim.mat` | Standard | top half of `TrimSheet_BC.jpg` (wood), offset (0, 0.5) | Wainscot, skirting, rail, stiles, cornice, thresholds |
| `Assets/HollowWonder/Materials/M_Hall_Ceiling.mat` | Standard | top half of `Plaster_BC.jpg`, offset (0, 0.5) | Corridor ceilings |
| `Assets/HollowWonder/Materials/M_Enemy_Prototype.mat` | Standard | Dark red colour `(0.38, 0.03, 0.03)`, smoothness 0.18 | Enemy capsule |
| `Assets/HollowWonder/Materials/M_Test_Plane.mat` | Standard | Grey `(0.55, 0.55, 0.55)` | `EnemyTest` plane |

### Imported (but not used) packs

| Folder | Why it is not used |
|---|---|
| `Assets/Dnk_Dev/HospitalHorrorPack` | URP hospital pack; the project uses the Built-in pipeline |
| `Assets/BathroomPack` | Imported bathroom meshes; the scene uses the Abandoned Asylum sink instead |
| `Assets/Abandoned_Asylum/Show`, `/Show_Assets` | Demo/lighting scenes from the pack |
| Other prefabs in `Abandoned_Asylum` | Not referenced by the prototype scenes |

These files remain in the local project but are excluded from the lean Git checkpoint because the full Assets folder is about **2.5 GB**. The Git commit contains the dependency closure of the four scenes (about **231 MB**) plus all project scripts, settings and documentation.

---

## 11. Custom C# scripts

### Runtime scripts

| File | Responsibility | Status |
|---|---|---|
| `Assets/Models/PlayerController.cs` | Camera-relative WASD movement, turning, gravity, jump, optional Animator speed parameter | ✅ Tested through play tests in earlier milestones |
| `Assets/HollowWonder/Scripts/Camera/ThirdPersonCamera.cs` | Orbit follow camera, mouse look, cursor lock, sphere-cast wall collision | ✅ Tested through play tests in earlier milestones |
| `Assets/HollowWonder/Scripts/AI/EnemyAI.cs` | Patrol / Chase / Return state machine, detection, line of sight, steering, CharacterController movement | ✅ Automated tests passed at this checkpoint |
| `Assets/HollowWonder/Scripts/AI/EnemyPatrolRoute.cs` | Ordered list of waypoint transforms, closest-point lookup, scene-view route gizmos | ✅ Automated tests passed at this checkpoint |

### Editor-only tool scripts

These scripts run in the Unity Editor and are **not included in a player build**.

| File | Responsibility |
|---|---|
| `Assets/HollowWonder/Editor/AsylumDemoBuilder.cs` | Rebuilds `AsylumDemo` from scratch: lighting, rooms, corridors, hallways, furniture, player, camera, enemy |
| `Assets/HollowWonder/Editor/EnemyTestBuilder.cs` | Rebuilds the minimal `EnemyTest` scene |
| `Assets/HollowWonder/Editor/ScenePreviewRenderer.cs` | Renders room/hallway/enemy preview PNGs into `_backup/room_previews` without saving the scene |
| `Assets/HollowWonder/Editor/PropPreviewRenderer.cs` | Dev utility that renders furniture prefabs from four sides for orientation checks |
| `Assets/HollowWonder/Editor/EnemyAIValidator.cs` | Batch-mode patrol/chase/wall/collision simulation and logging |

---

## 12. Enemy AI: states, detection, line of sight, patrol and chase

The enemy prototype is a **dark red capsule** with a `CharacterController`, an `EnemyAI` component and an `EnemyPatrolRoute` reference.

### State machine

| State | What happens | Leaves the state when |
|---|---|---|
| **Patrol** | Walks from waypoint to waypoint at 1.5 m/s. Pauses 1.2 s at each waypoint. Loops back to waypoint 1 after waypoint 4. | Alice is within 7 m **and** line of sight is clear → **Chase** |
| **Chase** | Moves toward Alice at 3.2 m/s. Stops 1.15 m in front of her. Keeps moving to the last seen position if sight is briefly lost. | Distance > 12 m, or sight lost for more than 3 s → **Return**; target null → **Return** |
| **Return** | Walks to the **closest** patrol waypoint at patrol speed. | Reaches the waypoint → **Patrol**; sees Alice again → **Chase** |

The state enum is:

```csharp
public enum State { Patrol, Chase, Return }
```

### Detection and line of sight

| Setting | Value |
|---|---|
| Detection radius | **7 m** |
| Lose-target radius | **12 m** |
| Line-of-sight eye height | 1.45 m above the enemy's feet |
| Look-at height on Alice | 1.1 m above her feet |
| Sight refresh interval | 0.12 s |
| Grace period after losing sight | 3 s |

**How line of sight works (plain language):**

1. The enemy draws an imaginary ray from its eye to Alice's chest.
2. If the ray is longer than 7 m, Alice is not detected.
3. `Physics.RaycastAll` collects everything the ray touches.
4. Hits belonging to the enemy itself are ignored.
5. The nearest remaining hit is checked:
   - if it is Alice (or a child of Alice), sight is clear;
   - if it is a wall, furniture or door, sight is blocked.
6. Sight is only refreshed every 0.12 s to save performance.

This is **vision only** — there is no hearing or noise detection yet.

### Patrol waypoints (Ward)

| Waypoint | Position | Why it is safe |
|---|---|---|
| 1 | `(-1.20, 0, 8.70)` | Clear of the open south door leaf (leaf reaches z 8.14) and the west beds |
| 2 | `(-1.20, 0, 14.00)` | Clear of the MedRack at z 14.82 and the wheelchair at x -2.04 |
| 3 | `(1.20, 0, 14.00)` | Clear of the north TableSmall at z 14.97 and the east beds at x 2.75 |
| 4 | `(1.20, 0, 8.70)` | Clear of the south door leaf and east beds |

Validation checked a 0.34 m radius capsule at every waypoint and found **0 blockers**.

### Movement and obstacle handling

- The enemy uses `CharacterController.Move`, so it **cannot pass through colliders**.
- Before moving, it sphere-casts a short "whisker" forward from 0.9 m height.
- If the desired direction is blocked, it tries ±55°, ±88° and ±110° alternatives and takes the first free one.
- If all directions are blocked, it slows to a stop.
- A stuck timer detects when the controller is barely moving; in Patrol it skips to the next waypoint, in Chase it switches to Return.
- There is **no NavMesh and no A*** at this checkpoint. The steering is a simple local avoidance method, suitable for the open ward and straight hallways, not for complex mazes.

### Why the enemy stops in front of Alice

`chaseStopDistance = 1.15 m`. This leaves space for a future melee attack animation. At this checkpoint the enemy only stands there; there is no attack, damage, health, knockback or death.

### Debug display

- `OnDrawGizmosSelected` draws the 7 m yellow detection sphere, the 12 m red lose-target sphere and a green/grey line to Alice.
- `EnemyPatrolRoute.OnDrawGizmos` draws the route lines, waypoint spheres and `WP 1…4` labels in the Scene view.
- `EnemyAI.logStateChanges` can print state changes to the Console (off by default in the saved scenes, enabled by the validator).

---

## 13. Important Unity components, colliders and concepts

| Concept | How it is used here | Beginner explanation |
|---|---|---|
| `GameObject` / `Transform` | Every room, wall, prop, waypoint | The basic object and its position/rotation/scale |
| Prefab | Furniture and doors | A reusable object template; instances can be placed many times |
| `CharacterController` | Player and enemy | A physics capsule moved by script; handles walls, slopes and steps |
| `BoxCollider` | Walls, floors, hallway parts | Invisible box around an object for physics |
| Prefab colliders | Furniture and doors | Imported colliders stop the player/enemy |
| `MeshCollider` | Plane in `EnemyTest` | Collision shape matching a mesh |
| Raycast | Enemy line of sight | An invisible line that reports what it hits |
| `SphereCastAll` | Camera collision and enemy avoidance | A thick ray (sphere) that reports obstacles |
| `CharacterController.Move` | Movement | Requests a collision-checked move and slides along surfaces |
| `Physics.SyncTransforms` | Batch validation | Forces physics to notice moved objects immediately |
| Tag `Player` | Finding Alice | `EnemyAI` and the camera can find the player by tag |
| Material + shader | Visual surface | Material = colour/texture settings; shader = rendering program (Standard here) |
| Texture tiling/offset | Wallpaper and trim atlas | Repeats an image or selects a region of an atlas |
| Directional light | Sun | Lights the whole scene from one direction |
| Point light | Candle sconces | Lights a small radius around the flame |
| `LightShadows.None` | Sconce point lights | Saves performance and avoids flickering shadows |
| `Animator` | Not present on Alice | Would play skeletal animations; Alice has none yet |
| Editor scripts | Builders/validators | Tools that run only inside Unity Editor |
| Batch mode | Automated builds/tests | Unity runs without the GUI, executes a method, then quits |
| Build Settings | Scene list | Controls which scenes a built game can load |

---

## 14. Testing completed and actual results

### 14.1 Scene integrity (automated, batch mode)

Command: `AsylumDemoBuilder.ValidateFromCommandLine`

Latest result (`_backup/unity_enemy_validate3.log`):

```
VALIDATE|gameObjects=352|renderers=153|colliders=146|lights=5|cameras=1|missingScripts=0|nullMaterial=0|nullShader=0
VALIDATE_SHADER|Standard|149
VALIDATE_SHADER|Standard (Specular setup)|4
VALIDATE_PLAYER|pos=(0.00, 0.00, 0.00)|scale=(1.00, 1.00, 1.00)|ccHeight=1.6|ccRadius=0.3|ccCenterY=0.8
VALIDATE_ALICE|scale=(0.01, 0.01, 0.01)|localPos=(0.00, 0.00, 0.00)
VALIDATE_ENEMY|ai=True|route=True|waypoints=4|detect=7|lose=12|patrol=1.5|chase=3.2|ccHeight=1.7|ccRadius=0.35|mat=M_Enemy_Prototype|visualBottomY=0.000|visualHeight=1.70
VALIDATE_WAYPOINT|1|pos=(-1.20, 0.00, 8.70)|blockers=none
VALIDATE_WAYPOINT|2|pos=(-1.20, 0.00, 14.00)|blockers=none
VALIDATE_WAYPOINT|3|pos=(1.20, 0.00, 14.00)|blockers=none
VALIDATE_WAYPOINT|4|pos=(1.20, 0.00, 8.70)|blockers=none
```

The Alice scale prints as `0.01` because the log is rounded to two decimals; the actual scale is `0.0095`, giving the measured 1.57 m height.

Hallway and doorway checks from the same log:

```
VALIDATE_HALL|ceilings=2|runners=2|sconces=4|doors=4|headers=4|posters=2
VALIDATE_DOOR|z=4|blockers=none
VALIDATE_DOORPASS|z=4|blocked=False
VALIDATE_DOOR|z=7|blockers=none
VALIDATE_DOORPASS|z=7|blocked=False
VALIDATE_DOOR|z=16|blockers=none
VALIDATE_DOORPASS|z=16|blocked=False
VALIDATE_DOOR|z=19|blockers=none
VALIDATE_DOORPASS|z=19|blocked=False
```

### 14.2 Enemy patrol in `EnemyTest` (automated simulation)

Command: `EnemyAIValidator.ValidateFromCommandLine`

The validator drives `EnemyAI.Step(0.02)` for 90 simulated seconds and reads the real CharacterController position.

```
TEST_CONTENT|roots=TestPlane,PatrolRoute|waypoints=4|renderers=2|colliders=2|lights=0|cameras=0
TEST_PATROL|start=(-3.00,-3.00)|end=(-0.51,2.84)|laps=4|wp=3|state=Patrol|onPlane=True|maxRadius=4.24
```

**Result:** the enemy completed **4 full laps** of the four-waypoint square in 90 seconds, stayed on the 20 × 20 m plane, and never got stuck.

### 14.3 Chase in `AsylumDemo` (automated simulation, Alice as target)

The enemy was placed in the Ward's clear centre aisle at `(0, 12)`, Alice at `(0, 9)`, 3 m apart with clear sight.

```
ENEMYAI|Enemy|Patrol->Chase|t=0.02
TEST_CHASE|chase=True|los=True|closest=1.11|endState=Chase|enemy=(0.00,10.11)
```

**Result:** the enemy detected Alice, entered **Chase**, kept line of sight, and stopped **1.11 m** from her (target stop distance 1.15 m, allowed tolerance). This confirms detection, line of sight and chase movement.

### 14.4 Line of sight blocked by walls

Alice was teleported to the Reception while the enemy was in the Ward.

```
TEST_LOS|losBehindWall=False
```

**Result:** line of sight was correctly reported as blocked.

### 14.5 Wall blocking and collision (automated)

A temporary full-width test wall was spawned inside the Ward at z = 11.5, and Alice was placed at z = 13.

```
TEST_WALLBLOCK|blocked=True|losBlocked=True|maxZ=10.91|endState=Patrol|enemy=(1.04,8.95)
TEST_COLLISION|bedStopX=-2.33|wallStopX=4.47|bedBlocked=True|wallBlocked=True
```

**Results:**

- The enemy never crossed the temporary wall (`maxZ = 10.91`, wall front face at 11.4).
- The enemy could not see Alice through the wall.
- Direct CharacterController sweeps stopped at a bed (`x = -2.33`, bed face -2.75) and at the east ward wall (`x = 4.47`, wall inner face 4.9).
- **Walls and furniture stop the enemy's controller**; it does not teleport or pass through them.

### 14.6 Visual checks

Rendered with `ScenePreviewRenderer` into `_backup/room_previews/` (not committed):

- `ward_enemy_spawn.png` and `enemy_closeup.png` show the dark-red capsule standing on the Ward floor, 1.70 m tall.
- `enemytest_overview.png` and `enemytest_enemy.png` show the plane + capsule test scene.
- All earlier room/hallway previews were re-rendered; the environment is unchanged apart from the enemy.

### 14.7 What was **not** tested

- ❌ No manual Play-mode session of the Milestone 4 enemy was run by the developer during this checkpoint. The results above are from **automated batch-mode simulation** using the real scene, CharacterController and physics queries. A human Play-mode check is still recommended (see §15).
- ❌ No attack/damage/health exists, so combat was not tested.
- ❌ No animations exist on Alice or the enemy, so animation blending was not tested.
- ❌ No standalone Windows build was made or run.
- ❌ Chasing through the narrow hallways and around every piece of furniture was not exhaustively tested; only the Ward aisle and the collision cases above were verified.

---

## 15. Current limitations, unfinished features and future work

### Current limitations

1. **Enemy model is a placeholder** — a dark red capsule with no legs, face, animation or sound.
2. **Alice has no Animator Controller** — she slides rather than walking. The GLB animations are imported but not wired up.
3. **No combat** — no attacks, hitboxes, damage, health, invulnerability, death, or game over.
4. **No NavMesh / A*** — the enemy uses local steering and can struggle in tight, cluttered routes. The README's planned A* dynamic grid is not implemented.
5. **Vision-only senses** — no hearing, smell, last-known-position search animation, or peripheral vision cone.
6. **Rooms have no ceilings** — they are open-topped, which is visible from high camera angles.
7. **No UI** — no health bar, objective text, pause menu, crosshair or subtitles.
8. **No audio** — no footsteps, ambience, music or scare stingers.
9. **No save/load or scene transitions** — `AsylumDemo` is the only gameplay scene.
10. **No lighting bake or post-processing** — lighting is realtime only; no bloom, grain, colour grading or fog.
11. **No build tested** — only Editor and batch-mode operation have been used.
12. **The original `README.md` describes future systems** (dynamic A*, five-state combat FSM, telegraphed attacks, shifting platforms) that are **not in the current build**. This status document is the accurate source for what exists now.
13. **Git checkpoint uses a lean asset set** — the full imported pack is about 2.5 GB locally; the commit contains only the dependencies used by the scenes plus project code and settings (about 231 MB), excluding unused packs and generated folders.

### Recommended next steps (future milestones)

| Priority | Feature |
|---|---|
| 1 | Manual Play-mode test of the enemy; adjust detection/stop values if needed |
| 2 | Give Alice an Animator Controller using `walk-alice.glb` and connect a `Speed` parameter |
| 3 | Add an enemy model with idle/walk/chase animations |
| 4 | Add attack wind-up, hit detection, player health and death/respawn |
| 5 | Add a proper pathfinding solution (NavMesh or the planned custom A* grid) for complex geometry |
| 6 | Add sound, UI, pause menu and objective prompts |
| 7 | Add a main menu and scene loading |
| 8 | Bake lighting and add post-processing for horror atmosphere |
| 9 | Build and test a standalone Windows executable |
| 10 | Expand the level and add puzzles, keys, doors and story interactions |

---

## Appendix A — How to run the prototype

1. Open the project in **Unity 2022.3.62f3**.
2. Open `Assets/Scenes/AsylumDemo.unity`.
3. Press **Play**.
4. Use **WASD** to move, **mouse** to look, **Esc** to release the cursor, **left click** to recapture it.
5. Walk north from Reception through Hallway 1 into the Patient Ward to meet the enemy.

To watch the isolated patrol test:

1. Open `Assets/Scenes/EnemyTest.unity`.
2. Press **Play**.
3. Switch to the **Scene view** (there is intentionally no camera in the test scene) and watch the capsule patrol the four waypoints.
4. Select `PatrolRoute` to see the route lines and waypoint labels.

## Appendix B — How the scenes are rebuilt (Editor tools)

| Menu item | Script | Result |
|---|---|---|
| `Hollow Wonder → Build Essential Demo Scene` | `AsylumDemoBuilder` | Overwrites `AsylumDemo.unity` after confirmation |
| `Hollow Wonder → Build Enemy Test Scene` | `EnemyTestBuilder` | Overwrites `EnemyTest.unity` after confirmation |

Batch-mode commands used during development (Unity must be closed):

```text
Unity.exe -batchmode -nographics -quit -projectPath "D:\Hollow Wonder" -executeMethod AsylumDemoBuilder.BuildFromCommandLine
Unity.exe -batchmode -nographics -quit -projectPath "D:\Hollow Wonder" -executeMethod EnemyTestBuilder.BuildFromCommandLine
Unity.exe -batchmode -nographics -quit -projectPath "D:\Hollow Wonder" -executeMethod AsylumDemoBuilder.ValidateFromCommandLine
Unity.exe -batchmode -nographics -quit -projectPath "D:\Hollow Wonder" -executeMethod EnemyAIValidator.ValidateFromCommandLine
```

## Appendix C — Local backup snapshots

These live in `_backup/` (excluded from Git):

| Backup | Purpose |
|---|---|
| `AsylumDemo.pre_hallway.unity.bak` | Before Milestone 3 hallway work |
| `AsylumDemo.milestone3_hallways.unity.bak` | Approved Milestone 3 scene |
| `AsylumDemo.pre_enemy.unity.bak` | Before Milestone 4 enemy work |
| `AsylumDemo.milestone4_enemy.unity.bak` | Final Milestone 4 `AsylumDemo` |
| `EnemyTest.milestone4.unity.bak` | Final Milestone 4 `EnemyTest` |

Scene SHA-256 at this checkpoint:

- `AsylumDemo.unity`: `5E11311AC006CC7C516C80B23DEFDB3D61B03CCA96F769A6010A36002B5A0407`
- `EnemyTest.unity`: `8B24126FA9C661238A5B3F9FEB90A6A30C0622C18AF384D851F8F1F9F690C896`

## Appendix D — Milestone 4 Play-mode checklist (for the user)

1. Open `AsylumDemo.unity` and press Play.
2. Walk into the Ward and watch the capsule patrol its rectangle.
3. Step into its 7 m detection radius with a clear line of sight; it should switch to chase and stop about 1.15 m away.
4. Walk behind furniture or out of the Ward; after about 3 seconds without sight (or beyond 12 m) it should return to its nearest waypoint.
5. Walk through both hallways and check that the enemy cannot walk through walls, beds, the wheelchair or the cupboards.
6. Confirm Alice's movement, camera and scale are unchanged.
7. Open `EnemyTest.unity` and watch at least one full patrol loop in the Scene view.

If any of these behaviours differ from the automated results, record the step and expected/actual result before changing code.

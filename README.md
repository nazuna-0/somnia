# Hollow Wonder

A third-person psychological horror and puzzle game built in Unity (C#).
Final Year Project - 6CS007 Project and Professionalism.

**Student:** Ashwini Tamang (2510309)
**Supervisor:** Utsav Shrestha
**Programme:** BSc (Hons) Computer Science

## Project question
How effectively can a custom grid-based A* pathfinding system, combined with a finite state machine and telegraphed attacks, produce fair and readable enemy combat in a 3D game where the level geometry changes during play?

## Implemented at this checkpoint
- Third-person player: camera-relative WASD movement, gravity, jump, simple turning
- Custom orbit camera with sphere-cast wall collision (no Cinemachine dependency)
- Three asylum rooms connected by two dressed Victorian hallways
- Imported furniture, doors, wall lamps and posters from the Abandoned Asylum pack
- Enemy prototype: Patrol / Chase / Return states, 7 m vision detection, 12 m lose range, CharacterController collision
- Isolated `EnemyTest.unity` scene for patrol testing

## Planned systems (not implemented yet)
- Custom A* pathfinding on a dynamic grid (binary heap, 8-direction movement)
- Five-state enemy combat FSM: Patrol, Alert, Telegraph Wind-Up, Execute Attack, Cooldown
- Telegraphed attacks (1 second red floor marker + audio) and timed dodge with invulnerability frames
- Shifting platforms that update the grid and force enemies to re-path

See `PROJECT_STATUS.md` for the full, verified status of every system.

## Requirements
- Unity (version used by this project, check `ProjectSettings/ProjectVersion.txt`)
- Project setting: Edit > Project Settings > Player > Active Input Handling = Both

## Controls
WASD move, Space jump, Mouse look, Esc unlock mouse, Left click recapture mouse.

## Folder overview
- `Assets/HollowWonder/Scripts/` - custom runtime scripts (AI, camera)
- `Assets/Models/` - Alice model and PlayerController
- `Assets/Scenes/` - AsylumDemo, EnemyTest and preserved test scenes
- `Assets/HollowWonder/Editor/` - scene builders, validators and preview tools
- `_backup/` - local-only backups and test logs (not committed)

## Credits
Third-party assets used in this project are listed here with licences.
- (add asset name, author, licence, link)

## Status
Prototype checkpoint: Milestone 4 (enemy AI) complete. See `PROJECT_STATUS.md` for verified features, test results and the viva checklist. Work in progress.

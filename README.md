# Hollow Wonder

A third-person psychological horror game built in Unity (C#). Work in progress.

## Open first: this repository does not contain every asset
To respect their licences, most third-party asset packs are kept out of this public repository.
The scripts, scenes, animation clips and editor tools are here, but a fresh clone will show missing
models and textures in Unity until the packs listed under Credits are added back to the same folders.

## What is in the project
- Third-person player and orbit camera
- `Orphanage.unity`: two-storey orphanage with stairs, furnished rooms, opening doors, a teddy bear with dialogue and a scene exit
- Interaction system: one `Interactable` base class, used with the E key
- `EnemyTest.unity`: enemy with Patrol, Chase and Return states

## Controls
WASD move, Left Shift run, Space jump, Mouse look, E interact.

## Folders
- `Assets/HollowWonder/Scripts/` - runtime scripts (AI, camera, interaction)
- `Assets/HollowWonder/Editor/` - scene builders and automated checks
- `Assets/HollowWonder/Animations/` - animation clips and controllers made for this project
- `Assets/Models/PlayerController.cs` - player movement
- `Assets/Scenes/` - scenes

## Requirements
Unity 2022.3.62f3, Built-in Render Pipeline.

## Use of AI tools
Claude Code was used as a development assistant for the Orphanage scene (including its code, generated art and
tests), the interaction scripts, and the Alice and enemy animation fixes. The game concept, story, floor plans,
asset selection, testing and design decisions are my own.

## Credits: third-party assets
These were not made for this project and belong to their original creators.

| Asset | Folder | In this repository |
|---|---|---|
| Abandoned Asylum pack, by Lukas Bobor | `Assets/Abandoned_Asylum` | Partly |
| Victorian mansion hallway | `Assets/PlayerController/Hallways` | Partly |
| Free Victorian Wallpaper Pack | `Assets/VintageVictorianWallpapersFree` | Partly |
| Hospital Horror Pack, by Dnk_Dev | `Assets/Dnk_Dev` | No |
| Bathroom Pack | `Assets/BathroomPack` | No |
| Vintage Living Room Game Pack (ZNS3D) | `Assets/Scene 1/assets/ZNS3D` | No |
| Antique chandelier, bathroom, and assorted furniture and props | `Assets/Scene 1/assets` | No |
| Alice and White Rabbit character models from *Alice: Madness Returns* | `Assets/Scene 1/assets` | No |
| Walk, jog and jump source animations (Mixamo) | `Assets/Scene 1/animation` | No |

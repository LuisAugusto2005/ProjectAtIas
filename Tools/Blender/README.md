# Player outfit and animation pipeline (Blender 4.2+)

Every player outfit (Greek, Meso, the next levels) is the same base body with different clothes, so all of them share
one skeleton, one humanoid avatar layout, one Animator controller and one set of clips. These scripts turn the
artist's exports into game-ready files. They run in background mode and are deterministic: re-run them whenever an
input changes.

```bash
BLENDER="C:/Program Files/Blender Foundation/Blender 4.2/blender.exe"
"$BLENDER" -b --factory-startup -P Tools/Blender/build_player_outfits.py      # outfits
"$BLENDER" -b --factory-startup -P Tools/Blender/build_player_animations.py   # clips
# preview contact sheets instead of exporting the clips:
"$BLENDER" -b --factory-startup -P Tools/Blender/build_player_animations.py -- --preview <folder> [--only Run,Sprint]
```

Then, with Unity closed: `Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.PlayerAssetsBatch.Rebuild -quit`
(or **Atlas > Player > Rebuild Player Animation Assets** in the editor).

## Files

| Script | Does |
|---|---|
| `player_rig.py` | Shared helpers: import, normalize to game units (metres, facing Unity +Z, soles on the origin, transforms applied, mirrored parts fixed), weight cleanup and transfer, FBX export. |
| `build_player_outfits.py` | `Greek/Body/Greece.fbx` -> `Greek/Body/PlayerGreek.fbx`; `Meso/Meso.glb` (no rig) -> `Meso/Body/PlayerMeso.fbx` + textures. |
| `player_pose.py` | Roll-independent pose solver (world-space joint rotations, two-bone leg IK). |
| `build_player_animations.py` | Procedural Idle / Walk / Run / Sprint on the shared rig -> `Animations/PlayerLocomotion.fbx`. |
| `preview_render.py` | Contact sheets (side / front / three-quarter, checker floor, character moving at clip speed). |

## What the outfit build fixes

- Automatic-weight leaks on the Greek clothes (hip and skirt vertices followed the left foot, up to 38%).
- Tight clothes (shorts, shirt, armour) take the body's weights; the shorts may only follow pelvis and thighs.
- Skin hidden under tight clothes follows the garment and is pulled in 1.2 cm, so it cannot poke through.
- Tablet and strap are skinned to the left forearm; spear and sword become loose props (Unity mounts them on the back).
- The Meso GLB had no armature: it gets the Greek skeleton, body weights copied from the identical Greek body, and
  kilt weights from the Greek skirt.

## Clips (keep in sync with Unity)

| Clip | Frames @60 | Speed | Notes |
|---|---|---|---|
| Idle | 240 | 0 | relaxed stance, one breath, weight shift, glance |
| Walk | 54 | 1.15 m/s | partial stick tilt / speeding up |
| Run | 36 | 3.5 m/s | `PlayerController.walkSpeed` (no Shift): matched pose by pose to a Breath of the Wild run reference |
| Sprint | 32 | 7 m/s | `runSpeed` (Shift): the run's shape, bigger: more lean, higher kick, arms pumping |

Stride = speed x cycle time, so a planted foot moves back at exactly the ground speed. The speeds are also in
`PlayerCharacterAssets.WalkSpeed/RunSpeed/SprintSpeed` (blend thresholds) and `PlayerAnimationAssetTests`.
If you change a gait, change all three.

## Adding an outfit (next levels)

1. Model it on the same base body (same proportions and T-pose) and export FBX (with the rig) or GLB (without).
2. Add a `build_<name>()` in `build_player_outfits.py` modelled on `build_meso` (weights from the Greek body) and list
   its tight garments / rigid parts / props.
3. Add an `Outfit` entry in `Assets/_Atlas/Editor/Player/PlayerCharacterAssets.cs` (model path, material folder,
   prop mounts) and a menu item in `PlayerVisualSetup.cs`.
4. Run the outfit build, rebuild the Unity assets, then **Atlas > Player > Use <Name> Model In Open Scene**.
Name each texture `<Part> Base Color.png` next to the FBX; the Unity setup builds URP materials from them.

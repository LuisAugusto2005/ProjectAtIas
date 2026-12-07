# Player outfit and animation pipeline (Blender 4.2+)

Every player outfit (Greek, Meso, the next levels) is the same base body with different clothes, so all of them share
one skeleton, one humanoid avatar layout, one Animator controller and one set of clips. These scripts turn the
artist's exports into game-ready files. They run in background mode and are deterministic: re-run them whenever an
input changes.

```bash
BLENDER="C:/Program Files/Blender Foundation/Blender 4.2/blender.exe"
"$BLENDER" -b --factory-startup -P Tools/Blender/build_player_outfits.py      # outfits
"$BLENDER" -b --factory-startup -P Tools/Blender/build_player_outfits.py -- --only Japan   # one outfit, others untouched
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
| `build_player_outfits.py` | `Greek/Body/Greece.fbx` -> `Greek/Body/PlayerGreek.fbx`; `Meso/Meso.glb` (no rig) -> `Meso/Body/PlayerMeso.fbx` + textures; `Japanese/Japan.glb` (rigged on the same skeleton) -> `Japanese/Body/PlayerJapan.fbx` + textures; `Brazil/Brazil.glb` (no rig) -> `Brazil/Body/PlayerBrazil.fbx` + textures. `--only <Name>` writes just that outfit. |
| `player_pose.py` | Roll-independent pose solver (world-space joint rotations, two-bone leg IK). |
| `build_player_animations.py` | Procedural Idle / Walk / Run / Sprint on the shared rig -> `Animations/PlayerLocomotion.fbx`. |
| `build_player_battle.py` | The animator's battle clips (`Models/Player/Animations/Battle/Source/<Region><Clip>.fbx` per outfit, `<Clip>.fbx` shared: Remember, Defeat, Victory) -> `Animations/PlayerBattle.fbx` (one take per clip, `Meso_Attack`, `Remember`) + `PlayerBattle.json` (timings, and each weapon's motion from its T-pose spot, frame by frame). Retargeted in world space with the roll each bone has between the animator's rig (the original `Greece.fbx`) and PlayerGreek. `--preview <folder>` renders contact sheets. Then **Atlas > Player > Set Up Battle Animations In Levels**. |
| `build_bosses.py` | The four bosses: `Models/Bosses/<Region>/<Region>Boss.glb` (the team's rigged T-pose models; `MesoBoss.glb` carries the whole wardrobe, the boss is `BaseBody` + `ArmorCape` + the `*MB*` parts) -> `<Name>.fbx` (Gilgamesh, Susanoo, Zeus, Tupa), **rigged**, one skinned mesh on the GLB skeleton, body 1.75 m facing Unity +Z, + `Textures/` + `<Name>.fit.json` (lift for shoes below the body). The four share the skeleton, so the animator's files in `Models/Bosses/Anims/Boss*<Clip>.fbx` become one shared `Models/Bosses/Clips/BossClips.fbx` (retargeted bone by bone in world space: an armature-only FBX has no bind pose). Then **Atlas > Battle > Apply Boss Models To Levels**, which also rebuilds `Boss.controller`. `--only <Region>` converts one boss, `--clips` only the clips. |
| `build_boss_placeholder.py` | `Models/Bosses/Mesopotamia/Placeholder/GilgameshFate.glb` (rigged, T-pose) -> `GilgameshPlaceholder.fbx` + `Textures/`: arms lowered, pose baked, one static mesh, 1.8 m facing Unity +Z. Then **Atlas > Battle > Rebuild Boss Placeholder Prefab**. Delete it with the placeholder. |
| `preview_render.py` | Contact sheets (side / front / three-quarter, checker floor, character moving at clip speed). |

## What the outfit build fixes

- Automatic-weight leaks on the Greek clothes (hip and skirt vertices followed the left foot, up to 38%).
- Tight clothes (shorts, shirt, armour) take the body's weights; the shorts may only follow pelvis and thighs.
- Skin hidden under tight clothes follows the garment and is pulled in 1.2 cm, so it cannot poke through.
- Tablet and strap are skinned to the left forearm; spear and sword become loose props (Unity mounts them on the back).
- The Meso GLB had no armature: it gets the Greek skeleton, body weights copied from the identical Greek body, and
  kilt weights from the Greek skirt.
- The Japan GLB came rigged on the shared skeleton: its armatures are dropped and the clothes keep their own weights
  (leaks cleaned); the body takes the Greek body weights. Its tablet and strap were 32 cm too far down the arm (over
  the hand) and are moved to the Greek position. The hakama follows each leg like wide trousers, with a
  narrow 3 cm blend down the middle (a wide one uncovers the shin when the heel kicks up). The body faces it hides
  become `LegsJ`, a mesh in the hakama's shaded colour, so the gap between the two halves shows "inside of the
  trousers", not skin. Hat and mask are rigid on the head; the katana (a bare blade in the source) gets a simple
  black scabbard and becomes a prop (Unity mounts it at the left hip).
- The Brazil GLB had no armature, like Meso: body, top, shoulder pads and sandals take the Greek body weights, the
  skirt takes the Greek skirt weights below the waist; feathers, hair, mask (head), leaf collar (chest), arm and leg
  bands, bead strings, tablet and strap ride rigidly on one bone each; bow and arrow become props (Unity carries them
  on the back).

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

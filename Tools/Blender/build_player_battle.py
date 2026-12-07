"""Moves the animator's battle clips for the player onto the shared outfit rig, and works out where each weapon is held.

    "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" -b --factory-startup -P Tools/Blender/build_player_battle.py
    ... -- --preview <folder>     also renders a contact sheet per outfit and clip, weapon in hand

Input: Models/Player/Animations/Battle/Source/*.fbx, the animator's files.
- <Region><Clip>.fbx (MesoAttack, GreeceIdle, BrazilHit...) belongs to one outfit;
- <Clip>.fbx with no region (Remember, Defeat, Victory) is the same for all four.
Each file is the shared player skeleton (49 bones, the original source scale: 0.5 x the source units, facing +X),
plus, for a region, one small armature per weapon: the weapon was rigged in place with Blender's default bone (one
unit long, standing up from the weapon's own spot, roll 0), so its pose relative to that rest moves the outfit's prop
from where it stands in the T-pose to where the hand has it.

Output:
- Models/Player/Animations/PlayerBattle.fbx: the skeleton (+ the bare body, for a clean bind pose) with one take per
  clip, named <Outfit>_<Clip> (Meso_Attack) or just <Clip> for the shared ones. Unity imports it as Humanoid with the
  Greek avatar, like PlayerLocomotion.fbx.
- Models/Player/Animations/PlayerBattle.json: per outfit and clip, the length, when the blow lands ("impact") or the
  arrow leaves ("release"), and per prop, frame by frame, the rigid motion (game space: metres, Z up, facing -Y) that
  takes the prop from its T-pose spot in the outfit model to where the animator has it; per prop, the hand that holds
  it. The shared Remember has "raised" (the bracelet is up) and "release" (the memory leaves, on the push forward);
  the shared Defeat has "down" (the body has reached the ground).
  Unity (PlayerCharacterAssets.BuildBattleKits) turns the motions into poses relative to that hand.

The clips are moved bone by bone in world space, not copied curve by curve: an armature-only FBX has no bind pose, so
Blender reads its first frame as the rest pose and the curves alone would not mean the same thing on our skeleton.
The animator's rig is the artist's original (Greek/Body/Greece.fbx), whose bone axes differ from PlayerGreek's for a
few bones (the outfit build changed their roll: Pelvis, shoulder.R, the right hand's fingers): each bone's turn
between the two T-poses is applied on top, so the joints land within a millimetre of the animator's.
"""

import glob
import json
import math
import os
import re
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import player_rig as R  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PLAYER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Player")
SOURCE = os.path.join(PLAYER, "Animations", "Battle", "Source")
OUTPUT = os.path.join(PLAYER, "Animations", "PlayerBattle.fbx")
DATA = os.path.join(PLAYER, "Animations", "PlayerBattle.json")
RIG = os.path.join(PLAYER, "Greek", "Body", "PlayerGreek.fbx")
# The animator worked on the artist's original rig (same bone rolls, same place in the world); the outfit build gave a
# few bones of PlayerGreek another roll (Pelvis, Chest, hand.R...). The original's T-pose says how each bone turned.
REFERENCE = os.path.join(PLAYER, "Greek", "Body", "Greece.fbx")

# File prefix -> (outfit name in Unity, outfit model, props the animator rigged)
OUTFITS = {
    "Meso": ("Meso", os.path.join(PLAYER, "Meso", "Body", "PlayerMeso.fbx"), ["Sword"]),
    "Greece": ("Greek", os.path.join(PLAYER, "Greek", "Body", "PlayerGreek.fbx"), ["Spear"]),
    "Japan": ("Japan", os.path.join(PLAYER, "Japanese", "Body", "PlayerJapan.fbx"), ["Katana"]),
    "Brazil": ("Brazil", os.path.join(PLAYER, "Brazil", "Body", "PlayerBrazil.fbx"), ["Bow", "Arrow"]),
}
PROJECTILES = {"Arrow"}   # leaves the hand during the attack: Unity flies a copy to the boss
HANDS = ("hand.L", "hand.R")
# Blender's default bone, standing up: bone Y along +Z, bone X along +X.
DEFAULT_BONE = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def split_name(path):
    """MesoAttack.fbx -> ("Meso", "Attack"); Remember.fbx -> (None, "Remember")."""
    name = os.path.splitext(os.path.basename(path))[0]
    for prefix in OUTFITS:
        if name.startswith(prefix) and len(name) > len(prefix):
            return prefix, name[len(prefix):]
    return None, name


def take_name(prefix, clip):
    return f"{OUTFITS[prefix][0]}_{clip}" if prefix else clip


def to_game(floor):
    """Source world -> game space (metres, facing -Y, soles on z = 0), as player_rig.normalize does for the outfits."""
    k = R.SOURCE_TO_METRES
    return Matrix.Translation((0, 0, floor)) @ Matrix.Diagonal((k, k, k, 1.0)) @ Matrix.Rotation(-math.pi / 2, 4, 'Z')


def import_source(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    body = next((o for o in new if o.type == 'ARMATURE' and "Pelvis" in o.data.bones), None)
    weapons = [o for o in new if o.type == 'ARMATURE' and o is not body]
    return new, body, weapons


def frames_of(arm):
    action = arm.animation_data.action
    return int(action.frame_range[0]), int(action.frame_range[1])


def reference(rig):
    """Where the outfit build put the original's ground (as player_rig.normalize: lowest vertex on z = 0), and per bone
    the turn from the original's bone axes to the rig's, both in game space."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=REFERENCE)
    new = [o for o in bpy.data.objects if o not in before]
    original = next(o for o in new if o.type == 'ARMATURE' and "Pelvis" in o.data.bones)
    floor = -min((to_game(0.0) @ ob.matrix_world @ v.co).z for ob in new if ob.type == 'MESH' for v in ob.data.vertices)
    game = to_game(floor)
    turns = {}
    for bone in rig.data.bones:
        mine = (rig.matrix_world @ bone.matrix_local).to_quaternion()
        theirs = (game @ original.matrix_world @ original.data.bones[bone.name].matrix_local).to_quaternion()
        turns[bone.name] = theirs.inverted() @ mine
    miss = (game @ original.matrix_world @ original.data.bones["Pelvis"].head_local
            - rig.matrix_world @ rig.data.bones["Pelvis"].head_local).length
    rolled = sorted(((round(math.degrees(q.angle)), b) for b, q in turns.items() if q.angle > math.radians(2)), reverse=True)
    print(f"[battle] reference: ground {floor:+.4f}, pelvis {miss * 1000:.1f} mm off, bones with another roll: {rolled[:8]}")
    placement = original.matrix_world.copy()
    for ob in new:
        bpy.data.objects.remove(ob)
    return floor, turns, placement


def floor_from_feet(src, rig_ankle, first, last):
    """The z shift that puts the lowest ankle of the clip at the rest pose's ankle height (feet on the ground)."""
    scene = bpy.context.scene
    low = 1e9
    for f in range(first, last + 1):
        scene.frame_set(f)
        for side in ("L", "R"):
            low = min(low, (to_game(0.0) @ src.matrix_world @ src.pose.bones[f"foot.{side}"].head).z)
    return rig_ankle - low


def retarget(rig, src, game, name, turns):
    """Every bone of the rig takes the rotation the animator's bone has in the world (turned from the original's bone
    axes to the rig's); the pelvis also its place."""
    scene = bpy.context.scene
    order = [b.name for b in rig.data.bones]  # parents before children
    first, last = frames_of(src)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    inverse = rig.matrix_world.inverted()
    worst = (0.0, "")
    for frame in range(first, last + 1):
        scene.frame_set(frame)
        for bone in order:
            loc, rot, _ = (game @ src.matrix_world @ src.pose.bones[bone].matrix).decompose()
            rot = rot @ turns[bone]
            pb = rig.pose.bones[bone]
            pb.matrix = inverse @ Matrix.LocRotScale(loc, rot, Vector((1.0, 1.0, 1.0)))
            if bone != "Pelvis":
                pb.location = (0.0, 0.0, 0.0)  # bone lengths stay the rig's
            bpy.context.view_layer.update()
        for bone in ("hand.L", "hand.R", "foot.L", "foot.R", "Head"):
            want = game @ src.matrix_world @ src.pose.bones[bone].head
            got = rig.matrix_world @ rig.pose.bones[bone].head
            worst = max(worst, ((want - got).length, bone))
        for pb in rig.pose.bones:
            pb.rotation_mode = 'QUATERNION'
            for path in ("location", "rotation_quaternion", "scale"):
                pb.keyframe_insert(path, frame=frame - first)
    action.frame_range = (0, last - first)
    return action, worst


def weapon_track(weapon, game, first, last):
    """Per frame, the rigid motion (game space) that takes the prop from its T-pose spot to where the animator has it."""
    scene = bpy.context.scene
    root = next(b for b in weapon.pose.bones if b.parent is None)
    inverse = game.inverted()
    rest = weapon.matrix_world @ DEFAULT_BONE
    track = []
    for frame in range(first, last + 1):
        scene.frame_set(frame)
        posed = weapon.matrix_world @ root.matrix
        track.append(game @ posed @ rest.inverted() @ inverse)
    return track


def prop_rests(outfit_model, names):
    """The props' T-pose placement and tip in game space, read from the outfit model."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=outfit_model)
    new = [o for o in bpy.data.objects if o not in before]
    result = {}
    for name in names:
        ob = next(o for o in new if o.type == 'MESH' and o.name.split(".")[0] == name)
        pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
        top = max(pts, key=lambda p: p.z)
        bottom = min(pts, key=lambda p: p.z)
        result[name] = {"matrix": ob.matrix_world.copy(), "top": top, "bottom": bottom, "centre": sum(pts, Vector()) / len(pts)}
    for ob in new:
        bpy.data.objects.remove(ob)
    return result


def match_weapons(weapons, rests, game):
    """The animator's weapon armatures stand where the props stand in the T-pose: pair them by that spot."""
    pairs = {}
    for name, rest in rests.items():
        best = min(weapons, key=lambda w: abs((game @ w.matrix_world.translation).x - rest["centre"].x)
                   + abs((game @ w.matrix_world.translation).y - rest["centre"].y))
        pairs[name] = best
    return pairs


def hand_matrices(rig, first_frame, count):
    scene = bpy.context.scene
    out = {h: [] for h in HANDS}
    for i in range(count):
        scene.frame_set(first_frame + i)
        for h in HANDS:
            out[h].append(rig.matrix_world @ rig.pose.bones[h].matrix)
    return out


def rows(m):
    """The top three rows of a rigid transform, row by row (the fourth is 0 0 0 1)."""
    return [round(m[r][c], 5) for r in range(3) for c in range(4)]


def build():
    R.reset_scene()
    scene = bpy.context.scene
    objects = R.import_model(RIG)
    rig = R.find_rig(objects)
    rig_ankle = (rig.matrix_world @ rig.data.bones["foot.L"].head_local).z
    ground, turns, placement = reference(rig)
    fps = None
    files = sorted(glob.glob(os.path.join(SOURCE, "*.fbx")))
    by_outfit = {}
    for path in files:
        prefix, clip = split_name(path)
        by_outfit.setdefault(prefix, []).append((clip, path))

    actions, data, report = {}, {"fps": None, "outfits": {}, "shared": {}}, []
    tracks = {}  # take -> {prop: [matrix per frame]}
    for prefix, clips in by_outfit.items():
        # The outfit's own Idle sets where the ground is for all its clips (they share the armature's placement).
        clips.sort(key=lambda c: (c[0] != "Idle", c[0]))
        floor = None
        rests = prop_rests(OUTFITS[prefix][1], OUTFITS[prefix][2]) if prefix else {}
        outfit = {"clips": {}, "props": {}}
        held = {name: {h: [] for h in HANDS} for name in rests}
        for clip, path in clips:
            new, src, weapons = import_source(path)
            if src is None or src.animation_data is None or src.animation_data.action is None:
                print(f"[battle] skipped {os.path.basename(path)}: no animated player armature in it")
                for ob in new:
                    bpy.data.objects.remove(ob)
                continue
            fps = fps or scene.render.fps
            first, last = frames_of(src)
            if max(abs(a - b) for ra, rb in zip(src.matrix_world, placement) for a, b in zip(ra, rb)) > 1e-3:
                print(f"[battle] warning: {os.path.basename(path)} moved the armature; the ground may be off")
            floor = ground
            feet = floor_from_feet(src, rig_ankle, first, last)
            game = to_game(floor)
            name = take_name(prefix, clip)
            action, worst = retarget(rig, src, game, name, turns)
            actions[name] = action
            count = last - first + 1
            hands = hand_matrices(rig, 0, count)
            info = {"length": round((count - 1) / scene.render.fps, 4), "frames": count}
            scene.frame_set(0)
            start = rig.matrix_world @ rig.pose.bones["Pelvis"].head
            reach = 0.0
            for f in range(count):
                scene.frame_set(f)
                reach = max(reach, -((rig.matrix_world @ rig.pose.bones["Pelvis"].head) - start).y)
            info["forward"] = round(reach, 3)
            if prefix is None and clip == "Remember":
                # A memory is raised on the bracelet's forearm (the left one) and let go on the push forward.
                wrist = []
                for f in range(count):
                    scene.frame_set(f)
                    wrist.append(rig.matrix_world @ rig.pose.bones["hand.L"].head)
                low, top = wrist[0].z, max(p.z for p in wrist)
                raised = next(f for f in range(count) if wrist[f].z >= low + (top - low) * 0.9)
                push = max(range(raised + 1, count), key=lambda f: wrist[f - 1].y - wrist[f].y)  # forward is -Y
                info["raised"] = round(raised / scene.render.fps, 4)
                info["release"] = round(push / scene.render.fps, 4)
            if prefix is None and clip == "Defeat":
                # The body is down once the pelvis has come within 3 cm of its lowest: the camera can hold from there.
                hips = []
                for f in range(count):
                    scene.frame_set(f)
                    hips.append((rig.matrix_world @ rig.pose.bones["Pelvis"].head).z)
                info["down"] = round(next(f for f in range(count) if hips[f] <= min(hips) + 0.03) / scene.render.fps, 4)
                report.append(f"Defeat: pelvis {hips[0]:.2f} m -> {min(hips):.2f} m")

            pairs = match_weapons(weapons, rests, game) if weapons and rests else {}
            tracks[name] = {}
            for prop, weapon in pairs.items():
                track = weapon_track(weapon, game, first, last)
                tracks[name][prop] = track
                rest = rests[prop]
                placed = [m @ rest["matrix"] for m in track]
                tips = [m @ rest["top"] for m in track]
                for h in HANDS:
                    rel = [hands[h][f].inverted() @ placed[f] for f in range(count)]
                    held[prop][h].extend(rel if prop not in PROJECTILES else rel[:max(1, count // 3)])
                if prop in PROJECTILES and clip == "Attack":
                    grip = min(HANDS, key=lambda h: (hands[h][0].translation - placed[0].translation).length)
                    gaps = [(hands[grip][f].translation - placed[f].translation).length for f in range(count)]
                    release = next((f for f in range(count) if gaps[f] > gaps[0] + 0.5), count - 1)
                    back = next((f for f in range(release, count) if gaps[f] < gaps[0] + 0.5), count - 1)
                    info["release"] = round(release / scene.render.fps, 4)
                    info["nocked"] = round(back / scene.render.fps, 4)  # the next arrow is in the hand again
                if prop not in PROJECTILES and clip == "Attack" and not PROJECTILES & set(rests):
                    speeds = [(tips[f + 1] - tips[f - 1]).length for f in range(1, count - 1)]
                    peak = 1 + max(range(len(speeds)), key=lambda i: speeds[i])
                    info["impact"] = round(peak / scene.render.fps, 4)
                info.setdefault("props", {})[prop] = [rows(m) for m in track]
                outfit["props"].setdefault(prop, {})
            for ob in new:
                bpy.data.objects.remove(ob)
            (outfit["clips"] if prefix else data["shared"])[clip] = info
            report.append(f"{name}: {count} frames ({info['length']:.2f} s), lowest ankle {(floor - feet) * 100:+.1f} cm, worst joint miss "
                          f"{worst[0] * 100:.1f} cm ({worst[1]}), forward {reach:.2f} m"
                          + (f", impact {info['impact']:.2f} s" if "impact" in info else "")
                          + (f", raised {info['raised']:.2f} s" if "raised" in info else "")
                          + (f", release {info['release']:.2f} s" if "release" in info else "")
                          + (f", down {info['down']:.2f} s" if "down" in info else "")
                          + (f", next arrow {info['nocked']:.2f} s" if "nocked" in info else ""))
        for prop, by_hand in held.items():
            if prop not in outfit["props"]:
                continue

            def drift(rels):
                if not rels:
                    return 1e9
                mean = sum((m.translation for m in rels), Vector()) / len(rels)
                return max((m.translation - mean).length for m in rels)
            hand = min(HANDS, key=lambda h: drift(by_hand[h]))
            outfit["props"][prop]["hand"] = hand
            outfit["props"][prop]["projectile"] = prop in PROJECTILES
            report.append(f"  {OUTFITS[prefix][0]} {prop}: held in {hand}, drift {drift(by_hand[hand]) * 100:.1f} cm "
                          f"(other hand {drift(by_hand[[h for h in HANDS if h != hand][0]]) * 100:.1f} cm)")
        if prefix:
            data["outfits"][OUTFITS[prefix][0]] = outfit
    data["fps"] = fps
    return rig, objects, actions, tracks, data, report


def for_unity(data):
    """Lists instead of dictionaries (Unity's JsonUtility reads no dictionaries); -1 = not in this clip."""
    def clip(kind, take, info):
        return {"kind": kind, "take": take, "length": info["length"], "frames": info["frames"],
                "forward": info["forward"], "impact": info.get("impact", -1), "release": info.get("release", -1),
                "nocked": info.get("nocked", -1), "raised": info.get("raised", -1), "down": info.get("down", -1),
                "tracks": [{"prop": p, "matrices": [x for m in ms for x in m]} for p, ms in info.get("props", {}).items()]}
    return {
        "fps": data["fps"],
        "outfits": [{"name": name,
                     "props": [{"name": p, "hand": v["hand"], "projectile": v["projectile"]} for p, v in o["props"].items()],
                     "clips": [clip(kind, f"{name}_{kind}", info) for kind, info in o["clips"].items()]}
                    for name, o in data["outfits"].items()],
        "shared": [clip(kind, kind, info) for kind, info in data["shared"].items()],
    }


def export(rig, objects, actions):
    body = next(o for o in objects if o.type == 'MESH' and o.name.split(".")[0] == "BaseBody")
    for ob in [o for o in objects if o is not rig and o is not body]:
        bpy.data.objects.remove(ob)
    plain = bpy.data.materials.new("BaseBody")
    body.data.materials.clear()
    body.data.materials.append(plain)
    rig.animation_data.action = None
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    for act in actions.values():
        track = rig.animation_data.nla_tracks.new()
        track.name = act.name
        track.strips.new(act.name, int(act.frame_range[0]), act)
        track.mute = True
    R.export_fbx(OUTPUT, [rig, body], animations=True)


def preview(actions, tracks, folder):
    """One sheet per take: the outfit itself, weapon in hand, front and side, eight moments of the clip."""
    import numpy as np
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = 260, 340
    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 2.8
    scene.collection.objects.link(cam)
    scene.camera = cam
    for prefix, (outfit, model, props) in list(OUTFITS.items()) + [(None, ("Shared", RIG, []))]:
        takes = [n for n in actions if (n.startswith(outfit + "_") if prefix else "_" not in n)]
        if not takes:
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=model)
        new = [o for o in bpy.data.objects if o not in before]
        for ob in before:
            ob.hide_render = True  # the export rig, still in the scene
        arm = next(o for o in new if o.type == 'ARMATURE')
        arm.animation_data_create()
        meshes = {o.name.split(".")[0]: o for o in new if o.type == 'MESH'}
        rests = {p: meshes[p].matrix_world.copy() for p in props if p in meshes}
        for take in takes:
            act = actions[take]
            arm.animation_data.action = act
            count = int(act.frame_range[1]) + 1
            tiles = []
            for label, pos in (("front", (0.0, -6.0, 1.0)), ("side", (6.0, 0.0, 1.0))):
                cam.location = pos
                cam.rotation_euler = (Vector((0, 0, 1.0)) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
                row = []
                for i in range(8):
                    f = round(i * (count - 1) / 7)
                    scene.frame_set(f)
                    for p, rest in rests.items():
                        track = tracks.get(take, {}).get(p)
                        meshes[p].matrix_world = (track[f] if track else Matrix.Identity(4)) @ rest
                    path = os.path.join(folder, "_tile.png")
                    scene.render.filepath = path
                    bpy.ops.render.render(write_still=True)
                    img = bpy.data.images.load(path)
                    row.append(np.array(img.pixels[:]).reshape(img.size[1], img.size[0], 4))
                    bpy.data.images.remove(img)
                tiles.append(np.concatenate(row, axis=1))
            sheet = np.concatenate(tiles[::-1], axis=0)
            out = bpy.data.images.new(take, sheet.shape[1], sheet.shape[0], alpha=True)
            out.pixels = sheet.ravel()
            out.filepath_raw = os.path.join(folder, f"{take}.png")
            out.file_format = 'PNG'
            out.save()
            bpy.data.images.remove(out)
        for ob in new:
            bpy.data.objects.remove(ob)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    folder = argv[argv.index("--preview") + 1] if "--preview" in argv else None
    rig, objects, actions, tracks, data, report = build()
    print("\n".join("[battle] " + line for line in report))
    if folder:
        preview(actions, tracks, folder)
    export(rig, objects, actions)
    with open(DATA, "w", encoding="utf-8") as f:
        json.dump(for_unity(data), f, separators=(",", ":"))
    print(f"[battle] wrote {OUTPUT} ({len(actions)} takes) and {DATA}")


if __name__ == "__main__":
    main()

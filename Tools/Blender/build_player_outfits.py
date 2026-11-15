"""Builds the game-ready player outfits from the artist exports.

    blender -b --factory-startup -P Tools/Blender/build_player_outfits.py

Inputs (artist exports, left untouched):
    Assets/_Atlas/Models/Player/Greek/Body/Greece.fbx   rigged Greek outfit (source of the shared skeleton)
    Assets/_Atlas/Models/Player/Meso/Meso.glb           Mesopotamian outfit, same base body, exported without a rig
Outputs:
    Assets/_Atlas/Models/Player/Greek/Body/PlayerGreek.fbx
    Assets/_Atlas/Models/Player/Meso/Body/PlayerMeso.fbx  (+ "<Part> Base Color.png" textures unpacked from the GLB)

Both outputs share one armature (same bone names, same rest pose), in metres, facing Unity +Z, feet on the origin.
Fixes on the way: foot/shin/thigh weight leaks on the Greek clothes, rigid tablet/strap skinned to the left forearm,
weapons turned into loose props (Unity mounts them on the back).
To add an outfit: export it from the same base body, then add a build_* function like build_meso below.
"""
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import player_rig as rig  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PLAYER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Player")
GREEK_SOURCE = os.path.join(PLAYER, "Greek", "Body", "Greece.fbx")
GREEK_OUT = os.path.join(PLAYER, "Greek", "Body", "PlayerGreek.fbx")
MESO_SOURCE = os.path.join(PLAYER, "Meso", "Meso.glb")
MESO_DIR = os.path.join(PLAYER, "Meso", "Body")
MESO_OUT = os.path.join(MESO_DIR, "PlayerMeso.fbx")

_NOT_TORSO = {"leg.L", "leg.R", "foot.L", "foot.R"}
# Tight clothes take the body's weights (skirt and cape keep their own), limited to the bones they can follow:
# shorts end above the knee, so a shin influence would drag their hem inward whenever the knee bends.
GREEK_TIGHT = {
    "Shorts": {"Pelvis", "Torso", "thigh.L", "thigh.R"},
    "Shirt": set(rig.DEFORM_BONES) - _NOT_TORSO,
    "Armor": set(rig.DEFORM_BONES) - _NOT_TORSO,
    "ArmorB": set(rig.DEFORM_BONES) - _NOT_TORSO,
}
# Skin hidden under these follows them and is pulled in a little (loose skirt/cape/kilt not included).
GREEK_COVERING = tuple(GREEK_TIGHT) + ("LegL", "LegR", "FootL", "FootR", "Belt")
MESO_COVERING = ("Shirt", "Vest", "Sash", "LegWrapL", "LegWrapR", "ShoesL", "ShoesR", "Tape")

REPORT = []


def build_greek():
    objects = rig.import_model(GREEK_SOURCE)
    arm = rig.find_rig(objects)
    arm.name = arm.data.name = rig.ARMATURE_NAME
    to_game = rig.normalize(objects)

    spear = bpy.data.objects["Spear"]
    rig.make_prop(spear)
    for ob in [o for o in objects if o.type == 'ARMATURE' and o is not arm]:  # the spear's one-bone rig
        bpy.data.objects.remove(ob)
    rig.purge_orphans()

    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and o is not spear]
    for ob in meshes:
        rig.clean_leg_weights(ob, arm, REPORT)
        rig.bind_to_rig(ob, arm)
    # Tight clothes follow the skin under them exactly, otherwise the body pokes through when the legs swing.
    body = rig.WeightSource(bpy.data.objects["BaseBody"])
    for name, allowed in GREEK_TIGHT.items():
        ob = bpy.data.objects[name]
        weights = []
        for v in ob.data.vertices:
            w, _ = body.sample(v.co)
            w = rig.limit_and_normalize({n: x for n, x in w.items() if n in allowed})
            weights.append(w or {rig.nearest_bone(arm, v.co): 1.0})
        rig.write_weights(ob, weights)
    body.free()
    rig.fit_skin_under(bpy.data.objects["BaseBody"], [(bpy.data.objects[n], -1.0) for n in GREEK_COVERING],
                       report=REPORT)
    rig.assign_part_materials(meshes + [spear], os.path.dirname(GREEK_SOURCE))
    rig.export_fbx(GREEK_OUT, [arm, spear] + meshes)
    REPORT.append(f"wrote {GREEK_OUT}")
    return arm, to_game


def unpack_textures(objects, folder):
    """Writes each mesh's base colour image as '<mesh> Base Color.png' (bytes as packed in the GLB)."""
    os.makedirs(folder, exist_ok=True)
    for ob in objects:
        image = None
        for slot in ob.material_slots:
            if slot.material and slot.material.use_nodes:
                for node in slot.material.node_tree.nodes:
                    if node.type == 'TEX_IMAGE' and node.image is not None:
                        image = node.image
                        break
            if image:
                break
        if image is None or image.packed_file is None:
            REPORT.append(f"{ob.name}: no packed texture")
            continue
        path = os.path.join(folder, f"{ob.name} Base Color.png")
        with open(path, "wb") as f:
            f.write(image.packed_file.data)


def build_meso(arm, to_game):
    # Weight sources: the cleaned Greek body (skin) and skirt (cloth that already follows the legs well).
    body_src = bpy.data.objects["BaseBody"]
    skirt_src = bpy.data.objects["Skirt"]
    body_src.name = body_src.data.name = "_src_BaseBody"
    skirt_src.name = skirt_src.data.name = "_src_Skirt"
    keep = {arm, body_src, skirt_src}
    for ob in [o for o in bpy.data.objects if o not in keep]:
        bpy.data.objects.remove(ob)
    rig.purge_orphans()

    objects = rig.import_model(MESO_SOURCE)
    for ob in objects:
        ob.name = rig.strip_suffix(ob.name)
        if ob.type == 'MESH':
            ob.data.name = ob.name
    rig.normalize(objects, to_game)
    unpack_textures([o for o in objects if o.type == 'MESH'], MESO_DIR)

    body, skirt = rig.WeightSource(body_src), rig.WeightSource(skirt_src)
    hips = rig.joint_heights(arm)["hip"]
    waist_lo, waist_hi = hips + 0.03, hips + 0.09  # below: skirt weights, above: body weights
    sword = bpy.data.objects["Sword"]
    meshes = [o for o in objects if o.type == 'MESH' and o is not sword]
    for ob in meshes:
        if ob.name == "Crown":
            rig.rigid_bind(ob, arm, "Head")
            continue
        if ob.name in ("Strap", "Tablet"):
            rig.rigid_bind(ob, arm, "lower_arm.L")
            continue
        uses_skirt = ob.name in ("Shirt", "Sash")
        weights = []
        for v in ob.data.vertices:
            w, _ = body.sample(v.co)
            if uses_skirt and v.co.z < waist_hi:
                s, _ = skirt.sample(v.co)
                t = 1.0 - rig._fade(v.co.z, waist_lo, waist_hi)  # 0 at the skirt, 1 at the waist
                w = {n: s.get(n, 0.0) * (1 - t) + w.get(n, 0.0) * t for n in set(s) | set(w)}
            w = rig.limit_and_normalize({n: x for n, x in w.items() if n in rig.DEFORM_BONES})
            weights.append(w or {rig.nearest_bone(arm, v.co): 1.0})
        rig.write_weights(ob, weights)
        rig.bind_to_rig(ob, arm)
    body.free()
    skirt.free()
    rig.make_prop(sword)
    bpy.data.objects.remove(body_src)
    bpy.data.objects.remove(skirt_src)
    # The kilt (lower part of Shirt, fringe of Sash) is loose: thighs under it must keep following the legs.
    covering = [(bpy.data.objects[n], waist_hi if n in ("Shirt", "Sash") else -1.0) for n in MESO_COVERING]
    rig.fit_skin_under(bpy.data.objects["BaseBody"], covering, report=REPORT)

    rig.assign_part_materials(meshes + [sword], MESO_DIR)
    rig.export_fbx(MESO_OUT, [arm, sword] + meshes)
    REPORT.append(f"wrote {MESO_OUT}")


def main():
    rig.reset_scene()
    arm, to_game = build_greek()
    build_meso(arm, to_game)
    print("\n".join("[outfits] " + line for line in REPORT))


main()

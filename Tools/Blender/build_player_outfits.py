"""Builds the game-ready player outfits from the artist exports.

    blender -b --factory-startup -P Tools/Blender/build_player_outfits.py [-- --only Japan]

Inputs (artist exports, left untouched):
    Assets/_Atlas/Models/Player/Greek/Body/Greece.fbx   rigged Greek outfit (source of the shared skeleton)
    Assets/_Atlas/Models/Player/Meso/Meso.glb           Mesopotamian outfit, same base body, exported without a rig
    Assets/_Atlas/Models/Player/Japanese/Japan.glb      Japanese outfit, rigged by the artist on the same skeleton
Outputs:
    Assets/_Atlas/Models/Player/Greek/Body/PlayerGreek.fbx
    Assets/_Atlas/Models/Player/Meso/Body/PlayerMeso.fbx  (+ "<Part> Base Color.png" textures unpacked from the GLB)
    Assets/_Atlas/Models/Player/Japanese/Body/PlayerJapan.fbx  (+ textures, same convention)

All outputs share one armature (same bone names, same rest pose), in metres, facing Unity +Z, feet on the origin.
Fixes on the way: foot/shin/thigh weight leaks on the Greek clothes, rigid tablet/strap skinned to the left forearm
(Japan.glb had them 32 cm too far down the arm, over the hand: moved back to the Greek position), weapons turned
into loose props (Unity mounts them on the back, the katana at the hip).
`--only <Name>[,<Name>]` writes only those outfits (the Greek build still runs in memory: it provides the skeleton
and the weight sources), so re-running for one outfit does not rewrite the others' FBX files.
To add an outfit: export it from the same base body, then add a build_* function like build_meso below.
"""
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import player_rig as rig  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PLAYER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Player")
GREEK_SOURCE = os.path.join(PLAYER, "Greek", "Body", "Greece.fbx")
GREEK_OUT = os.path.join(PLAYER, "Greek", "Body", "PlayerGreek.fbx")
MESO_SOURCE = os.path.join(PLAYER, "Meso", "Meso.glb")
MESO_DIR = os.path.join(PLAYER, "Meso", "Body")
MESO_OUT = os.path.join(MESO_DIR, "PlayerMeso.fbx")
JAPAN_SOURCE = os.path.join(PLAYER, "Japanese", "Japan.glb")
JAPAN_DIR = os.path.join(PLAYER, "Japanese", "Body")
JAPAN_OUT = os.path.join(JAPAN_DIR, "PlayerJapan.fbx")
BRAZIL_SOURCE = os.path.join(PLAYER, "Brazil", "Brazil.glb")
BRAZIL_DIR = os.path.join(PLAYER, "Brazil", "Body")
BRAZIL_OUT = os.path.join(BRAZIL_DIR, "PlayerBrazil.fbx")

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
# The hakama ("Dress") is loose below the waist: only its waistband covers skin.
JAPAN_COVERING = ("Kimono", "SashJ", "ShoesLJ", "ShoesRJ", "Dress")
# Brazil: the top and shoulder pads are tight; the skirt is loose below the waist (only its waistband covers skin).
BRAZIL_TIGHT = ("ShirtB", "ShoulderPadsB", "SandaliaL", "SandaliaR")
BRAZIL_COVERING = BRAZIL_TIGHT + ("SkirtB",)
# Rigid ornaments and the bone each one rides on (+y in the source is the character's left).
BRAZIL_RIGID = {
    "Feathers": "Head", "Hair": "Head", "MaskB": "Head", "Leaves": "Chest",
    "BandA": "upper_arm.L", "BandL": "leg.L", "BraceletsL": "leg.L", "BraceletsR": "leg.R",
    "PearlsL": "lower_arm.L", "PearlsR": "lower_arm.R", "Strap": "lower_arm.L", "Tablet": "lower_arm.L",
}
# Half width (m) of the band down the front and back of the hakama where the left and right leg weights blend.
# The artist's weights switch from one leg to the other between two vertices, so the centre column of faces would
# tear open whenever the legs part. Kept narrow: a wide band pulls the inner half of each leg's tube towards the
# other leg and uncovers the shin when the heel kicks up.
HAKAMA_BLEND = 0.03
# The hakama is one tube around both legs, split in two halves that follow each leg like wide trousers. When the
# legs part, the gap between the halves shows the far leg's inner side, so the skin it hides (from just above the
# hem to the hips, metres above the soles) becomes its own dark mesh: it reads as the inside of the trousers.
HIDDEN_LEGS = (0.12, None)  # None = the hip joint height
HIDDEN_LEGS_SHADE = 0.75    # x the hakama's average colour (the inside is in shadow)

REPORT = []
# Centres of the arm device (tablet and strap) on the Greek outfit, in game space: the other outfits use the same
# meshes, and Japan.glb has them shifted 1.71 source units down the arm, past the wrist onto the back of the hand.
ARM_DEVICE = ("Tablet", "Strap")
ARM_DEVICE_REF = {}


def mesh_centre(ob):
    from mathutils import Vector
    lo = Vector((min(v.co[i] for v in ob.data.vertices) for i in range(3)))
    hi = Vector((max(v.co[i] for v in ob.data.vertices) for i in range(3)))
    return (lo + hi) / 2


def build_greek(write=True):
    objects = rig.import_model(GREEK_SOURCE)
    arm = rig.find_rig(objects)
    arm.name = arm.data.name = rig.ARMATURE_NAME
    to_game = rig.normalize(objects)
    for ob in objects:
        if ob.type == 'MESH' and rig.strip_suffix(ob.name) in ARM_DEVICE:
            ARM_DEVICE_REF[rig.strip_suffix(ob.name)] = mesh_centre(ob)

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
    if write:
        rig.export_fbx(GREEK_OUT, [arm, spear] + meshes)
        REPORT.append(f"wrote {GREEK_OUT}")
    return arm, to_game


def keep_weight_sources(arm):
    """Keeps the cleaned Greek body (skin) and skirt (cloth that already follows the legs well) as weight sources
    for the other outfits, and removes everything else but the armature."""
    body_src = bpy.data.objects["BaseBody"]
    skirt_src = bpy.data.objects["Skirt"]
    body_src.name = body_src.data.name = "_src_BaseBody"
    skirt_src.name = skirt_src.data.name = "_src_Skirt"
    keep = {arm, body_src, skirt_src}
    for ob in [o for o in bpy.data.objects if o not in keep]:
        bpy.data.objects.remove(ob)
    rig.purge_orphans()
    return body_src, skirt_src


def remove_outfit(objects):
    """Clears an exported outfit so the next import gets clean names (BaseBody, Strap, Tablet...)."""
    for ob in objects:
        if ob.name in bpy.data.objects:
            bpy.data.objects.remove(ob)
    rig.purge_orphans()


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


def build_meso(arm, to_game, body_src, skirt_src):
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
    # The kilt (lower part of Shirt, fringe of Sash) is loose: thighs under it must keep following the legs.
    covering = [(bpy.data.objects[n], waist_hi if n in ("Shirt", "Sash") else -1.0) for n in MESO_COVERING]
    rig.fit_skin_under(bpy.data.objects["BaseBody"], covering, report=REPORT)

    rig.assign_part_materials(meshes + [sword], MESO_DIR)
    rig.export_fbx(MESO_OUT, [arm, sword] + meshes)
    REPORT.append(f"wrote {MESO_OUT}")
    remove_outfit(objects)


def mirror_side(name, side):
    """'thigh.R' -> 'thigh.L' for side 'L'; bones without a side are returned unchanged."""
    if name.endswith((".L", ".R")):
        return name[:-1] + side
    return name


def blend_across_middle(ob, half_width):
    """Spreads the switch from right-leg to left-leg weights over a band |x| < half_width (x = character's left).

    Each vertex keeps its own weights, but the leg part of them is shared between the same bones on both sides:
    50/50 on the centre line, all on its own side past the band. Bones without a side (pelvis, torso) stay as they
    are, so the total weight is unchanged."""
    weights = rig.vertex_weights(ob)
    for v, w in zip(ob.data.vertices, weights):
        sided = {n: x for n, x in w.items() if n.endswith((".L", ".R"))}
        if not sided:
            continue
        left_share = 1.0 - rig._fade(v.co.x, -half_width, half_width)  # 0 at -half_width, 1 at +half_width
        mixed = {n: x for n, x in w.items() if n not in sided}
        for n, x in sided.items():
            for side, share in (("L", left_share), ("R", 1.0 - left_share)):
                key = mirror_side(n, side)
                mixed[key] = mixed.get(key, 0.0) + x * share
        w.clear()
        w.update(rig.limit_and_normalize(mixed))
    rig.write_weights(ob, weights)


def average_colour(ob):
    """Mean base colour of a mesh's texture, as stored in the image (sRGB-encoded 0..1)."""
    for slot in ob.material_slots:
        if slot.material and slot.material.use_nodes:
            for node in slot.material.node_tree.nodes:
                if node.type == 'TEX_IMAGE' and node.image is not None:
                    px = np.array(node.image.pixels[:], dtype=np.float32).reshape(-1, 4)
                    return tuple(float(c) for c in px[:, :3].mean(axis=0))
    return (0.1, 0.1, 0.1)


def split_hidden_skin(body, low, high, colour, folder, name):
    """Moves the faces of `body` lying entirely between heights low and high into a new skinned mesh `name`,
    textured with a flat colour written as '<name> Base Color.png'. Weights and the armature modifier carry over."""
    rig.set_active(body)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.context.tool_settings.mesh_select_mode = (False, False, True)
    bpy.ops.mesh.select_all(action='DESELECT')
    bm = bmesh.from_edit_mesh(body.data)
    count = 0
    for f in bm.faces:
        if all(low < v.co.z < high for v in f.verts):
            f.select_set(True)
            count += 1
    bmesh.update_edit_mesh(body.data)
    bpy.ops.mesh.separate(type='SELECTED')
    bpy.ops.object.mode_set(mode='OBJECT')
    part = next(o for o in bpy.context.selected_objects if o is not body)
    part.name = part.data.name = name
    image = bpy.data.images.new(name + " Base Color", 4, 4, alpha=False)
    image.pixels = (list(colour) + [1.0]) * 16  # RGBA even without alpha
    image.filepath_raw = os.path.join(folder, f"{name} Base Color.png")
    image.file_format = 'PNG'
    image.save()
    REPORT.append(f"{name}: {count} faces of {body.name} between {low:.2f} and {high:.2f} m, colour "
                  + ", ".join(f"{c:.2f}" for c in colour))
    return part


def dark_texel_uv(ob):
    """UV of a dark, unsaturated texel of the mesh's texture (the katana's handle wrap), for flat-colouring
    added faces with the same material."""
    for slot in ob.material_slots:
        if slot.material and slot.material.use_nodes:
            for node in slot.material.node_tree.nodes:
                if node.type == 'TEX_IMAGE' and node.image is not None:
                    w, h = node.image.size
                    px = np.array(node.image.pixels[:], dtype=np.float32).reshape(h, w, 4)
                    rgb = px[:, :, :3]
                    lum = rgb.mean(axis=2)
                    spread = rgb.max(axis=2) - rgb.min(axis=2)
                    # dark grey, and dark grey all around it (away from stripes and edges)
                    ok = (lum > 0.12) & (lum < 0.3) & (spread < 0.05)
                    ok[1:-1, 1:-1] &= ok[:-2, 1:-1] & ok[2:, 1:-1] & ok[1:-1, :-2] & ok[1:-1, 2:]
                    ys, xs = np.nonzero(ok)
                    if len(xs):
                        i = len(xs) // 2
                        return ((xs[i] + 0.5) / w, (ys[i] + 0.5) / h)  # Blender pixels start at the bottom row
    return (0.0, 0.0)


def add_scabbard(ob, padding=0.005, slices=28):
    """The katana in Japan.glb is a bare blade. Adds a simple scabbard (saya) around the blade, from just above the
    guard to past the tip, following its curve, coloured with a dark texel of the katana's own texture, so it can be
    worn through the obi as samurai did. Mesh-local coordinates: the blade runs along +Z from the handle."""
    me = ob.data
    pts = [v.co.copy() for v in me.vertices]
    edges = [(pts[e.vertices[0]], pts[e.vertices[1]]) for e in me.edges]
    lo = min(p.z for p in pts)
    hi = max(p.z for p in pts)
    step = (hi - lo) / 40.0

    def section(z):
        """Centre and half extents of the cross-section at height z (edges cut by the plane; the low-poly blade
        has long faces with no vertices in between)."""
        xs, ys = [], []
        for a, b in edges:
            if (a.z - z) * (b.z - z) > 0 or a.z == b.z:
                continue
            t = (z - a.z) / (b.z - a.z)
            xs.append(a.x + (b.x - a.x) * t)
            ys.append(a.y + (b.y - a.y) * t)
        if not xs:
            return None
        return (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (max(xs) - min(xs)) / 2, (max(ys) - min(ys)) / 2

    # The guard (tsuba) is a thin disc that sections between its two faces miss: find it as the vertices farthest
    # from the blade's axis, and start the scabbard just above its top face.
    def off_axis(p):
        s = section(p.z + 1e-4) or section(p.z - 1e-4)
        return 0.0 if s is None else ((p.x - s[0]) ** 2 + (p.y - s[1]) ** 2) ** 0.5
    lower = [p for p in pts if p.z < lo + (hi - lo) * 0.5]
    widest = max(off_axis(p) for p in lower)
    guard = max(p.z for p in lower if off_axis(p) > widest * 0.8)
    z0, z1 = guard + 0.004, hi + 0.02
    uv = dark_texel_uv(ob)
    bm = bmesh.new()
    bm.from_mesh(me)
    uv_layer = bm.loops.layers.uv.active
    rings, last = [], None
    for i in range(slices + 1):
        z = z0 + (z1 - z0) * i / slices
        s = section(min(z, hi - step)) or last
        last = s
        cx, cy, hx, hy = s
        hx, hy = max(hx, 0.006) + padding, max(hy, 0.004) + padding
        if i == slices:
            hx, hy = hx * 0.8, hy * 0.8  # rounded end cap (kojiri)
        rings.append([bm.verts.new((cx - hx, cy - hy, z)), bm.verts.new((cx + hx, cy - hy, z)),
                      bm.verts.new((cx + hx, cy + hy, z)), bm.verts.new((cx - hx, cy + hy, z))])
    faces = []
    for a, b in zip(rings, rings[1:]):
        for k in range(4):
            faces.append(bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k])))
    faces.append(bm.faces.new(rings[-1]))
    faces.append(bm.faces.new(list(reversed(rings[0]))))
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        f.material_index = 0
        f.smooth = False
        for loop in f.loops:
            loop[uv_layer].uv = uv
    bm.to_mesh(me)
    bm.free()
    me.update()
    REPORT.append(f"{ob.name}: scabbard added from z {z0:.3f} to {z1:.3f} m (blade {lo:.3f}..{hi:.3f}), uv {uv[0]:.3f}, {uv[1]:.3f}")


def build_japan(arm, to_game, body_src):
    """Japan.glb was rigged by the artist on the shared skeleton (same bone names and rest pose), so the clothes
    keep their own weights after the usual leak cleanup; the body takes the cleaned Greek body weights so every
    outfit bends the same way. The source armatures (body and the katana's one-bone rig) are dropped."""
    objects = rig.import_model(JAPAN_SOURCE)
    for ob in [o for o in objects if o.type == 'MESH' and not o.material_slots]:  # stray helper spheres
        objects.remove(ob)
        bpy.data.objects.remove(ob)
    for ob in objects:
        if ob.type == 'MESH':
            ob.name = ob.data.name = rig.strip_suffix(ob.name)
    rig.normalize(objects, to_game)
    for ob in [o for o in objects if o.type == 'ARMATURE']:
        objects.remove(ob)
        bpy.data.objects.remove(ob)
    meshes = [o for o in objects if o.type == 'MESH']
    unpack_textures(meshes, JAPAN_DIR)

    # Arm device back on the forearm, where the Greek and Meso outfits wear it (same meshes, centres matched).
    from mathutils import Matrix
    for name in ARM_DEVICE:
        ob, ref = bpy.data.objects.get(name), ARM_DEVICE_REF.get(name)
        if ob is None or ref is None:
            continue
        offset = ref - mesh_centre(ob)
        ob.data.transform(Matrix.Translation(offset))
        ob.data.update()
        REPORT.append(f"{name}: moved {offset.length * 100:.1f} cm to the Greek position ({offset.x:+.3f}, {offset.y:+.3f}, {offset.z:+.3f})")

    katana = bpy.data.objects["Katana"]
    meshes.remove(katana)
    rig.make_prop(katana)
    add_scabbard(katana)
    body = rig.WeightSource(body_src)
    hips = rig.joint_heights(arm)["hip"]
    for ob in meshes:
        if ob.name in ("Hat", "Mask"):
            rig.rigid_bind(ob, arm, "Head")
        elif ob.name in ("Strap", "Tablet"):
            rig.rigid_bind(ob, arm, "lower_arm.L")
        elif ob.name == "BaseBody":
            weights = []
            for v in ob.data.vertices:
                w, _ = body.sample(v.co)
                w = rig.limit_and_normalize({n: x for n, x in w.items() if n in rig.DEFORM_BONES})
                weights.append(w or {rig.nearest_bone(arm, v.co): 1.0})
            rig.write_weights(ob, weights)
            rig.bind_to_rig(ob, arm)
        else:
            rig.clean_leg_weights(ob, arm, REPORT)
            if ob.name == "Dress":
                blend_across_middle(ob, HAKAMA_BLEND)
            rig.bind_to_rig(ob, arm)
    body.free()
    covering = [(bpy.data.objects[n], hips if n == "Dress" else -1.0) for n in JAPAN_COVERING]
    rig.fit_skin_under(bpy.data.objects["BaseBody"], covering, report=REPORT)
    low, high = HIDDEN_LEGS
    shade = tuple(c * HIDDEN_LEGS_SHADE for c in average_colour(bpy.data.objects["Dress"]))
    legs = split_hidden_skin(bpy.data.objects["BaseBody"], low, hips if high is None else high, shade,
                             JAPAN_DIR, "LegsJ")
    meshes.append(legs)

    rig.assign_part_materials(meshes + [katana], JAPAN_DIR)
    rig.export_fbx(JAPAN_OUT, [arm, katana] + meshes)
    REPORT.append(f"wrote {JAPAN_OUT}")
    remove_outfit(meshes + [katana])


def build_brazil(arm, to_game, body_src, skirt_src):
    """Brazil.glb came without a rig, like Meso: the body and the tight clothes take the cleaned Greek body weights,
    the skirt takes the Greek skirt's weights below the waist, the ornaments ride rigidly on one bone each, and the
    bow and the arrow become loose props (Unity carries them on the back)."""
    objects = rig.import_model(BRAZIL_SOURCE)
    for ob in [o for o in objects if o.type == 'MESH' and not o.material_slots]:  # stray helpers, if any
        objects.remove(ob)
        bpy.data.objects.remove(ob)
    for ob in objects:
        ob.name = rig.strip_suffix(ob.name)
        if ob.type == 'MESH':
            ob.data.name = ob.name
    rig.normalize(objects, to_game)
    for ob in [o for o in objects if o.type == 'ARMATURE']:
        objects.remove(ob)
        bpy.data.objects.remove(ob)
    meshes = [o for o in objects if o.type == 'MESH']
    unpack_textures(meshes, BRAZIL_DIR)

    # Arm device on the forearm where the other outfits wear it (same meshes, centres matched).
    from mathutils import Matrix
    for name in ARM_DEVICE:
        ob, ref = bpy.data.objects.get(name), ARM_DEVICE_REF.get(name)
        if ob is None or ref is None:
            continue
        offset = ref - mesh_centre(ob)
        ob.data.transform(Matrix.Translation(offset))
        ob.data.update()
        REPORT.append(f"{name}: moved {offset.length * 100:.1f} cm to the Greek position")

    props = [bpy.data.objects[n] for n in ("Bow", "Arrow") if n in bpy.data.objects]
    for prop in props:
        meshes.remove(prop)
        rig.make_prop(prop)
    body, skirt = rig.WeightSource(body_src), rig.WeightSource(skirt_src)
    hips = rig.joint_heights(arm)["hip"]
    waist_lo, waist_hi = hips + 0.03, hips + 0.09  # below: skirt weights, above: body weights
    for ob in meshes:
        if ob.name in BRAZIL_RIGID:
            rig.rigid_bind(ob, arm, BRAZIL_RIGID[ob.name])
            continue
        uses_skirt = ob.name == "SkirtB"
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
    covering = [(bpy.data.objects[n], waist_hi if n == "SkirtB" else -1.0) for n in BRAZIL_COVERING if n in bpy.data.objects]
    rig.fit_skin_under(bpy.data.objects["BaseBody"], covering, report=REPORT)

    rig.assign_part_materials(meshes + props, BRAZIL_DIR)
    rig.export_fbx(BRAZIL_OUT, [arm] + props + meshes)
    REPORT.append(f"wrote {BRAZIL_OUT}")
    remove_outfit(meshes + props)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = None
    if "--only" in argv:
        only = {n.strip().lower() for n in argv[argv.index("--only") + 1].split(",")}

    def wanted(name):
        return only is None or name.lower() in only

    rig.reset_scene()
    arm, to_game = build_greek(write=wanted("Greek"))
    body_src, skirt_src = keep_weight_sources(arm)
    if wanted("Meso"):
        build_meso(arm, to_game, body_src, skirt_src)
    if wanted("Japan"):
        build_japan(arm, to_game, body_src)
    if wanted("Brazil"):
        build_brazil(arm, to_game, body_src, skirt_src)
    print("\n".join("[outfits] " + line for line in REPORT))


main()

"""Shared helpers for the player outfit and animation builders (Blender 4.2+, run in background mode).

Every outfit is the same base body with different clothes, so all of them use one skeleton: the armature that comes
with the Greek model (Pelvis/Torso/Chest/Neck/Head, shoulder/upper_arm/lower_arm/hand + fingers, thigh/leg/foot).
After `normalize` a model is in game units: metres, facing -Y (Unity +Z after the FBX axis conversion), soles at z = 0,
and every object has an identity transform.
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

# Source models are ~11 units tall. This factor keeps the size the game already used for the Greek model
# (foot-to-head height of the placeholder cube guy): ~1.83 m to the top of the head.
SOURCE_TO_METRES = 0.18491466

ARMATURE_NAME = "Armature"
FINGERS = ("first", "second", "third", "fourth", "fifth")  # thumb, index, middle, ring, little
SEGMENTS = ("st", "nd", "rd")


def side_bones(side):
    names = [f"shoulder.{side}", f"upper_arm.{side}", f"lower_arm.{side}", f"hand.{side}",
             f"thigh.{side}", f"leg.{side}", f"foot.{side}"]
    names += [f"{f}{s}.{side}" for f in FINGERS for s in SEGMENTS]
    return names


DEFORM_BONES = ["Pelvis", "Torso", "Chest", "Neck", "Head"] + side_bones("L") + side_bones("R")


# --------------------------------------------------------------------------------------------------------------------
# Scene
# --------------------------------------------------------------------------------------------------------------------

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_model(path):
    before = set(bpy.data.objects)
    if path.lower().endswith(".fbx"):
        bpy.ops.import_scene.fbx(filepath=path)
    elif path.lower().endswith((".glb", ".gltf")):
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        raise ValueError(f"Unsupported model format: {path}")
    return [o for o in bpy.data.objects if o not in before]


def find_rig(objects):
    for ob in objects:
        if ob.type == 'ARMATURE' and "Pelvis" in ob.data.bones:
            return ob
    return None


def set_active(ob):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def bone_parented_to_skin(objects):
    """Rigid objects parented to a bone (tablet, strap) become meshes skinned 100% to that bone."""
    for ob in objects:
        if ob.type != 'MESH' or ob.parent_type != 'BONE' or ob.parent is None:
            continue
        arm, bone = ob.parent, ob.parent_bone
        world = ob.matrix_world.copy()
        ob.parent = None
        ob.matrix_world = world
        group = ob.vertex_groups.get(bone) or ob.vertex_groups.new(name=bone)
        group.add(range(len(ob.data.vertices)), 1.0, 'REPLACE')
        mod = ob.modifiers.new("Armature", 'ARMATURE')
        mod.object = arm


def bake_mesh_transform(me, matrix):
    """Applies a matrix to mesh data, keeping the shading normals. A mirroring matrix (several source parts have
    negative scale) also reverses the face winding, otherwise the part renders inside out once the object scale
    is gone."""
    n3 = matrix.to_3x3().inverted_safe().transposed()
    corner = [(n3 @ c.vector).normalized() for c in me.corner_normals]
    by_corner = {}
    for poly in me.polygons:
        for li in poly.loop_indices:
            by_corner[(poly.index, me.loops[li].vertex_index)] = corner[li]
    me.transform(matrix)
    if matrix.determinant() < 0:
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        bm.to_mesh(me)
        bm.free()
    normals = [None] * len(me.loops)
    for poly in me.polygons:
        for li in poly.loop_indices:
            normals[li] = by_corner[(poly.index, me.loops[li].vertex_index)]
    me.normals_split_custom_set(normals)
    me.update()


def normalize(objects, to_game=None):
    """Faces -Y, metres, soles on z = 0, identity transforms (applied to mesh data and edit bones).
    Returns the transform used; pass it again to put another export of the same body in the same place."""
    bone_parented_to_skin(objects)
    for ob in objects:
        if ob.parent is not None:
            world = ob.matrix_world.copy()
            ob.parent = None
            ob.matrix_world = world
    bpy.context.view_layer.update()

    if to_game is None:
        k = SOURCE_TO_METRES
        to_game = Matrix.Diagonal((k, k, k, 1.0)) @ Matrix.Rotation(-math.pi / 2, 4, 'Z')  # source faces +X
        floor = min((to_game @ ob.matrix_world @ v.co).z
                    for ob in objects if ob.type == 'MESH' for v in ob.data.vertices)
        to_game = Matrix.Translation((0, 0, -floor)) @ to_game

    for ob in objects:
        world = to_game @ ob.matrix_world
        if ob.type == 'MESH':
            bake_mesh_transform(ob.data, world)
            ob.matrix_world = Matrix.Identity(4)
        elif ob.type == 'ARMATURE':
            set_active(ob)
            bpy.ops.object.mode_set(mode='EDIT')
            # A connected child's head is its parent's tail: transforming both would move it twice.
            connected = {eb.name: eb.use_connect for eb in ob.data.edit_bones}
            for eb in ob.data.edit_bones:
                eb.use_connect = False
            for eb in ob.data.edit_bones:
                eb.transform(world, scale=True, roll=True)
            for eb in ob.data.edit_bones:
                eb.use_connect = connected[eb.name]
            bpy.ops.object.mode_set(mode='OBJECT')
            ob.matrix_world = Matrix.Identity(4)
        else:
            ob.matrix_world = world
    bpy.context.view_layer.update()
    return to_game


def make_prop(ob):
    """A loose rigid object (spear, sword): no skin, origin at its bounds centre. Unity attaches it to a socket."""
    for mod in [m for m in ob.modifiers if m.type == 'ARMATURE']:
        ob.modifiers.remove(mod)
    for vg in list(ob.vertex_groups):
        ob.vertex_groups.remove(vg)
    ob.parent = None
    lo = Vector((min(v.co[i] for v in ob.data.vertices) for i in range(3)))
    hi = Vector((max(v.co[i] for v in ob.data.vertices) for i in range(3)))
    centre = (lo + hi) / 2
    bake_mesh_transform(ob.data, Matrix.Translation(-centre))
    ob.matrix_world = Matrix.Translation(centre)


def purge_orphans():
    for collection in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.armatures):
        for block in list(collection):
            if block.users == 0:
                collection.remove(block)


def strip_suffix(name):
    """'BaseBody.001' -> 'BaseBody' (Blender renames clashing imports)."""
    head, dot, tail = name.rpartition(".")
    return head if dot and tail.isdigit() and len(tail) == 3 else name


def joint_heights(arm):
    b = arm.data.bones
    return {
        "ankle": (b["foot.L"].head_local.z + b["foot.R"].head_local.z) / 2,
        "knee": (b["leg.L"].head_local.z + b["leg.R"].head_local.z) / 2,
        "hip": (b["thigh.L"].head_local.z + b["thigh.R"].head_local.z) / 2,
    }


# --------------------------------------------------------------------------------------------------------------------
# Weights
# --------------------------------------------------------------------------------------------------------------------

def _fade(z, start, end):
    """1 below start, 0 above end, smooth in between."""
    if z <= start:
        return 1.0
    if z >= end:
        return 0.0
    t = (z - start) / (end - start)
    return 1.0 - t * t * (3 - 2 * t)


def vertex_weights(ob):
    names = {vg.index: vg.name for vg in ob.vertex_groups}
    return [{names[g.group]: g.weight for g in v.groups if g.weight > 0.0} for v in ob.data.vertices]


def write_weights(ob, weights):
    for vg in list(ob.vertex_groups):
        ob.vertex_groups.remove(vg)
    groups = {}
    for i, w in enumerate(weights):
        for name, value in w.items():
            if value <= 1e-4:
                continue
            g = groups.get(name)
            if g is None:
                g = groups[name] = ob.vertex_groups.new(name=name)
            g.add([i], value, 'REPLACE')


def limit_and_normalize(w, max_influences=4):
    items = sorted(((n, x) for n, x in w.items() if x > 1e-4), key=lambda kv: -kv[1])[:max_influences]
    total = sum(x for _, x in items)
    if total <= 1e-8:
        return {}
    return {n: x / total for n, x in items}


def nearest_bone(arm, co):
    best, best_d = "Pelvis", 1e9
    for b in arm.data.bones:
        if b.name not in DEFORM_BONES:
            continue
        a, c = b.head_local, b.tail_local
        ab = c - a
        t = max(0.0, min(1.0, (co - a).dot(ab) / max(ab.length_squared, 1e-12)))
        d = (a + ab * t - co).length
        if d < best_d:
            best, best_d = b.name, d
    return best


def clean_leg_weights(ob, arm, report=None):
    """Drops foot/shin/thigh influence on vertices far above those joints (automatic-weight leaks: the source had
    hip and skirt vertices following the left foot), then renormalizes to at most 4 influences."""
    h = joint_heights(arm)
    rules = {
        "foot": (h["ankle"] + 0.08, h["ankle"] + 0.20),
        "leg": (h["knee"] + 0.08, h["knee"] + 0.20),
        "thigh": (h["hip"] + 0.12, h["hip"] + 0.30),
    }
    weights = vertex_weights(ob)
    removed = 0.0
    for v, w in zip(ob.data.vertices, weights):
        z = v.co.z
        for name in list(w):
            base = name.split(".")[0]
            if base in rules:
                f = _fade(z, *rules[base])
                if f < 1.0:
                    removed = max(removed, w[name] * (1.0 - f))
                    w[name] *= f
        cleaned = limit_and_normalize({n: x for n, x in w.items() if n in DEFORM_BONES})
        if not cleaned:
            cleaned = {nearest_bone(arm, v.co): 1.0}
        w.clear()
        w.update(cleaned)
    write_weights(ob, weights)
    if report is not None:
        report.append(f"{ob.name}: largest removed leg influence {removed:.3f}")


class WeightSource:
    """Nearest-surface weight lookup on a skinned mesh (barycentric interpolation of its vertex weights)."""

    def __init__(self, ob):
        self.bm = bmesh.new()
        self.bm.from_mesh(ob.data)
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        self.bm.verts.ensure_lookup_table()
        self.bm.faces.ensure_lookup_table()
        self.bvh = BVHTree.FromBMesh(self.bm)
        self.weights = vertex_weights(ob)

    def sample(self, co):
        loc, _, index, dist = self.bvh.find_nearest(co)
        face = self.bm.faces[index]
        a, b, c = (v.co for v in face.verts)
        bary = barycentric_transform(loc, a, b, c, Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        out = {}
        for v, t in zip(face.verts, bary):
            t = max(0.0, t)
            for name, x in self.weights[v.index].items():
                out[name] = out.get(name, 0.0) + x * t
        return out, dist

    def free(self):
        self.bm.free()


def fit_skin_under(body, garments, depth=0.012, max_gap=0.05, report=None):
    """Skin hidden under a tight garment takes that garment's weights and is pulled in a little.

    Low-poly clothes and the denser body interpolate weights differently, so where a joint bends (crotch, hips)
    the skin used to poke out of the shorts by several centimetres. Hidden skin now moves with the cloth that
    covers it. `garments` is a list of (object, lowest z it covers) so loose parts (a kilt) are left alone."""
    sources = [(WeightSource(g), zmin) for g, zmin in garments]
    weights = vertex_weights(body)
    me = body.data
    # Flat-shaded imports split vertices per face: treat every copy of a position the same way (no cracks).
    groups = {}
    for v in me.vertices:
        groups.setdefault(tuple(round(c, 5) for c in v.co), []).append(v.index)
    fitted = 0
    for indices in groups.values():
        co = me.vertices[indices[0]].co.copy()
        normal_sum = Vector()
        for i in indices:
            normal_sum += me.vertices[i].normal
        if normal_sum.length < 1e-8:
            continue
        best = None
        for src, zmin in sources:
            if co.z < zmin:
                continue
            loc, normal, _, dist = src.bvh.find_nearest(co)
            if loc is not None and dist < max_gap and (co - loc).dot(normal) < 0.002:
                if best is None or dist < best[0]:
                    best = (dist, src)
        if best is None:
            continue
        w, _ = best[1].sample(co)
        w = limit_and_normalize({n: x for n, x in w.items() if n in DEFORM_BONES})
        n = normal_sum.normalized()
        for i in indices:
            me.vertices[i].co = co - n * depth
            if w:
                weights[i] = dict(w)
        fitted += 1
    for src, _ in sources:
        src.free()
    write_weights(body, weights)
    me.update()
    if report is not None:
        report.append(f"{body.name}: {fitted} hidden skin points follow their garment, pulled in {depth * 100:.1f} cm")


def bind_to_rig(ob, arm):
    for mod in [m for m in ob.modifiers if m.type == 'ARMATURE']:
        ob.modifiers.remove(mod)
    mod = ob.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm


def rigid_bind(ob, arm, bone):
    write_weights(ob, [{bone: 1.0} for _ in ob.data.vertices])
    bind_to_rig(ob, arm)


# --------------------------------------------------------------------------------------------------------------------
# Materials / export
# --------------------------------------------------------------------------------------------------------------------

def textured_material(name, image_path):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.8
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    if image_path and os.path.exists(image_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(image_path, check_existing=True)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def assign_part_materials(objects, texture_dir):
    """One material per mesh, named after it, using "<mesh> Base Color.png" (the convention the Unity setup reads)."""
    for ob in objects:
        if ob.type != 'MESH':
            continue
        png = os.path.join(texture_dir, f"{ob.name} Base Color.png")
        mat = textured_material(ob.name, png)
        ob.data.materials.clear()
        ob.data.materials.append(mat)


def export_fbx(path, objects, animations=False):
    bpy.context.view_layer.update()  # the layer's object list is stale right after objects are removed
    for o in bpy.data.objects:
        if o.name in bpy.context.view_layer.objects:
            o.select_set(o in objects)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    kwargs = dict(
        filepath=path,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        global_scale=1.0,
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=False,
        mesh_smooth_type='OFF',
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        armature_nodetype='NULL',
        path_mode='RELATIVE',
        embed_textures=False,
        bake_anim=animations,
    )
    if animations:
        kwargs.update(
            bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=True,
            bake_anim_force_startend_keying=True,
            bake_anim_step=1.0,
            bake_anim_simplify_factor=0.0,
        )
    bpy.ops.export_scene.fbx(**kwargs)

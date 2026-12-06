"""Turns the four boss models (rigged GLB, T-pose) into rigged FBX files for Unity, and the animator's clips into
one clip file that all four share.

Unity has no glTF importer in this project, so each GLB is converted here:
- only the boss's own parts are kept (MesoBoss.glb carries the whole wardrobe of the character file: the
  Mesopotamia boss is BaseBody, ArmorCape and the parts whose name has "MB");
- parts that hang rigidly from a bone (arm bands, the keraunos) are skinned to that bone, mirrored parts are turned
  the right way out, and everything is joined into one skinned mesh on the GLB's own skeleton (rest = T-pose);
- metres, facing Unity +Z (Blender -Y; the GLBs face Blender +X), the bare body BODY_HEIGHT tall with its soles on
  the origin. The four bosses share BaseBody, so they share this skeleton exactly; a boss whose shoes reach below
  the body (Susanoo's geta) gets the difference as "lift" in <Name>.fit.json, which Unity adds on top;
- textures are written next to the FBX as "Textures/<part> Base Color.png" (BossModels.cs builds URP materials).

Clips: every FBX in Models/Bosses/Anims (the animator's files, one clip each, named Boss<Region?><Clip>.fbx) is
moved onto that same skeleton and written to Models/Bosses/Clips/BossClips.fbx, one take per clip. They are moved
bone by bone in world space, not copied curve by curve: an armature-only FBX has no bind pose, so Blender reads its
first frame as the rest pose and the curves alone would not mean the same thing on the GLB's skeleton.

    "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" -b --factory-startup -P Tools/Blender/build_bosses.py
    ... -- --only Japan          converts one boss (the clips come with Mesopotamia)
    ... -- --clips               only the clips
    ... -- --preview <folder>    also renders front / three-quarter previews there
"""

import glob
import json
import math
import os
import re
import sys

import bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BOSSES_FOLDER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Bosses")
ANIMS_FOLDER = os.path.join(BOSSES_FOLDER, "Anims")
CLIPS_FILE = os.path.join(BOSSES_FOLDER, "Clips", "BossClips.fbx")

# region folder -> (source GLB in that folder, output name, part filter)
BOSSES = {
    # The armour plate in front that runs over the shoulders into the red cape has no "MB" in its name.
    "Mesopotamia": ("MesoBoss.glb", "Gilgamesh", lambda name: name in ("BaseBody", "ArmorCape") or "MB" in name),
    "Japan": ("JapanBoss.glb", "Susanoo", None),
    "Greece": ("GreeceBoss.glb", "Zeus", None),
    "Brazil": ("BrazilBoss.glb", "Tupa", None),
}

BODY_HEIGHT = 1.75     # metres, BaseBody sole to crown; the scenes scale the boss up (BossPuppet root)


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview = argv[argv.index("--preview") + 1] if "--preview" in argv else None
    only = argv[argv.index("--only") + 1] if "--only" in argv else None
    return preview, only, "--clips" in argv


def set_active(ob):
    bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def keep_parts(arm, part_filter):
    """Drops bone-display spheres, reference empties, prop armatures and (MesoBoss) the other characters' parts."""
    hidden = bpy.data.collections.get("glTF_not_exported")
    meshes = []
    for ob in list(bpy.data.objects):
        if ob == arm:
            continue
        mine = ob.type == 'MESH' and ob.parent == arm and (hidden is None or ob.name not in hidden.objects)
        if mine and (part_filter is None or part_filter(ob.name)):
            meshes.append(ob)
        else:
            bpy.data.objects.remove(ob)
    print(f"[boss]   parts: {', '.join(sorted(o.name for o in meshes))}")
    return meshes


def skin_rigid(meshes, arm):
    """A part that hangs from a bone without weights becomes a part skinned to that bone, so the boss is one mesh."""
    for ob in meshes:
        if any(m.type == 'ARMATURE' for m in ob.modifiers):
            continue
        bone = ob.parent_bone if ob.parent_type == 'BONE' and ob.parent_bone else "Pelvis"
        world = ob.matrix_world.copy()
        ob.parent = arm
        ob.parent_type = 'OBJECT'
        ob.matrix_world = world
        set_active(ob)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        group = ob.vertex_groups.new(name=bone)
        group.add(range(len(ob.data.vertices)), 1.0, 'REPLACE')
        ob.modifiers.new("Armature", 'ARMATURE').object = arm
        print(f"[boss]   {ob.name}: skinned to {bone}")


def fix_inside_out(ob):
    """Mirrored parts (the right shoe, leg, shoulder pad) come with their faces pointing inward. Blender draws them
    anyway; Unity lets the body show through. A part whose signed volume is negative is turned the right way out."""
    set_active(ob)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)  # measure what will be exported
    pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
    if not pts:
        return
    c = sum(pts, Vector()) / len(pts)
    volume = 0.0
    for poly in ob.data.polygons:
        vs = [pts[i] - c for i in poly.vertices]
        for i in range(1, len(vs) - 1):
            volume += vs[0].dot(vs[i].cross(vs[i + 1]))
    if volume < 0:
        flip(ob.data)
        print(f"[boss]   {ob.name}: faces pointed inward, flipped")
    me = ob.data
    if me.has_custom_normals:
        # A part mirrored by a negative object scale (Tupã's right arm band) gets its winding fixed by the
        # transform but keeps custom normals that point inward: turn them to agree with the faces.
        agree = sum(me.corner_normals[li].vector.dot(p.normal) for p in me.polygons for li in p.loop_indices)
        if agree < 0:
            me.normals_split_custom_set([-me.corner_normals[i].vector for i in range(len(me.loops))])
            print(f"[boss]   {ob.name}: normals pointed inward, turned")


def flip(me):
    """Reverses the winding only. The GLB's custom normals on these parts already point outward, and flip_normals
    would turn them inward too (the part is then lit from behind: pale and bluish in Unity), so they are put back."""
    saved = None
    if me.has_custom_normals:
        saved = {(p.index, me.loops[li].vertex_index): me.corner_normals[li].vector.copy()
                 for p in me.polygons for li in p.loop_indices}
    me.flip_normals()
    if saved is not None:
        normals = [None] * len(me.loops)
        for p in me.polygons:
            for li in p.loop_indices:
                normals[li] = saved[(p.index, me.loops[li].vertex_index)]
        me.normals_split_custom_set(normals)


def world_points(ob):
    return [ob.matrix_world @ v.co for v in ob.data.vertices]


def join(meshes, name):
    set_active(meshes[0])
    for ob in meshes:
        ob.select_set(True)
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = name
    return ob


def normalize(arm, meshes, body):
    """Turns the boss to face -Y, scales it by the bare body and stands the body's soles on the origin, then applies
    it to the skeleton and the meshes. Returns the matrix (the clips need the same one) and the lift in metres."""
    turn = Matrix.Rotation(math.radians(-90.0), 4, 'Z')
    body = [turn @ p for p in body]
    blo = Vector((min(p.x for p in body), min(p.y for p in body), min(p.z for p in body)))
    bhi = Vector((max(p.x for p in body), max(p.y for p in body), max(p.z for p in body)))
    k = BODY_HEIGHT / (bhi.z - blo.z)
    feet = [p for p in body if p.z < blo.z + 0.05 * (bhi.z - blo.z)]
    cy = sum(p.y for p in feet) / len(feet)
    lowest = min((turn @ (ob.matrix_world @ v.co)).z for ob in meshes for v in ob.data.vertices)
    m = Matrix.Diagonal((k, k, k, 1.0)) @ Matrix.Translation((-(blo.x + bhi.x) * 0.5, -cy, -blo.z)) @ turn
    arm.matrix_world = m @ arm.matrix_world
    bpy.context.view_layer.update()
    set_active(arm)
    for ob in meshes:
        ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lift = (blo.z - lowest) * k
    print(f"[boss]   scale {k:.4f}, lift {lift:.3f} m")
    return m, lift


def write_textures(ob, folder):
    """Saves every texture as "<part> Base Color.png" and names the material "<part>"."""
    textures = os.path.join(folder, "Textures")
    os.makedirs(textures, exist_ok=True)
    for slot in ob.material_slots:
        mat = slot.material
        if mat is None or not mat.use_nodes:
            continue
        image = next((n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        if image is None:
            print(f"[boss]   material {mat.name} has no texture")
            continue
        part = image.name.split(".")[0].replace(" Base Color", "")
        path = os.path.join(textures, f"{part} Base Color.png")
        image.filepath_raw = path
        image.file_format = 'PNG'
        image.save()
        mat.name = part


def export_fbx(objects, target, types, animated):
    set_active(objects[0])
    for ob in objects:
        ob.select_set(True)
    os.makedirs(os.path.dirname(target), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=target,
        use_selection=True,
        object_types=types,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        global_scale=1.0,
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=False,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        armature_nodetype='NULL',
        path_mode='RELATIVE',
        embed_textures=False,
        bake_anim=animated,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=animated,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
    )
    print(f"[boss]   wrote {os.path.relpath(target, ROOT)}")


def clip_name(path):
    """BossMesoAttack.fbx -> Attack: the clips are shared, so the region in the name is dropped."""
    name = os.path.splitext(os.path.basename(path))[0]
    name = re.sub(r"^Boss", "", name)
    return re.sub(r"^(Meso|Mesopotamia|Japan|Greece|Brazil)", "", name) or name


def retarget(arm, m):
    """Each clip, frame by frame: every bone of the boss takes the place the animator's bone has in the world."""
    scene = bpy.context.scene
    order = [b.name for b in arm.data.bones]  # parents before children
    arm.animation_data_create()
    taken = []
    for path in sorted(glob.glob(os.path.join(ANIMS_FOLDER, "*.fbx"))):
        name = clip_name(path)
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path)
        source = next(o for o in bpy.data.objects if o not in before and o.type == 'ARMATURE')
        action = source.animation_data.action
        first, last = int(action.frame_range[0]), int(action.frame_range[1])
        clip = bpy.data.actions.new(name)
        clip.use_fake_user = True
        arm.animation_data.action = clip
        for frame in range(first, last + 1):
            scene.frame_set(frame)
            for bone in order:
                if bone not in source.pose.bones:
                    continue
                loc, rot, _ = (m @ source.matrix_world @ source.pose.bones[bone].matrix).decompose()
                pb = arm.pose.bones[bone]
                pb.matrix = arm.matrix_world.inverted() @ Matrix.LocRotScale(loc, rot, Vector((1.0, 1.0, 1.0)))
                bpy.context.view_layer.update()
            for bone in order:
                pb = arm.pose.bones[bone]
                pb.rotation_mode = 'QUATERNION'
                for path_name in ("location", "rotation_quaternion", "scale"):
                    pb.keyframe_insert(path_name, frame=frame - first)
        for ob in [o for o in bpy.data.objects if o not in before]:
            bpy.data.objects.remove(ob)
        bpy.data.actions.remove(action)
        taken.append(name)
        print(f"[boss]   clip {name}: {last - first + 1} frames ({(last - first) / scene.render.fps:.2f} s)")
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    return taken


def preview(ob, folder, name):
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = 500, 700
    height = max(v.co.z for v in ob.data.vertices)
    cam_data = bpy.data.cameras.new("Preview")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = height * 1.1
    cam = bpy.data.objects.new("Preview", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    centre = Vector((0, 0, height * 0.5))
    for label, pos in (("front", (0, -5, height * 0.5)), ("three_quarter", (3.5, -3.5, height * 0.55)), ("side", (5, 0, height * 0.5))):
        cam.location = pos
        cam.rotation_euler = (centre - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(folder, f"{name}_{label}.png")
        bpy.ops.render.render(write_still=True)


def build(region, source, name, part_filter, preview_folder, clips):
    folder = os.path.join(BOSSES_FOLDER, region)
    print(f"[boss] {region}: {name}")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(folder, source))
    arm = bpy.data.objects["Armature"]
    arm.name = arm.data.name = "Armature"
    meshes = keep_parts(arm, part_filter)
    skin_rigid(meshes, arm)
    for ob in meshes:
        fix_inside_out(ob)
    body = world_points(next(o for o in meshes if o.name == "BaseBody"))
    m, lift = normalize(arm, meshes, body)
    if clips:
        retarget(arm, m)
        export_fbx([arm], CLIPS_FILE, {'ARMATURE'}, True)
        return
    ob = join(meshes, name)
    write_textures(ob, folder)
    export_fbx([arm, ob], os.path.join(folder, f"{name}.fbx"), {'ARMATURE', 'MESH'}, False)
    with open(os.path.join(folder, f"{name}.fit.json"), "w", encoding="utf-8") as f:
        json.dump({"lift": round(lift, 4)}, f)
    if preview_folder:
        preview(ob, preview_folder, name)


def main():
    preview_folder, only, clips_only = args()
    for region, (source, name, part_filter) in BOSSES.items():
        if not clips_only and (only is None or only == region):
            build(region, source, name, part_filter, preview_folder, False)
    if only is None or only == "Mesopotamia" or clips_only:
        source, name, part_filter = BOSSES["Mesopotamia"]
        build("Mesopotamia", source, name, part_filter, None, True)  # same skeleton for all four


main()

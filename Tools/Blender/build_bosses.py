"""Turns the four boss models (rigged GLB, T-pose, no clips) into static FBX files for Unity.

Unity has no glTF importer in this project, so each GLB is converted here:
- only the boss's own parts are kept (MesoBoss.glb carries the whole wardrobe of the character file: the
  Mesopotamia boss is BaseBody plus the parts whose name has "MB");
- the arms are lowered out of the T-pose and the pose is baked into the meshes (the armature is dropped: the battle
  animates the boss procedurally, see BossPuppet.cs; the rigged GLB stays next to the FBX for future animation);
- all parts are joined into one mesh (one renderer, one material per texture);
- metres, facing Unity +Z (Blender -Y; the GLBs face Blender +X), feet on the origin, the body BODY_HEIGHT tall
  (hair, crowns and feathers come on top, so every boss shares one body scale);
- textures are written next to the FBX as "Textures/<part> Base Color.png" (BossModels.cs builds URP materials).

    "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" -b --factory-startup -P Tools/Blender/build_bosses.py
    ... -- --only Japan          converts one boss
    ... -- --preview <folder>    also renders front / three-quarter previews there
"""

import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BOSSES_FOLDER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Bosses")

# region folder -> (source GLB in that folder, output name, part filter)
BOSSES = {
    "Mesopotamia": ("MesoBoss.glb", "Gilgamesh", lambda name: name == "BaseBody" or "MB" in name),
    "Japan": ("JapanBoss.glb", "Susanoo", None),
    "Greece": ("GreeceBoss.glb", "Zeus", None),
    "Brazil": ("BrazilBoss.glb", "Tupa", None),
}

BODY_HEIGHT = 1.75     # metres, BaseBody sole to crown; the scenes scale the boss up (BossPuppet root)
ARM_DROP = 72.0        # degrees from the T-pose down toward the hips
ARM_FORWARD = 8.0      # degrees forward, so the hands clear the clothes
UPPER_ARMS = {"upper_arm.L": 1.0, "upper_arm.R": -1.0}  # after the turn, +X is the model's left
FOREARMS = {"lower_arm.L": 1.0, "lower_arm.R": -1.0}
ELBOW_BEND = 18.0


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview = argv[argv.index("--preview") + 1] if "--preview" in argv else None
    only = argv[argv.index("--only") + 1] if "--only" in argv else None
    return preview, only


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


def rotate_bone(arm, name, axis, degrees):
    """Rotates a pose bone about a world axis through its head."""
    pb = arm.pose.bones.get(name)
    if pb is None:
        raise RuntimeError(f"bone {name} not found")
    head = arm.matrix_world @ pb.head
    rot = Matrix.Translation(head) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ Matrix.Translation(-head)
    pb.matrix = arm.matrix_world.inverted() @ rot @ arm.matrix_world @ pb.matrix
    bpy.context.view_layer.update()


def pose_arms(arm):
    for name, side in UPPER_ARMS.items():
        rotate_bone(arm, name, 'Y', ARM_DROP * side)          # down toward the hips
        rotate_bone(arm, name, 'Z', -ARM_FORWARD * side)      # a little forward (model faces -Y)
    for name, side in FOREARMS.items():
        rotate_bone(arm, name, 'Z', -ELBOW_BEND * side)


def bake_pose(meshes):
    for ob in meshes:
        set_active(ob)
        for mod in list(ob.modifiers):
            if mod.type == 'ARMATURE':
                bpy.ops.object.modifier_apply(modifier=mod.name)
        world = ob.matrix_world.copy()   # unrigged parts (arm bands, the keraunos) may hang from a bone
        ob.parent = None
        ob.matrix_world = world
        ob.vertex_groups.clear()
        fix_inside_out(ob)


def fix_inside_out(ob):
    """Mirrored parts (the right shoe, leg, shoulder pad) come with their faces pointing inward. Blender draws them
    anyway; Unity lets the body show through. A part whose signed volume is negative is turned the right way out."""
    set_active(ob)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)  # measure what will be exported
    pts = [v.co.copy() for v in ob.data.vertices]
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
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def normalize(ob, body):
    """Scales by the bare body, centres it on its own feet and stands everything on the lowest sole."""
    pts = [v.co for v in ob.data.vertices]
    lo_z = min(p.z for p in pts)
    blo = Vector((min(p.x for p in body), min(p.y for p in body), min(p.z for p in body)))
    bhi = Vector((max(p.x for p in body), max(p.y for p in body), max(p.z for p in body)))
    k = BODY_HEIGHT / (bhi.z - blo.z)
    feet = [p for p in body if p.z < blo.z + 0.05 * (bhi.z - blo.z)]
    cy = sum(p.y for p in feet) / len(feet)
    m = Matrix.Diagonal((k, k, k, 1.0)) @ Matrix.Translation((-(blo.x + bhi.x) * 0.5, -cy, -lo_z))
    ob.data.transform(m)
    ob.data.update()
    pts = [v.co for v in ob.data.vertices]
    size = Vector([max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3)])
    print(f"[boss]   size {size.to_tuple(2)} m (body {BODY_HEIGHT} m)")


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


def export(ob, target):
    set_active(ob)
    bpy.ops.export_scene.fbx(
        filepath=target,
        use_selection=True,
        object_types={'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        global_scale=1.0,
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=False,
        mesh_smooth_type='FACE',
        path_mode='RELATIVE',
        embed_textures=False,
        bake_anim=False,
    )
    print(f"[boss]   wrote {os.path.relpath(target, ROOT)}")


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


def build(region, source, name, part_filter, preview_folder):
    folder = os.path.join(BOSSES_FOLDER, region)
    print(f"[boss] {region}: {name}")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(folder, source))
    arm = bpy.data.objects["Armature"]
    meshes = keep_parts(arm, part_filter)
    arm.matrix_world = Matrix.Rotation(math.radians(-90.0), 4, 'Z') @ arm.matrix_world  # face -Y like Blender's front
    bpy.context.view_layer.update()
    pose_arms(arm)
    bake_pose(meshes)
    body = world_points(next(o for o in meshes if o.name == "BaseBody"))
    bpy.data.objects.remove(arm)
    ob = join(meshes, name)
    normalize(ob, body)
    write_textures(ob, folder)
    export(ob, os.path.join(folder, f"{name}.fbx"))
    if preview_folder:
        preview(ob, preview_folder, name)


def main():
    preview_folder, only = args()
    for region, (source, name, part_filter) in BOSSES.items():
        if only is None or only == region:
            build(region, source, name, part_filter, preview_folder)


main()

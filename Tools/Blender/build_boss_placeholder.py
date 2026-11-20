"""Turns the Mesopotamia boss placeholder (GilgameshFate.glb, rigged, T-pose, no clips) into a static FBX for Unity.

Unity has no glTF importer in this project, so the GLB is converted here:
- the arms are lowered out of the T-pose and the pose is baked into the meshes (the armature is dropped: the battle
  animates the boss procedurally, see BossPuppet.cs);
- all parts are joined into one mesh (one renderer, one material per texture);
- metres, facing Unity +Z (Blender -Y), feet on the origin, HEIGHT tall;
- textures are written next to the FBX as "<texture> Base Color.png" (the Unity setup builds URP materials from them).

    "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" -b --factory-startup -P Tools/Blender/build_boss_placeholder.py
    ... -- --preview <folder>   also renders front / side previews there

The placeholder will be replaced by the team's own model; delete this script then.
"""

import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FOLDER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Bosses", "Mesopotamia", "Placeholder")
SOURCE = os.path.join(FOLDER, "GilgameshFate.glb")
TARGET = os.path.join(FOLDER, "GilgameshPlaceholder.fbx")
TEXTURES = os.path.join(FOLDER, "Textures")
HEIGHT = 1.8           # metres; the scene scales the boss up (BossPuppet root)
ARM_DROP = 72.0        # degrees from the T-pose down toward the hips
ARM_FORWARD = 8.0      # degrees forward, so the hands clear the cloak
UPPER_ARMS = {"L_harm": 1.0, "R_harm": -1.0}  # +X side is the model's left
FOREARMS = {"L_larm": 1.0, "R_larm": -1.0}
ELBOW_BEND = 18.0


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview = None
    if "--preview" in argv:
        preview = argv[argv.index("--preview") + 1]
    return preview


def set_active(ob):
    bpy.context.view_layer.update()  # the layer's object list is stale right after an object is removed
    for o in bpy.data.objects:
        if o.name in bpy.context.view_layer.objects:
            o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def rotate_bone(arm, name, axis, degrees):
    """Rotates a pose bone about a world axis through its head (armature space == world space here)."""
    pb = arm.pose.bones.get(name)
    if pb is None:
        print(f"[boss] bone {name} not found")
        return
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
        world = ob.matrix_world.copy()
        ob.parent = None
        ob.matrix_world = world
        ob.vertex_groups.clear()


def join(meshes):
    set_active(meshes[0])
    for ob in meshes:
        ob.select_set(True)
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = "Gilgamesh"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def normalize(ob):
    pts = [v.co for v in ob.data.vertices]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    k = HEIGHT / (hi.z - lo.z)
    feet = [p for p in pts if p.z < lo.z + 0.05 * (hi.z - lo.z)]
    cy = sum(p.y for p in feet) / len(feet)
    m = Matrix.Diagonal((k, k, k, 1.0)) @ Matrix.Translation((-(lo.x + hi.x) * 0.5, -cy, -lo.z))
    ob.data.transform(m)
    ob.data.update()
    print(f"[boss] size {((hi - lo) * k).to_tuple(3)} m")


def write_textures(ob):
    """Saves every texture as "<image> Base Color.png" and points a plain material at it."""
    os.makedirs(TEXTURES, exist_ok=True)
    for slot in ob.material_slots:
        mat = slot.material
        if mat is None or not mat.use_nodes:
            continue
        image = next((n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        if image is None:
            continue
        name = image.name.split(".")[0]
        path = os.path.join(TEXTURES, f"{name} Base Color.png")
        image.filepath_raw = path
        image.file_format = 'PNG'
        image.save()
        mat.name = name
        print(f"[boss] material {name}: blend={mat.blend_method} -> {os.path.relpath(path, ROOT)}")


def export(ob):
    set_active(ob)
    bpy.ops.export_scene.fbx(
        filepath=TARGET,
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
    print(f"[boss] wrote {os.path.relpath(TARGET, ROOT)}")


def preview(ob, folder):
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x, scene.render.resolution_y = 600, 900
    cam_data = bpy.data.cameras.new("Preview")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = HEIGHT * 1.15
    cam = bpy.data.objects.new("Preview", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    for label, pos in (("front", (0, -5, HEIGHT * 0.5)), ("side", (5, 0, HEIGHT * 0.5)), ("three_quarter", (3.5, -3.5, HEIGHT * 0.55))):
        cam.location = pos
        direction = Vector((0, 0, HEIGHT * 0.5)) - Vector(pos)
        cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(folder, f"boss_{label}.png")
        bpy.ops.render.render(write_still=True)


def main():
    preview_folder = args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=SOURCE)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    pose_arms(arm)
    bake_pose(meshes)
    bpy.data.objects.remove(arm)
    ob = join(meshes)
    normalize(ob)
    write_textures(ob)
    export(ob)
    if preview_folder:
        preview(ob, preview_folder)


main()

"""Contact-sheet previews of a clip (Workbench, background mode). Used by build_player_animations.py --preview.

The character moves forward at the clip speed over a fixed checker floor and the camera follows it, so a planted
foot must stay on the same floor square from tile to tile (no sliding).
"""
import os

import bpy
import numpy as np
from mathutils import Vector

TILE_W, TILE_H = 300, 380


def _setup(objects):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.view_settings.view_transform = 'Standard'
    sh = scene.display.shading
    sh.light = 'STUDIO'
    sh.color_type = 'TEXTURE'
    sh.show_backface_culling = True
    sh.show_shadows = False
    scene.render.resolution_x, scene.render.resolution_y = TILE_W, TILE_H
    if scene.world is None:
        scene.world = bpy.data.worlds.new("PreviewWorld")
    scene.world.color = (0.55, 0.6, 0.66)
    for ob in objects:
        if ob.type == 'MESH' and ob.parent is None:  # loose props (spear, sword) are mounted in Unity
            ob.hide_render = True
    if "PreviewFloor" not in bpy.data.objects:
        bpy.ops.mesh.primitive_plane_add(size=60, location=(0, -20, 0))
        floor = bpy.context.active_object
        floor.name = "PreviewFloor"
        # two-tone checker, 0.25 m squares (texture repeats every 2 m)
        size, squares = 256, 8
        cell = size // squares
        yy, xx = np.mgrid[0:size, 0:size]
        on = ((xx // cell + yy // cell) % 2).astype(np.float32)
        rgba = np.stack([0.30 + 0.25 * on, 0.32 + 0.25 * on, 0.30 + 0.22 * on, np.ones_like(on)], axis=-1)
        img = bpy.data.images.new("checker", size, size)
        img.pixels = rgba.ravel()
        mat = bpy.data.materials.new("checker")
        mat.use_nodes = True
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.interpolation = 'Closest'
        mat.node_tree.links.new(tex.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
        floor.data.materials.append(mat)
        # 0.25 m squares: 60 m plane with UV 0..1 -> repeat 240 times via UV scaling
        for loop_uv in floor.data.uv_layers.active.data:
            loop_uv.uv = loop_uv.uv * 30
    if "PreviewCam" not in bpy.data.objects:
        cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
        cam.data.type = 'ORTHO'
        cam.data.ortho_scale = 2.5
        scene.collection.objects.link(cam)
    scene.camera = bpy.data.objects["PreviewCam"]


def _tiles_to_sheet(paths, out_path, columns):
    imgs = []
    for p in paths:
        im = bpy.data.images.load(p)
        a = np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4)
        imgs.append(a)
        bpy.data.images.remove(im)
    rows = (len(imgs) + columns - 1) // columns
    h, w = imgs[0].shape[:2]
    sheet = np.ones((rows * h, columns * w, 4), dtype=np.float32)
    for i, a in enumerate(imgs):
        r, c = divmod(i, columns)
        # pixel rows go bottom-up in Blender images
        y0 = (rows - 1 - r) * h
        sheet[y0:y0 + h, c * w:(c + 1) * w] = a
        sheet[y0:y0 + h, c * w:c * w + 2] = (0.2, 0.2, 0.2, 1)  # tile separator
    out = bpy.data.images.new("sheet", columns * w, rows * h, alpha=False)
    out.pixels = sheet.ravel()
    out.filepath_raw = out_path
    out.file_format = 'PNG'
    out.save()
    bpy.data.images.remove(out)
    for p in paths:
        os.remove(p)


def contact_sheet(arm, objects, action, speed, out_prefix, tiles=8, columns=4,
                  views=("side", "front", "threequarter")):
    _setup(objects)
    scene = bpy.context.scene
    cam = bpy.data.objects["PreviewCam"]
    start, end = int(action.frame_range[0]), int(action.frame_range[1])
    fps = scene.render.fps
    frames = [start + round(i * (end - start) / tiles) for i in range(tiles)]
    dirs = {"side": Vector((1, 0, 0.12)).normalized(), "front": Vector((0, -1, 0.12)).normalized(),
            "threequarter": Vector((0.85, -0.75, 0.35)).normalized(), "back": Vector((-0.6, 1, 0.3)).normalized()}
    for view in views:
        paths = []
        for f in frames:
            scene.frame_set(f)
            travel = speed * (f - start) / fps
            arm.location = (0, -travel, 0)
            bpy.context.view_layer.update()
            centre = Vector((0, -travel, 1.0))
            cam.location = centre + dirs[view] * 8
            cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
            path = f"{out_prefix}_{view}_{f:03d}.png"
            scene.render.filepath = path
            bpy.ops.render.render(write_still=True)
            paths.append(path)
        _tiles_to_sheet(paths, f"{out_prefix}_{view}.png", columns)
    arm.location = (0, 0, 0)

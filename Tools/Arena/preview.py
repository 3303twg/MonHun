"""blender -b Tools/Arena/Arena.blend --python Tools/Arena/preview.py"""
from math import radians
from pathlib import Path
import bpy

here = Path(__file__).resolve().parent
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 1600
scene.render.resolution_y = 900
scene.render.filepath = str(here / "preview.png")
scene.render.film_transparent = False
world = bpy.data.worlds.new("Night")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.02, 0.04, 0.08, 1)
bg.inputs[1].default_value = 0.4

# Simple clay look using object colors already assigned.
for obj in scene.objects:
    if obj.type != "MESH":
        continue
    mat = bpy.data.materials.new(obj.name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    col = obj.color
    bsdf.inputs["Base Color"].default_value = (col[0], col[1], col[2], 1)
    if obj.name == "Beacon":
        bsdf.inputs["Emission Color"].default_value = (0.1, 0.7, 1, 1)
        bsdf.inputs["Emission Strength"].default_value = 8
    obj.data.materials.clear()
    obj.data.materials.append(mat)

sun = bpy.data.objects.new("Moon", bpy.data.lights.new("Moon", "SUN"))
sun.data.energy = 3.2
sun.data.color = (0.62, 0.76, 1)
sun.rotation_euler = (radians(43), 0, radians(-33))
scene.collection.objects.link(sun)

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 28
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

views = [
    ("preview.png", (46, -52, 26), (radians(64), 0, radians(42))),
    ("preview_top.png", (0.01, 0.01, 92), (0, 0, 0)),
    ("preview_gate.png", (-36, 0, 7.2), (radians(78), 0, radians(-90))),
    ("preview_inner.png", (8, -14, 4.2), (radians(76), 0, radians(28))),
]
for name, loc, rot in views:
    cam.location = loc
    cam.rotation_euler = rot
    scene.render.filepath = str(here / name)
    bpy.ops.render.render(write_still=True)
    print("wrote", name)

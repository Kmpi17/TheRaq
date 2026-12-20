# Comprueba cómo cae cada pantalón sobre cada calzado (2026-12-20), sin abrir la ventana de Blender:
#   blender.exe -b personaje_base.blend --python prueba_bajos.py -- <carpeta de salida>
# Deja un render por pantalón, calzado y postura, e imprime cuántas caras se cruzan. Unas pocas son normales (el bajo se
# apoya en el empeine); más de 50 es que el calzado atraviesa la tela.
import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
PANTS = ["Jeans", "SkinnyJeans", "SkinnyRipped", "Khakis", "CamoCargo", "Sweatpants"]
SHOES = ["Sneakers", "HighTops", "Boots", "BootsOpen"]
# Por pierna: cadera, rodilla, tobillo y punta, en grados.
POSES = {
    "pie": {},
    "andar": {"Izq": (-28, 8, -8, 0), "Der": (22, 38, 18, -25)},
    "agachado": {"Izq": (-85, 110, -25, 0), "Der": (-40, 115, -20, -30)},
}
arm = bpy.data.objects["Esqueleto"]
bones = arm.pose.bones

def pose(legs):
    for b in bones:
        b.rotation_mode = 'XYZ'
        b.rotation_euler = (0, 0, 0)
    for side, (hip, knee, ankle, toe) in legs.items():
        for name, deg in (("Cadera", hip), ("Rodilla", knee), ("Rotula", knee / 2), ("Tobillo", ankle), ("Punta", toe)):
            bones[name + side].rotation_euler = (math.radians(deg), 0, 0)
    bpy.context.view_layer.update()

def posed_tree(name):
    ob = bpy.data.objects[name].evaluated_get(bpy.context.evaluated_depsgraph_get())
    bm = bmesh.new()
    bm.from_mesh(ob.to_mesh())
    bm.transform(ob.matrix_world)
    return BVHTree.FromBMesh(bm)

def show(name, visible):
    ob = bpy.data.objects["Ropa_" + name]
    ob.hide_render = not visible
    ob.hide_viewport = False
    ob.hide_set(False)

scene = bpy.context.scene
for ob in bpy.data.objects:
    if ob.type == "MESH":
        ob.hide_render = True
camera = bpy.data.objects.new("CamaraBajos", bpy.data.cameras.new("CamaraBajos"))
camera.data.lens = 60
scene.collection.objects.link(camera)
scene.camera = camera
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.render.resolution_x = scene.render.resolution_y = 300

for pants in PANTS:
    for shoes in SHOES:
        show(pants, True)
        show(shoes, True)
        crossings = {}
        for name, legs in POSES.items():
            pose(legs)
            crossings[name] = len(posed_tree("Ropa_" + pants).overlap(posed_tree("Ropa_" + shoes)))
            feet = (arm.matrix_world @ bones["TobilloIzq"].head + arm.matrix_world @ bones["TobilloDer"].head) / 2
            camera.location = feet + Vector((1.2, -0.9, 0.4))
            camera.rotation_euler = (feet - camera.location).to_track_quat('-Z', 'Y').to_euler()
            scene.render.filepath = os.path.join(OUT, f"{pants}_{shoes}_{name}.png")
            bpy.ops.render.render(write_still=True)
        print("bajos", pants, shoes, crossings, "REVISAR" if max(crossings.values()) > 50 else "bien")
        show(pants, False)
        show(shoes, False)

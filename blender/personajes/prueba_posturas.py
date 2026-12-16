import bpy, bmesh, math
from mathutils.bvhtree import BVHTree

arm = bpy.data.objects["Esqueleto"]
pb = arm.pose.bones

def rot(n, x=0, y=0, z=0):
    b = pb[n]; b.rotation_mode = 'XYZ'; b.rotation_euler = (math.radians(x), math.radians(y), math.radians(z))

def reset():
    for b in pb:
        b.rotation_mode = 'XYZ'; b.rotation_euler = (0, 0, 0)

def evaluated(n):
    dg = bpy.context.evaluated_depsgraph_get()
    o = bpy.data.objects[n].evaluated_get(dg)
    bm = bmesh.new(); bm.from_mesh(o.to_mesh()); bm.transform(o.matrix_world)
    return bm

def outside_set(inner, outer, tol=0.003):
    bo = evaluated(outer); tree = BVHTree.FromBMesh(bo)
    bi = evaluated(inner); out = set()
    for v in bi.verts:
        loc, n, i, d = tree.find_nearest(v.co)
        if loc is not None and (v.co - loc).dot(n) > tol:
            out.add(v.index)
    return out, len(bi.verts)

PAIRS = [("Ropa_Jeans", "Ropa_Tee"), ("Cuerpo_Brazos", "Ropa_Tee_Mangas"),
         ("Cuerpo_Torso", "Ropa_Tee"), ("Cuerpo_Brazos", "Ropa_Tee")]

def rest_inside():
    reset(); bpy.context.view_layer.update()
    res = {}
    for a, b in PAIRS:
        out, n = outside_set(a, b)
        ob = bpy.data.objects[a]
        hidden = {v.index for v in ob.data.vertices if a == "Ropa_Jeans" and v.co.z < 0.66}
        if a == "Cuerpo_Brazos":   # el antebrazo, por debajo de la boca de la manga, va a la vista: no cuenta
            mouth = min(v.co.z for v in bpy.data.objects["Ropa_Tee_Mangas"].data.vertices)
            hidden |= {v.index for v in ob.data.vertices if v.co.z < mouth}
        res[(a, b)] = set(range(n)) - out - hidden
    return res

POSES = {
    "agachado": {"CaderaIzq": (-95, 0, 0), "CaderaDer": (-95, 0, 0), "RodillaIzq": (120, 0, 0), "RodillaDer": (120, 0, 0)},
    "zancada": {"CaderaIzq": (-65, 0, 0), "RodillaIzq": (70, 0, 0), "CaderaDer": (25, 0, 0), "RodillaDer": (40, 0, 0)},
    "patada_lado": {"CaderaIzq": (0, 0, 45), "RodillaIzq": (30, 0, 0)},
    "apuntar": {"HombroDer": (-85, 0, 0), "CodoDer": (0, 0, 0), "HombroIzq": (-70, 0, -20), "CodoIzq": (-40, 0, 0), "Craneo": (0, 30, 0)},
    "escalar": {"HombroDer": (-160, 0, 0), "HombroIzq": (-160, 0, 0), "CodoDer": (-20, 0, 0), "CodoIzq": (-20, 0, 0)},
    "brazos": {"HombroIzq": (70, 0, 0), "CodoIzq": (-80, 0, 0), "HombroDer": (0, 0, 70), "CodoDer": (0, 0, 0), "Craneo": (0, 50, 0)},
    # Pecho, cuello y clavículas (2026-12-16).
    "encogerse": {"ClaviculaIzq": (0, 0, 15), "ClaviculaDer": (0, 0, -15)},
    "doblarse": {"Columna": (25, 0, 0), "Pecho": (25, 0, 0), "Cuello": (-15, 0, 0)},
    "girar": {"Columna": (0, 20, 0), "Pecho": (0, 25, 0), "Cuello": (0, 25, 0), "Craneo": (0, 30, 0)},
}

def run(names=None):
    inside = rest_inside()
    out = {}
    for name, rots in POSES.items():
        if names and name not in names:
            continue
        reset()
        for bn, r in rots.items():
            rot(bn, *r)
        bpy.context.view_layer.update()
        out[name] = {}
        for a, b in PAIRS:
            o, _ = outside_set(a, b)
            out[name][a.split("_")[-1] + "/" + b.split("_")[-1]] = len(o & inside[(a, b)])
    reset(); bpy.context.view_layer.update()
    return out

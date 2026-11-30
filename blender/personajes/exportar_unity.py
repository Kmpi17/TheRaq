# Exporta el personaje de personaje_base.blend al juego (se ejecuta en Blender, con la escena ya construida):
#   exec(open(r"E:/gtachiraq/blender/personajes/exportar_unity.py", encoding="utf-8").read())
# Escribe en Assets/_Project/Models/PersonajeBase/:
#   personaje_base.json  mallas (en ejes de Unity), UV, submallas por material, pesos de los huesos.
#   Tex_*.png            texturas. Las de ropa que se tiñen van divididas por su color base (quedan en gris con los
#                        pliegues), para que el juego les ponga el color de la prenda; piel, cara y suela, tal cual.
# Ejes: Blender (Z arriba, mira a -Y, izquierda +X) -> Unity (Y arriba, mira a +Z, izquierda -X): (x, y, z) -> (-x, z, -y).
# Es una simetría, así que se da la vuelta al orden de los triángulos.
import json
import os
import bpy
from mathutils import Vector
import numpy as np

OUT = r"E:/gtachiraq/Assets/_Project/Models/PersonajeBase"
# Color con el que se pintó cada tejido que el juego tiñe (las mismas cifras de personaje_base.py).
TINTED = {
    "Tex_CamisetaXL": (0.90, 0.90, 0.88),
    "Tex_VaqueroBaggy": (0.42, 0.53, 0.67),
    "Tex_Zapatilla": (0.93, 0.93, 0.92),
    "Tex_Gorra": (0.08, 0.08, 0.09),
}
if "CLOTH_BASE" not in globals():   # ejecutado suelto: solo hace falta la tabla de colores de vestuario.py
    exec(open(r"E:/gtachiraq/blender/personajes/vestuario.py", encoding="utf-8").read())
TINTED.update(CLOTH_BASE)          # las del vestuario (vestuario.py)
# Versión ligera (LOD1) para los personajes de lejos: cada malla, reducida a esta parte de sus triángulos (las pequeñas
# se quedan como están). La lleva el juego en un LODGroup.
LOD1_RATIO = 0.35
LOD1_MIN_TRIS = 120

def texture_of(mat):
    node = next((n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None)
    return node.image if node else None

def save_png(img, name):
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    if name in TINTED:
        base = np.array(TINTED[name], dtype=np.float32)
        px[..., :3] = np.clip(px[..., :3] / base, 0, 1)
    tmp = bpy.data.images.new("_export_" + name, w, h, alpha=False)
    tmp.pixels.foreach_set(px.ravel())
    tmp.filepath_raw = os.path.join(OUT, name + ".png")
    tmp.file_format = "PNG"
    tmp.save()
    bpy.data.images.remove(tmp)

def lod_copy(ob):
    """Copia reducida (Decimate por colapso, conserva pesos y UV) sin el esqueleto; None si es pequeña."""
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if tris < LOD1_MIN_TRIS:
        return None
    cp = ob.copy()
    cp.data = ob.data.copy()
    bpy.context.scene.collection.objects.link(cp)
    for mod in list(cp.modifiers):
        cp.modifiers.remove(mod)
    dec = cp.modifiers.new("Reducir", "DECIMATE")
    dec.ratio = max(LOD1_RATIO, 60.0 / tris)
    dec.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(cp.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    cp.modifiers.clear()
    old = cp.data
    cp.data = me
    bpy.data.meshes.remove(old)
    cp.name = ob.name + "_LOD1"
    cp.hide_render = ob.hide_render
    return cp

def mesh_data(ob, bones, images):
    me = ob.data
    me.calc_loop_triangles()
    normals = me.corner_normals
    uv_layer = me.uv_layers.active.data
    groups = {g.index: g.name for g in ob.vertex_groups}
    mw = ob.matrix_world
    nw = mw.to_3x3().inverted().transposed()
    verts, norms, uvs, bidx, bw = [], [], [], [], []
    src = []                                             # (vértice, esquina) de Blender de cada vértice exportado
    index = {}
    subs = [[] for _ in me.materials] or [[]]
    for tri in me.loop_triangles:
        corner = []
        for loop in tri.loops:
            vi = me.loops[loop].vertex_index
            n = (nw @ normals[loop].vector).normalized()
            uv = uv_layer[loop].uv
            key = (vi, round(uv.x, 5), round(uv.y, 5), round(n.x, 3), round(n.y, 3), round(n.z, 3))
            if key not in index:
                index[key] = len(verts) // 3
                src.append((vi, loop))
                co = mw @ me.vertices[vi].co
                verts += [-co.x, co.z, -co.y]
                norms += [-n.x, n.z, -n.y]
                uvs += [uv.x, uv.y]
                ws = sorted(((g.weight, bones.index(groups[g.group])) for g in me.vertices[vi].groups
                             if groups.get(g.group) in bones and g.weight > 0), reverse=True)[:4]
                total = sum(w for w, _ in ws) or 1.0
                ws += [(0.0, 0)] * (4 - len(ws))
                for w, b in ws:
                    bidx.append(b)
                    bw.append(w / total)
            corner.append(index[key])
        subs[min(tri.material_index, len(subs) - 1)] += [corner[0], corner[2], corner[1]]
    textures, tinted = [], []
    for mat in me.materials:
        img = texture_of(mat)
        textures.append(img.name if img else "")
        tinted.append(bool(img) and img.name in TINTED)
        if img:
            images[img.name] = img
    tris, starts = [], []
    for sub in subs:
        starts.append(len(tris))
        tris += sub
    shapes = blend_shapes(ob, src, mw, nw)
    print(f"{ob.name}: {len(verts) // 3} vértices, {len(tris) // 3} triángulos" + (f", {len(shapes)} blend shapes" if shapes else ""))
    return {
        "blendShapes": shapes, "sockets": ob.get("hand_sockets", ""),
        "name": ob.name, "hidden": ob.hide_render, "textures": textures, "tinted": tinted,
        "vertices": verts, "normals": norms, "uv": uvs,
        "triangles": tris, "submeshStarts": starts, "boneIndex": bidx, "boneWeight": bw,
    }, len(tris) // 3

def blend_shapes(ob, src, mw, nw):
    """Shape keys «Grupo@peso» → blend shapes de Unity con fotogramas intermedios (deltas de posición y normal, en
    los ejes de Unity). Las mallas reducidas (_LOD1) no las llevan."""
    keys = ob.data.shape_keys
    if not keys or ob.name.endswith("_LOD1"):
        return []
    basis = keys.key_blocks[0]
    bco = [mw @ v.co for v in basis.data]
    bn = basis.normals_split_get()
    shapes = {}
    for kb in keys.key_blocks[1:]:
        name, _, w = kb.name.partition("@")
        weight = float(w or 100)
        kn = kb.normals_split_get()
        dv, dn = [], []
        for vi, loop in src:
            d = (mw @ kb.data[vi].co) - bco[vi]
            dv += [round(-d.x, 6), round(d.z, 6), round(-d.y, 6)]
            a = (nw @ Vector(bn[loop * 3:loop * 3 + 3])).normalized()
            b = (nw @ Vector(kn[loop * 3:loop * 3 + 3])).normalized()
            e = b - a
            dn += [round(-e.x, 5), round(e.z, 5), round(-e.y, 5)]
        shapes.setdefault(name, []).append({"weight": weight, "deltaVertices": dv, "deltaNormals": dn})
    out = []
    for name, frames in shapes.items():
        frames.sort(key=lambda f: f["weight"])
        out.append({"name": name, "frames": frames})
    return out

def export():
    os.makedirs(OUT, exist_ok=True)
    arm = bpy.data.objects["Esqueleto"]
    bones = [b.name for b in arm.data.bones]
    meshes, images = [], {}
    total = [0, 0]
    for ob in sorted((o for o in bpy.data.objects if o.type == "MESH" and o.parent == arm), key=lambda o: o.name):
        if ob.name.endswith("_LOD1"):
            continue
        data, n = mesh_data(ob, bones, images)
        meshes.append(data)
        lod = lod_copy(ob)
        if lod:
            data1, n1 = mesh_data(lod, bones, images)
            me = lod.data
            bpy.data.objects.remove(lod, do_unlink=True)
            bpy.data.meshes.remove(me)
            meshes.append(data1)
        else:
            n1 = n
        if not ob.hide_render:
            total[0] += n; total[1] += n1
    print("conjunto de inicio: %d triángulos, de lejos %d" % tuple(total))
    for img in bpy.data.images:                          # también las caras sueltas
        if img.name.startswith("Tex_"):
            images[img.name] = img
    for name, img in images.items():
        save_png(img, name)
    with open(os.path.join(OUT, "personaje_base.json"), "w", encoding="utf-8") as f:
        json.dump({"bones": bones, "meshes": meshes}, f, separators=(",", ":"))
    print("exportado a", OUT, "texturas:", sorted(images))

export()

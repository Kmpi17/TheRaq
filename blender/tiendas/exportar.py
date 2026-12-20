"""
Exportador común de las salas de tienda (issue #77): de la colección «Sala_<id>» de Blender a
Assets/_Project/Models/Tiendas/<id>.json y sus Tex_Tienda_*.png. Lo lee PrototypeSceneBuilder.ShopRooms.cs.

Exporta lo que hay en la escena, así que los cambios hechos a mano también salen. Si la sala no cumple (no cabe en la
cáscara, pasa de triángulos, materiales o luces, o le falta un punto), lo avisa y no escribe nada.

El JSON va en el espacio de Unity: x a lo ancho (0 en el centro), y hacia arriba (0 en el suelo de la sala), z hacia el
fondo (0 en la cara interior del frente).
"""
import json
import math
import re
from pathlib import Path

import bpy

from salas import ALTO, FONDO, PREFIJO, UMBRAL

TRIANGULOS, TRIANGULOS_REPLETA = 15000, 25000           # reglas.md, «Tope de detalle» (#73)
REPLETAS = ("empenos", "belleza", "ropa", "dolar")
MATERIALES = 12
LUCES, LUCES_CON_SOMBRA = 4, 1
GRUPOS = ("fijo", "detalle")                            # fijo: lo que sigue a la vista de lejos
VENDE = ("dependiente", "caja", "jugador", "pagar")
PUNTOS = {"barberia": ("dependiente",), "bar": ("dependiente", "jugador")}   # los demás tipos, VENDE
HOLGURA = 0.011


def r(v, n=4):
    return round(float(v), n) + 0.0                     # + 0.0: nunca «-0.0»


def unity(v):
    return [r(v[0]), r(v[2]), r(v[1])]


def _partes(o):
    """Nombre sin el «.001» que pone Blender al repetirlo, y ese número (para ordenar siempre igual)."""
    m = re.fullmatch(r"(.*?)(?:\.(\d{3,}))?", o.name)
    return m[1], int(m[2] or 0)


def _malla(objetos, materiales):
    """Une las mallas de un grupo en una, con una submalla por material."""
    verts, norms, uvs, vistos, subs = [], [], [], {}, {}
    for ob in objetos:
        me = ob.data
        me.calc_loop_triangles()
        normales, uv = me.corner_normals, me.uv_layers.active.data
        mundo, giro = ob.matrix_world, ob.matrix_world.to_3x3().inverted().transposed()
        for tri in me.loop_triangles:
            esquinas = []
            for i in tri.loops:
                co = unity(mundo @ me.vertices[me.loops[i].vertex_index].co)
                n = unity((giro @ normales[i].vector).normalized())
                t = [r(uv[i].uv.x), r(uv[i].uv.y)]
                clave = (*co, *n, *t)
                if clave not in vistos:
                    vistos[clave] = len(verts) // 3
                    verts += co
                    norms += n
                    uvs += t
                esquinas.append(vistos[clave])
            # Unity cuenta las caras en sentido horario. Con una escala en espejo ya vienen así.
            if mundo.determinant() > 0:
                esquinas = [esquinas[0], esquinas[2], esquinas[1]]
            subs.setdefault(me.materials[tri.material_index].name, []).extend(esquinas)
    tris, inicios, indices = [], [], []
    for nombre in sorted(subs):
        inicios.append(len(tris))
        indices.append(materiales.index(nombre))
        tris += subs[nombre]
    return {"vertices": verts, "normals": norms, "uv": uvs, "triangles": tris, "submeshStarts": inicios, "materials": indices}


def _imagen(m):
    return next((n.image for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None) if m.node_tree else None


def leer(col):
    """Los datos de la sala y las imágenes que usa, sin comprobar nada."""
    bpy.context.view_layer.update()
    objetos = sorted(col.all_objects, key=_partes)
    mallas = [o for o in objetos if o.type == "MESH" and o.data.polygons]
    mats = {m.name: m for o in mallas for m in o.data.materials if m}
    nombres = sorted(mats)
    datos = {"id": col["id"], "type": col["tipo"], "doorLeft": col["puerta"] == "izq", "width": r(col["ancho"]), "depth": FONDO, "height": ALTO,
             "materials": [], "meshes": [], "colliders": [], "lamps": [], "points": []}
    for n in nombres:
        m, img = mats[n], _imagen(mats[n])
        datos["materials"].append({"name": n, "texture": img.name if img else "", "color": m.get("tinte", "#FFFFFF"), "glow": r(m.get("brillo", 0)),
                                   "alpha": r(m.get("alfa", 1)), "smoothness": r(m.get("pulido", 0.05))})
    for g in GRUPOS:
        suyas = [o for o in mallas if o.get("grupo", "detalle") == g]
        if suyas:
            datos["meshes"].append({"group": g, **_malla(suyas, nombres)})
    for o in objetos:
        nombre, sitio = _partes(o)[0].partition("_")[2], unity(o.matrix_world.translation)
        if o.type == "EMPTY" and o.name.startswith("Col_"):
            lado = 2 * o.empty_display_size
            datos["colliders"].append({"name": nombre, "center": sitio, "size": [r(abs(s) * lado) for s in (o.scale.x, o.scale.z, o.scale.y)],
                                       "climb": bool(o.get("trepar", False)), "cover": bool(o.get("cubre", True))})
        elif o.type == "LIGHT":
            datos["lamps"].append({"name": nombre, "position": sitio, "color": o.get("tinte", "#FFFFFF"), "range": r(o.get("alcance", 5)),
                                   "intensity": r(o.get("intensidad", 1)), "shadows": bool(o.data.use_shadow), "flicker": o.get("parpadea", "")})
        elif o.type == "EMPTY" and o.name.startswith("Punto_"):
            mira = o.matrix_world.to_3x3().col[1]
            datos["points"].append({"name": nombre, "position": sitio, "yaw": r(math.degrees(math.atan2(mira.x, mira.y)), 2),
                                    "activity": o.get("actividad", ""), "capacity": int(o.get("plazas", 1))})
    return datos, {_imagen(m).name: _imagen(m) for m in mats.values() if _imagen(m)}


def triangulos(datos):
    return sum(len(m["triangles"]) for m in datos["meshes"]) // 3


def comprobar(datos):
    """Lo que impide usar la sala, en frases. Vacío: está bien."""
    fallos = []
    tope = TRIANGULOS_REPLETA if datos["type"] in REPLETAS else TRIANGULOS
    if triangulos(datos) > tope:
        fallos.append(f"pasa de triángulos: {triangulos(datos)} de {tope}")
    if len(datos["materials"]) > MATERIALES:
        fallos.append(f"pasa de materiales: {len(datos['materials'])} de {MATERIALES}")
    fallos += [f"el material {m['name']} no tiene textura" for m in datos["materials"] if not m["texture"]]
    if len(datos["lamps"]) > LUCES:
        fallos.append(f"pasa de luces: {len(datos['lamps'])} de {LUCES}")
    if sum(x["shadows"] for x in datos["lamps"]) > LUCES_CON_SOMBRA:
        fallos.append("solo una luz puede llevar sombra")
    fallos += [f"la luz {x['name']} parpadea con un material que no está: {x['flicker']}" for x in datos["lamps"]
               if x["flicker"] and x["flicker"] not in [m["name"] for m in datos["materials"]]]
    if not any(m["group"] == "fijo" for m in datos["meshes"]):
        fallos.append("no hay nada en el grupo fijo (paredes, suelo, techo)")

    lados = ((-datos["width"] / 2, datos["width"] / 2), (0, ALTO), (-UMBRAL, FONDO))

    def dentro(sitio, medio=(0, 0, 0)):
        return all(a - HOLGURA <= p - m and p + m <= b + HOLGURA for p, m, (a, b) in zip(sitio, medio, lados))
    for m in datos["meshes"]:
        for eje, (a, b) in enumerate(lados):
            v = m["vertices"][eje::3]
            if min(v) < a - HOLGURA or max(v) > b + HOLGURA:
                fallos.append(f"no cabe en la cáscara: el grupo {m['group']} va de {min(v):.2f} a {max(v):.2f} en {'xyz'[eje]} (sitio: {a:.2f} a {b:.2f})")
    fallos += [f"la colisión {c['name']} se sale de la cáscara" for c in datos["colliders"] if not dentro(c["center"], [s / 2 for s in c["size"]])]
    fallos += [f"{p['name']} está fuera de la sala" for p in datos["points"] + datos["lamps"] if not dentro(p["position"])]

    hay = {p["name"] for p in datos["points"]}
    fallos += [f"falta el punto {p}" for p in PUNTOS.get(datos["type"], VENDE) if p not in hay]
    return fallos


def exportar(id, destino):
    """Comprueba y escribe. Devuelve los fallos (vacío: exportada)."""
    datos, imagenes = leer(bpy.data.collections[PREFIJO + id])
    fallos = comprobar(datos)
    if fallos:
        print(f"AVISO: la sala {id} no se exporta:")
        for f in fallos:
            print("  -", f)
        return fallos
    destino = Path(destino)
    destino.mkdir(parents=True, exist_ok=True)
    with open(destino / f"{id}.json", "w", encoding="utf-8", newline="\n") as f:
        json.dump(datos, f, ensure_ascii=False, separators=(",", ":"))
        f.write("\n")
    for nombre, img in sorted(imagenes.items()):
        img.filepath_raw = str(destino / f"{nombre}.png")
        img.file_format = "PNG"
        img.save()
    print(f"{id}: {triangulos(datos)} triángulos, {len(datos['materials'])} materiales, {len(datos['lamps'])} luces, {len(datos['points'])} puntos")
    return []

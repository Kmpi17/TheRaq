"""
Monta las salas de tienda y las exporta a Unity (issue #77).

  Sin abrir Blender:   blender -b --python blender/tiendas/tiendas.py -- prueba [otra…] [--captura carpeta] [--destino carpeta]
  Con Blender abierto: pestaña Scripting, abrir este archivo y Run Script (monta y exporta lo que diga SALAS).

Una sala sale de su ficha (docs/estructuras/fichas-tiendas/fichas.json), de su distribución (distribuciones.py) y de los
muebles de MUEBLES. Los de cada familia, con lo propio de sus locales, van en su archivo (licores.py).
"""
import importlib
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

SALAS = ["licores_franja"]                    # lo que se monta con Run Script

_aqui = Path(globals().get("__file__", ""))
if not (_aqui.is_file() and _aqui.name == "tiendas.py"):
    _aqui = Path(r"E:/gtachiraq/blender/tiendas/tiendas.py")    # desde el editor de texto de Blender
_aqui = _aqui.resolve()
AQUI, RAIZ = _aqui.parent, _aqui.parents[2]
FICHAS = RAIZ / "docs/estructuras/fichas-tiendas"
DESTINO = RAIZ / "Assets/_Project/Models/Tiendas"

sys.dont_write_bytecode = True
for p in (AQUI, FICHAS):
    if str(p) not in sys.path:
        sys.path.insert(0, str(p))
import distribuciones  # noqa: E402
import salas  # noqa: E402
import exportar  # noqa: E402
import letras  # noqa: E402
import licores_dibujos  # noqa: E402
import licores  # noqa: E402
for modulo in (distribuciones, salas, exportar, letras, licores_dibujos, licores):
    importlib.reload(modulo)                # con Blender abierto, coge los cambios de los scripts
from salas import ALTO, FONDO, Taller, atlas, material, materiales_ficha, pintar_caja, pintar_estante, pintar_liso, textura  # noqa: E402


# ---------------------------------------------------------------- sala de prueba

FICHA_PRUEBA = {"id": "prueba", "tipo": "licores", "ancho": 10, "puerta": "der", "pared": ["crema", "#CFC39A"],
                "suelo": ["ajedrezado verde y hueso", "#5E7358", "#CFC8B2"], "mostrador": ["madera oscura", "#4A3222"]}


def prueba():
    """La sala más pequeña que usa todo: los dos grupos, atlas, cristal, tubos, luces con y sin sombra y puntos."""
    f = FICHA_PRUEBA
    t, m = Taller(f["id"], f["tipo"], f["ancho"], f["puerta"]), materiales_ficha(f)
    W = t.W
    t.cascara(m["pared"], m["suelo"], m["techo"])

    img, a = atlas("Prueba", {"estante": pintar_estante, "caja": pintar_caja, "liso": pintar_liso})
    muebles = material("MueblesPrueba", img)
    liso = textura("Liso", pintar_liso)
    tubo = material("Tubo", liso, "#F2F7FF", brillo=1.6)
    cristal = material("Blindado", liso, "#C7DBDB", alfa=0.2, pulido=0.8)

    # Mostrador a todo lo ancho con el blindado encima, y la caja detrás.
    t.caja("Mostrador", (0, W), (0, 1.04), (4.66, 5.36), m["mostrador"], "fijo", sin=("abajo", "lejos", "puerta"))
    t.colision("Mostrador", (0, W), (0, 1.04), (4.66, 5.36))
    t.caja("Cristal", (0, W), (1.04, ALTO), (4.72, 4.76), cristal, sin=("abajo", "arriba", "lejos", "puerta"))
    t.colision("Cristal", (0, W), (1.04, ALTO), (4.72, 4.76), cubre=False)
    c = W * 0.6
    t.caja("Caja", (c - 0.2, c + 0.2), (1.04, 1.34), (4.95, 5.3), muebles, trozo={"fondo": a["caja"], "resto": a["liso"]}, sin=("abajo",))

    # Estantería en la pared lejana, góndola baja que se puede saltar y un cubo redondo.
    t.caja("Estanteria", (0, 0.4), (0, 2.0), (1.0, 4.2), muebles, trozo={"puerta": a["estante"], "resto": a["liso"]}, sin=("abajo", "lejos"))
    t.colision("Estanteria", (0, 0.4), (0, 2.0), (1.0, 4.2))
    t.caja("Gondola", (2.6, 5.2), (0, 1.2), (1.84, 2.76), muebles, trozo={"calle": a["estante"], "fondo": a["estante"], "resto": a["liso"]}, sin=("abajo",))
    t.colision("Gondola", (2.6, 5.2), (0, 1.2), (1.84, 2.76), trepar=True)
    t.torno("Cubo", W - 0.35, 4.2, [(0, 0.2), (0.6, 0.26)], m["mostrador"])

    # Dos tubos y sus luces: la de la sala, con sombra; la de detrás del mostrador, sin ella.
    for nombre, z in (("TuboSala", 2.4), ("TuboCaja", 6.0)):
        t.caja(nombre, (W / 2 - 0.6, W / 2 + 0.6), (ALTO - 0.07, ALTO - 0.02), (z - 0.1, z + 0.1), tubo, trozo=(0, 0, 1, 1))
    t.lampara("Sala", W / 2, 1.9, 2.4, alcance=9.0, intensidad=1.4, sombra=True)
    t.lampara("Caja", W / 2, 1.9, 6.0, alcance=4.5, intensidad=0.7)

    t.punto("dependiente", c, 6.0)
    t.punto("caja", c, 5.0, altura=1.04)
    t.punto("jugador", c - 1.2, 4.1, mira=(c - 1.2, 5))
    t.punto("pagar", c, 4.1, mira=(c, 5))
    t.punto("cola1", c + 1.0, 4.1, mira=(c, 4.1))
    t.punto("mirar1", 0.9, 2.5, mira=(0, 2.5))
    t.punto("asiento1", W - 0.5, 2.8, mira=(0, 2.8), actividad="Sit")


# ---------------------------------------------------------------- salas de las fichas

# tipo -> {nombre del mueble en distribuciones.py: función(taller, materiales, ficha, (x0, z0, x1, z1), clase)}
MUEBLES = {"licores": licores.MUEBLES}
# tipo -> función(taller, materiales, ficha): luces, carteles, objeto único y detalle del barrio
PROPIO = {"licores": licores.propio}


def ante(x, z, muebles):
    """El punto del mueble más cercano: hacia donde mira quien está parado delante."""
    cerca = [(min(max(x, x0), x1), min(max(z, z0), z1)) for _, x0, z0, x1, z1, _ in muebles]
    return min(cerca, key=lambda p: math.hypot(p[0] - x, p[1] - z))


def desde_ficha(id):
    """Cáscara, muebles, puntos y lo propio del local. Si a la ficha le falta algún mueble por modelar, dice cuáles."""
    fichas = json.loads((FICHAS / "fichas.json").read_text(encoding="utf-8"))["fichas"]
    ficha = next((f for f in fichas if f["id"] == id), None)
    if not ficha:
        raise SystemExit(f"No hay ninguna ficha «{id}» en fichas.json")
    plano = distribuciones.DISTRIBUCIONES[ficha["tipo"]][ficha["dist"]](round(ficha["ancho"] - salas.MUROS, 2))
    muebles, p = MUEBLES.get(ficha["tipo"], {}), plano.puntos
    faltan = sorted({m[0] for m in plano.muebles} - set(muebles))
    if faltan or ficha["tipo"] not in PROPIO:
        raise SystemExit(f"{id}: falta por modelar: {', '.join(faltan) or 'lo propio del local'}")
    t, mats = Taller(id, ficha["tipo"], ficha["ancho"], ficha["puerta"]), materiales_ficha(ficha)
    # Lo más pisado: de la puerta a la caja y de ahí a lo que se mira.
    puerta = t.W - salas.JAMBA - salas.PUERTA / 2
    ruta = [(puerta, 0), (puerta, p["pagar"][1] - 0.6), p["pagar"], p["mirar2"], p["mirar1"]] if "gastado" in mats else None
    t.cascara(mats["pared"], mats["suelo"], mats["techo"], mats.get("gastado"), ruta)
    for nombre, x0, z0, x1, z1, clase in plano.muebles:
        muebles[nombre](t, mats, ficha, (x0, z0, x1, z1), clase)
    caja = p.get("caja")
    for nombre, (x, z) in p.items():
        mira = ante(x, z, plano.muebles) if nombre.startswith("mirar") else None
        if caja and nombre.startswith(("dependiente", "jugador", "pagar", "cola")):
            mira = caja
        t.punto(nombre, x, z, mira=mira)
    PROPIO[ficha["tipo"]](t, mats, ficha)


# ---------------------------------------------------------------- captura y arranque

def captura(id, carpeta):
    """Dos vistas de la sala en Blender: desde la puerta y desde arriba, sin el techo."""
    col = bpy.data.collections[salas.PREFIJO + id]
    W, lado = col["ancho"], -1 if col["puerta"] == "izq" else 1
    esc = bpy.context.scene
    esc.render.resolution_x, esc.render.resolution_y = 1280, 720
    esc.world = esc.world or bpy.data.worlds.new("Mundo")
    cam = bpy.data.objects.new("CamaraSala", bpy.data.cameras.new("CamaraSala"))
    esc.collection.objects.link(cam)
    esc.camera = cam
    carpeta = Path(carpeta).resolve()
    carpeta.mkdir(parents=True, exist_ok=True)
    tapan = ("Techo", "ParedFrente", "ParedSobrePuerta")
    vistas = {"puerta": ((lado * (W / 2 - 0.6), 0.3, 1.7), (-lado * W * 0.15, 5, 1.0), 18),
              "arriba": ((0, -4.5, 9.5), (0, FONDO / 2 + 0.2, 0), 28)}
    for nombre, (desde, hacia, lente) in vistas.items():
        cam.location, cam.data.lens = desde, lente
        cam.rotation_euler = (Vector(hacia) - Vector(desde)).to_track_quat("-Z", "Y").to_euler()
        for o in col.objects:
            o.hide_render = nombre == "arriba" and o.name.startswith(tapan)
        esc.render.filepath = str(carpeta / f"blender_{id}_{nombre}.png")
        bpy.ops.render.render(write_still=True)
    for o in col.objects:
        o.hide_render = False
    bpy.data.objects.remove(cam, do_unlink=True)


def principal(args):
    """Monta, exporta y, si se pide, captura. Devuelve True si alguna sala no se pudo exportar."""
    ids, destino, fotos, args = [], DESTINO, None, iter(args)
    for a in args:
        if a == "--captura":
            fotos = next(args)
        elif a == "--destino":
            destino = Path(next(args))
        else:
            ids.append(a)
    salas.limpiar()
    mal = False
    for id in ids or SALAS:
        if id == "prueba":
            prueba()
        else:
            desde_ficha(id)
        mal |= bool(exportar.exportar(id, destino))
        if fotos:
            captura(id, fotos)
    return mal


if bpy.app.background:
    bpy.ops.wm.read_factory_settings(use_empty=True)    # sin el cubo ni la luz de inicio
    sys.exit(int(principal(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])))
principal([])

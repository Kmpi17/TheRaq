"""
Piezas para montar una sala de tienda en Blender a partir de su ficha (issue #77). Lo usa tiendas.py.

Espacio de la sala (metros): x = 0 en la pared LEJOS de la puerta y x = W en la de la puerta, z = 0 en la cara interior
del frente y z = 7,06 en el fondo, y = altura sobre el suelo. Es el de docs/estructuras/fichas-tiendas/distribuciones.py.
Con la puerta a la izquierda la sala sale en espejo, pero los carteles se siguen leyendo bien.

En Blender la sala queda de pie y tal como se ve en el juego: X a lo ancho (centrada), Y hacia el fondo, Z hacia arriba.
Todo lo que importa al juego son objetos que se ven y se pueden mover a mano antes de exportar:
  mallas (propiedad «grupo»: fijo o detalle), Col_* (cajas de colisión), Luz_* (lámparas) y Punto_* (sitios).
"""
import math
import zlib

import bpy
import numpy as np
from mathutils import Vector

FONDO = 7.06            # de la cara interior del frente a la del fondo
ALTO = 3.13             # del suelo (0,17 m sobre la calle) al techo (3,3 m)
MUROS = 0.44            # lo que quitan los dos muros al ancho del local
PUERTA, PUERTA_ALTO = 1.4, 2.28   # hueco; alto sobre el suelo de la sala
JAMBA = 0.48            # de la pared de la puerta al hueco
UMBRAL = 0.2            # el suelo sigue por debajo del hueco de la puerta
TEX = 128
PREFIJO = "Sala_"


# ---------------------------------------------------------------- limpiar

def limpiar():
    """Quita solo lo que hizo este script: lo demás del archivo no se toca."""
    for c in [c for c in bpy.data.collections if c.name.startswith(PREFIJO)]:
        for ob in list(c.objects):
            bpy.data.objects.remove(ob, do_unlink=True)
        bpy.data.collections.remove(c)
    for datos, prefijo in ((bpy.data.meshes, PREFIJO), (bpy.data.lights, "Luz_"), (bpy.data.materials, "Tienda_"), (bpy.data.images, "Tex_Tienda_")):
        for x in [x for x in datos if x.name.startswith(prefijo) and x.users == 0]:
            datos.remove(x)


# ---------------------------------------------------------------- texturas (128 px, pintadas por código)

def color(hexa):
    return tuple(int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5))


def _azar(nombre):
    """Semilla por nombre: la textura sale igual se pinte cuando se pinte."""
    return np.random.default_rng(zlib.crc32(nombre.encode()))


def _manchas(rng, celdas, fuerza):
    """Manchas suaves que encajan al repetir la textura."""
    g = np.kron(rng.random((celdas, celdas)), np.ones((TEX // celdas, TEX // celdas)))
    k = TEX // celdas // 2
    for _ in range(3):
        g = (g + np.roll(g, k, 0) + np.roll(g, k, 1) + np.roll(g, (-k, -k), (0, 1))) / 4
    return (g - 0.5) * 2 * fuerza


def _rejilla():
    v, u = np.mgrid[0:TEX, 0:TEX]
    return u, v                              # v = 0 abajo


def _grano(rng, fuerza):
    return (rng.random((TEX, TEX)) - 0.5) * fuerza


def _tonos(base, tono):
    return np.clip(np.asarray(base)[None, None, :] * tono[..., None], 0, 1)


def pintar_yeso(rng):
    """Pared pintada, gastada. Casi blanca: el color lo pone el material."""
    return _tonos((0.93, 0.92, 0.9), 1 + _manchas(rng, 4, 0.10) + _manchas(rng, 16, 0.05) + _grano(rng, 0.05))


def pintar_techo(rng):
    """Cuatro placas de techo registrable con su perfil y los agujeritos."""
    u, v = _rejilla()
    tono = 0.95 + _manchas(rng, 4, 0.07) + _grano(rng, 0.04)
    tono[rng.random((TEX, TEX)) < 0.03] *= 0.75
    tono[(u % 64 < 3) | (v % 64 < 3)] = 0.72
    return _tonos((0.93, 0.92, 0.87), tono)


def pintar_suelo(a, b):
    """Ajedrezado de 4 × 4 losas de dos colores, con junta y desgaste."""
    def pintar(rng):
        u, v = _rejilla()
        par = ((u // 32 + v // 32) % 2 == 0)[..., None]
        tono = 1 + _manchas(rng, 4, 0.12) + _grano(rng, 0.06)
        tono[(u % 32 == 0) | (v % 32 == 0)] *= 0.7
        return np.clip(np.where(par, np.array(color(a)), np.array(color(b))) * tono[..., None], 0, 1)
    return pintar


def pintar_suelo_gastado(a, b):
    """El mismo ajedrezado donde más se pisa: los dos colores se acercan al gris de la base y asoman rozaduras."""
    def pintar(rng):
        rgb = pintar_suelo(a, b)(rng)
        base = np.array((0.50, 0.47, 0.41))
        roce = np.clip(0.42 + _manchas(rng, 8, 0.5) + _grano(rng, 0.2), 0.12, 0.8)[..., None]
        return np.clip(rgb * (1 - roce) + base * roce, 0, 1)
    return pintar


def pintar_liso(rng):
    """Laminado, chapa o plástico: casi blanco, con roces horizontales."""
    roces = (rng.random((TEX, 1)) - 0.5) * 0.08
    return _tonos((0.94, 0.94, 0.94), 1 + roces + _manchas(rng, 8, 0.05) + _grano(rng, 0.03))


def pintar_estante(rng):
    """Frente de estantería: cuatro baldas con género de colores apagados."""
    u, v = _rejilla()
    rgb = np.full((TEX, TEX, 3), 0.12)
    tonos = [color(c) for c in ("#8E3B2E", "#C9B26A", "#4F6B57", "#D8D2C2", "#3F5673", "#A8652F")]
    for balda in range(4):
        x, y = 0, balda * 32
        while x < TEX:
            ancho, alto = int(rng.integers(6, 13)), int(rng.integers(14, 25))
            caja = (u >= x + 1) & (u < x + ancho) & (v >= y + 4) & (v < y + 4 + alto)
            rgb[caja] = np.array(tonos[int(rng.integers(len(tonos)))]) * (0.85 + 0.3 * rng.random())
            rgb[caja & (v > y + 8) & (v < y + 13)] = (0.86, 0.84, 0.76)      # etiqueta
            x += ancho
        rgb[(v >= y) & (v < y + 4)] = (0.55, 0.55, 0.54)
    return np.clip(rgb * (1 + _grano(rng, 0.06)[..., None]), 0, 1)


def pintar_caja(rng):
    """Frente de la caja registradora: pantalla verde y teclas."""
    u, v = _rejilla()
    rgb = np.full((TEX, TEX, 3), 0.16)
    rgb[(v > 84) & (v < 112) & (u > 14) & (u < 114)] = (0.16, 0.36, 0.22)
    rgb[(v > 12) & (v < 72) & (u > 14) & (u < 114) & (u % 14 > 3) & (v % 14 > 3)] = (0.66, 0.65, 0.6)
    return np.clip(rgb * (1 + _grano(rng, 0.08)[..., None]), 0, 1)


def _imagen(nombre, rgb):
    alto, ancho = rgb.shape[:2]
    img = bpy.data.images.new(nombre, ancho, alto)
    px = np.ones((alto, ancho, 4), np.float32)
    px[..., :3] = rgb
    img.pixels.foreach_set(px.ravel())
    img.update()
    return img


def textura(nombre, pintar):
    nombre = "Tex_Tienda_" + nombre
    return bpy.data.images.get(nombre) or _imagen(nombre, pintar(_azar(nombre)))


def atlas(nombre, trozos):
    """
    Una textura con varios dibujos de 128 px, para que una familia de muebles gaste un solo material.
    trozos = {"nombre del trozo": función de pintar}. Devuelve (imagen, {trozo: (u0, v0, u1, v1)}).
    """
    lado = 2 ** math.ceil(math.log2(math.sqrt(len(trozos))))     # potencia de dos: con otro tamaño Unity la reescala
    nombre = "Tex_Tienda_" + nombre
    lienzo = np.zeros((lado * TEX, lado * TEX, 3))
    sitios = {}
    borde = 0.5 / (lado * TEX)               # medio píxel, para que no se cuele el dibujo vecino
    for i, (trozo, pintar) in enumerate(trozos.items()):
        f, c = divmod(i, lado)
        lienzo[f * TEX:(f + 1) * TEX, c * TEX:(c + 1) * TEX] = pintar(_azar(nombre + trozo))
        sitios[trozo] = (c / lado + borde, f / lado + borde, (c + 1) / lado - borde, (f + 1) / lado - borde)
    return bpy.data.images.get(nombre) or _imagen(nombre, lienzo), sitios


def material(nombre, img, tinte="#FFFFFF", brillo=0.0, alfa=1.0, pulido=0.05):
    """
    Material de la sala. El nombre lleva el tinte, porque en Unity dos salas con el mismo nombre comparten material.
    brillo: cuánto luce solo (tubos, letreros); alfa < 1: cristal; pulido: 0 mate, 1 espejo.
    """
    nombre = f"Tienda_{nombre}_{tinte[1:].upper()}"
    m = bpy.data.materials.get(nombre)
    if m:
        return m
    m = bpy.data.materials.new(nombre)
    m["tinte"], m["brillo"], m["alfa"], m["pulido"] = tinte, float(brillo), float(alfa), float(pulido)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tx = nt.nodes.new("ShaderNodeTexImage")
    tx.image = img
    tx.interpolation = "Closest"
    mezcla = nt.nodes.new("ShaderNodeVectorMath")
    mezcla.operation = "MULTIPLY"
    mezcla.inputs[1].default_value = [c ** 2.2 for c in color(tinte)]
    nt.links.new(tx.outputs["Color"], mezcla.inputs[0])
    nt.links.new(mezcla.outputs[0], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1 - pulido
    bsdf.inputs["Alpha"].default_value = alfa
    if brillo > 0:
        nt.links.new(mezcla.outputs[0], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = brillo
    return m


# ---------------------------------------------------------------- la sala

class Taller:
    """Monta una sala. Las medidas, siempre en el espacio de la sala (ver arriba)."""

    def __init__(self, id, tipo, ancho_local, puerta):
        self.id, self.tipo, self.puerta = id, tipo, puerta
        self.W = round(ancho_local - MUROS, 2)
        self.izq = puerta == "izq"
        self.rng = np.random.default_rng(zlib.crc32(id.encode()))    # reparte solo lo pequeño
        self.col = bpy.data.collections.new(PREFIJO + id)
        bpy.context.scene.collection.children.link(self.col)
        self.col["id"], self.col["tipo"], self.col["puerta"], self.col["ancho"] = id, tipo, puerta, self.W

    # ---- espacio

    def X(self, x):
        return (self.W - x if self.izq else x) - self.W / 2

    def _rango(self, x):
        return sorted((self.X(x[0]), self.X(x[1])))

    def _objeto(self, nombre, caras, mat, grupo):
        """caras = [(esquinas en Blender, uv de cada esquina)], en sentido antihorario vistas desde fuera."""
        verts, polis, uvs = [], [], []
        for esquinas, uv in caras:
            polis.append(tuple(range(len(verts), len(verts) + len(esquinas))))
            verts += esquinas
            uvs += uv
        me = bpy.data.meshes.new(f"{PREFIJO}{self.id}_{nombre}")
        me.from_pydata(verts, [], polis)
        capa = me.uv_layers.new(name="UV")
        for i, uv in enumerate(uvs):
            capa.data[i].uv = uv
        me.materials.append(mat)
        ob = bpy.data.objects.new(nombre, me)
        ob["grupo"] = grupo
        self.col.objects.link(ob)
        return ob

    def _cara(self, origen, derecha, arriba, mosaico, trozo):
        """Rectángulo con la textura derecha visto desde fuera. mosaico = metros por repetición; trozo = sitio del atlas."""
        o, d, a = Vector(origen), Vector(derecha), Vector(arriba)
        u0, v0, u1, v1 = trozo if trozo else (0, 0, d.length / mosaico, a.length / mosaico)
        return [o, o + d, o + d + a, o + a], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]

    # ---- formas

    def caja(self, nombre, x, y, z, mat, grupo="detalle", mosaico=1.0, trozo=None, sin=()):
        """
        Caja de (x0, x1) × (y0, y1) × (z0, z1). sin: caras que no se ven y se ahorran («abajo», «arriba», «calle», «fondo»,
        «lejos» y «puerta»: hacia dónde miran). trozo: un sitio del atlas, o {cara: sitio, "resto": sitio}.
        """
        (a, b), (p, q), (h0, h1) = self._rango(x), z, y
        w, f, h = b - a, q - p, h1 - h0
        izquierda, derecha = ("puerta", "lejos") if self.izq else ("lejos", "puerta")
        lados = {
            "calle": ((a, p, h0), (w, 0, 0), (0, 0, h)), "fondo": ((b, q, h0), (-w, 0, 0), (0, 0, h)),
            izquierda: ((a, q, h0), (0, -f, 0), (0, 0, h)), derecha: ((b, p, h0), (0, f, 0), (0, 0, h)),
            "arriba": ((a, p, h1), (w, 0, 0), (0, f, 0)), "abajo": ((a, q, h0), (w, 0, 0), (0, -f, 0)),
        }
        sitio = trozo if isinstance(trozo, dict) else {"resto": trozo}
        caras = [self._cara(*l, mosaico, sitio.get(n, sitio.get("resto"))) for n, l in lados.items() if n not in sin]
        return self._objeto(nombre, caras, mat, grupo)

    def plano(self, nombre, x, y, z, mira, mat, grupo="detalle", mosaico=1.0, trozo=None):
        """
        Rectángulo de una cara. mira: «calle», «fondo», «lejos», «puerta», «arriba» o «abajo»; en la medida que no tiene
        grosor se da un solo número. Con trozo=(0, 0, 1, 1) la textura entra entera (carteles), nunca en espejo.
        """
        def par(v):
            return v if isinstance(v, tuple) else (v, v)
        (a, b), (h0, h1), (p, q) = self._rango(par(x)), par(y), par(z)
        w, f, h = b - a, q - p, h1 - h0
        if mira in ("lejos", "puerta"):
            mira = "derecha" if (mira == "puerta") != self.izq else "izquierda"
        lado = {
            "calle": ((a, p, h0), (w, 0, 0), (0, 0, h)), "fondo": ((b, p, h0), (-w, 0, 0), (0, 0, h)),
            "izquierda": ((a, q, h0), (0, -f, 0), (0, 0, h)), "derecha": ((a, p, h0), (0, f, 0), (0, 0, h)),
            "arriba": ((a, p, h0), (w, 0, 0), (0, f, 0)), "abajo": ((a, q, h0), (w, 0, 0), (0, -f, 0)),
        }[mira]
        return self._objeto(nombre, [self._cara(*lado, mosaico, trozo)], mat, grupo)

    def torno(self, nombre, x, z, perfil, mat, grupo="detalle", lados=10, mosaico=1.0):
        """Pieza redonda de pie en (x, z). perfil = [(altura, radio), …] de abajo arriba; las tapas se cierran solas."""
        cx, caras = self.X(x), []

        def punto(r, i, y):
            a = math.tau * (i % lados) / lados
            return Vector((cx + r * math.cos(a), z + r * math.sin(a), y))
        for (y0, r0), (y1, r1) in zip(perfil, perfil[1:]):
            vuelta = math.tau * max(r0, r1) / mosaico
            for i in range(lados):
                u0, u1 = i / lados * vuelta, (i + 1) / lados * vuelta
                caras.append(([punto(r0, i, y0), punto(r0, i + 1, y0), punto(r1, i + 1, y1), punto(r1, i, y1)],
                              [(u0, y0 / mosaico), (u1, y0 / mosaico), (u1, y1 / mosaico), (u0, y1 / mosaico)]))
        for (y, r), orden in ((perfil[0], range(lados - 1, -1, -1)), (perfil[-1], range(lados))):
            if r > 0.005:
                aro = [punto(r, i, y) for i in orden]
                caras.append((aro, [(v.x / mosaico, v.y / mosaico) for v in aro]))
        return self._objeto(nombre, caras, mat, grupo)

    # ---- lo que usa el juego

    def _vacio(self, nombre, tipo, sitio, tamano):
        ob = bpy.data.objects.new(nombre, None)
        ob.empty_display_type, ob.empty_display_size, ob.location = tipo, tamano, sitio
        self.col.objects.link(ob)
        return ob

    def colision(self, nombre, x, y, z, trepar=False, cubre=True):
        """Caja con la que se choca. trepar: se puede escalar; cubre: sirve para cubrirse (lo transparente, no)."""
        a, b = self._rango(x)
        ob = self._vacio("Col_" + nombre, "CUBE", ((a + b) / 2, (z[0] + z[1]) / 2, (y[0] + y[1]) / 2), 0.5)
        ob.scale = (b - a, z[1] - z[0], y[1] - y[0])
        ob["trepar"], ob["cubre"] = trepar, cubre
        return ob

    def lampara(self, nombre, x, y, z, tinte="#EBF5FF", alcance=8.0, intensidad=1.8, sombra=False, parpadea=None):
        """
        Luz de verdad (máximo 4 por sala, y solo la del techo con sombra). Alcance e intensidad, en números de Unity.
        parpadea: el material del tubo con mal contacto; ese tubo y esta luz bajan a la vez.
        """
        luz = bpy.data.lights.new("Luz_" + nombre, "POINT")
        luz.color, luz.energy, luz.use_shadow = color(tinte), intensidad * 60, sombra
        ob = bpy.data.objects.new("Luz_" + nombre, luz)
        ob.location = (self.X(x), z, y)
        ob["tinte"], ob["alcance"], ob["intensidad"] = tinte, float(alcance), float(intensidad)
        ob["parpadea"] = parpadea.name if parpadea else ""
        self.col.objects.link(ob)
        return ob

    def punto(self, nombre, x, z, mira=None, actividad="", plazas=1, altura=0.0):
        """
        Sitio con nombre (dependiente, caja, jugador, pagar, cola1, mirar1, asiento1…). mira = (x, z) hacia donde se
        mira; sin ella, a la calle. actividad: «Sit» o «Hangout» si ahí se pone gente del barrio (barbería, bar).
        """
        ob = self._vacio("Punto_" + nombre, "ARROWS", (self.X(x), z, altura), 0.4)
        dx, dy = (self.X(mira[0]) - self.X(x), mira[1] - z) if mira else (0, -1)
        ob.rotation_euler = (0, 0, math.atan2(-dx, dy))     # su eje Y mira hacia ahí
        ob["actividad"], ob["plazas"] = actividad, plazas
        return ob

    # ---- la cáscara

    def suelo(self, limpio, gastado, ruta, medio=0.95):
        """
        Suelo en losas de medio metro: gastadas las que pillan a menos de `medio` de la ruta [(x, z), …], y alguna suelta en
        el borde. Es una sola superficie: nada se solapa.
        """
        def lejos(x, z):
            mejor = math.inf
            for (ax, az), (bx, bz) in zip(ruta, ruta[1:]):
                dx, dz = bx - ax, bz - az
                k = min(1, max(0, ((x - ax) * dx + (z - az) * dz) / ((dx * dx + dz * dz) or 1)))
                mejor = min(mejor, math.hypot(x - ax - k * dx, z - az - k * dz))
            return mejor
        # Por columnas de Blender (no de la sala), para que el ajedrezado siga de una losa a otra también en espejo.
        columnas, filas = math.ceil(self.W / 0.5), math.ceil(FONDO / 0.5)
        for j in range(filas):
            tipos = []
            for i in range(columnas):
                b = (i + 0.5) * 0.5
                tipos.append(lejos(self.W - b if self.izq else b, (j + 0.5) * 0.5) + self.rng.uniform(-0.3, 0.3) < medio)
            i = 0
            while i < columnas:
                k = i
                while k < columnas and tipos[k] == tipos[i]:
                    k += 1
                b0, b1, z0, z1 = i * 0.5, min(k * 0.5, self.W), j * 0.5, min((j + 1) * 0.5, FONDO)
                x = (self.W - b1, self.W - b0) if self.izq else (b0, b1)
                self.plano("Suelo", x, 0, (z0, z1), "arriba", gastado if tipos[i] else limpio, "fijo", trozo=(b0 / 2, z0 / 2, b1 / 2, z1 / 2))
                i = k

    def cascara(self, pared, suelo, techo, gastado=None, ruta=None):
        """
        Paredes, suelo y techo con el hueco de la puerta. Sus colisiones las pone Unity, iguales en todas las salas.
        gastado y ruta: el suelo de donde más se pisa y por dónde se pasa.
        """
        W = self.W
        d0, d1 = W - JAMBA - PUERTA, W - JAMBA
        if gastado:
            self.suelo(suelo, gastado, ruta)
        else:
            self.plano("Suelo", (0, W), 0, (0, FONDO), "arriba", suelo, "fijo", 2.0)
        self.plano("Umbral", (d0, d1), 0, (-UMBRAL, 0), "arriba", suelo, "fijo", 2.0)
        self.plano("Techo", (0, W), ALTO, (0, FONDO), "abajo", techo, "fijo", 1.2)
        self.plano("ParedFondo", (0, W), (0, ALTO), FONDO, "calle", pared, "fijo", 2.0)
        self.plano("ParedLejos", 0, (0, ALTO), (0, FONDO), "puerta", pared, "fijo", 2.0)
        self.plano("ParedPuerta", W, (0, ALTO), (0, FONDO), "lejos", pared, "fijo", 2.0)
        self.plano("ParedFrenteA", (0, d0), (0, ALTO), 0, "fondo", pared, "fijo", 2.0)
        self.plano("ParedFrenteB", (d1, W), (0, ALTO), 0, "fondo", pared, "fijo", 2.0)
        self.plano("ParedSobrePuerta", (d0, d1), (PUERTA_ALTO, ALTO), 0, "fondo", pared, "fijo", 2.0)


def materiales_ficha(ficha):
    """Pared, suelo, techo y mostrador con los colores de la ficha; y «gastado», si su suelo lo está en el paso."""
    s = ficha["suelo"]
    a, b = s[1], s[2] if len(s) > 2 else s[1]
    losas = f"Suelo_{a[1:]}_{b[1:]}"
    mats = {
        "pared": material("Pared", textura("Yeso", pintar_yeso), ficha["pared"][1]),
        "suelo": material(losas, textura(losas, pintar_suelo(a, b)), pulido=0.2),
        "techo": material("Techo", textura("Techo", pintar_techo)),
        "mostrador": material("Mostrador", textura("Liso", pintar_liso), ficha["mostrador"][1], pulido=0.15),
    }
    if "gastado en el paso" in s[0]:
        mats["gastado"] = material("SueloGastado" + losas[5:], textura("SueloGastado" + losas[5:], pintar_suelo_gastado(a, b)), pulido=0.1)
    return mats

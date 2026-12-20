"""
Dibujos de las tiendas de licores (issue #82): género, superficies, carteles y pantallas, pintados por código a 128 px y
reunidos en tres texturas (`Surtido`). Todo inventado: ni marcas ni logotipos.
"""
import math

import numpy as np

import letras
from salas import TEX, _grano, _manchas, _rejilla, atlas, color, material, pintar_caja, pintar_liso, textura

VIVOS = ("#B3261E", "#D9A21B", "#2E6B3A", "#234C8C", "#C8601E", "#6B2C6E", "#D8D2C2", "#1F7C86")


# ---------------------------------------------------------------- género (tiras de 128 × 32 px: una balda de 1,2 m)

def _tira(rng, producto, fondo, hueco):
    """Una balda: productos en grupos de iguales, con algún hueco. producto(rng) -> (ancho, función que pinta uno)."""
    rgb = np.full((32, TEX, 3), fondo)
    v, u = np.mgrid[0:32, 0:TEX]
    x, lleno = 1, False
    while not lleno:
        ancho, pintar = producto(rng)
        for _ in range(int(rng.integers(2, 5))):
            if x + ancho > TEX - 1:
                lleno = True
                break
            if rng.random() > hueco:
                pintar(rgb, u - x, v)
            x += ancho + 1
    return rgb


def _elige(rng, tonos):
    return np.array(color(tonos[int(rng.integers(len(tonos)))]))


def _bolsa(rng):
    ancho, alto = int(rng.integers(12, 17)), int(rng.integers(22, 28))
    tono, otro = _elige(rng, VIVOS), _elige(rng, VIVOS + ("#F0E6C8",))

    def pintar(rgb, u, v):
        dentro = (u >= 0) & (u < ancho) & (v < alto)
        rgb[dentro] = tono * 0.9
        rgb[dentro & (abs(v - alto * 0.5 - (u - ancho / 2) * 0.35) < 4)] = otro
        rgb[dentro & (u < 2)] = np.minimum(1, tono * 1.25)
        rgb[dentro & (u > ancho - 3)] = tono * 0.6
        rgb[dentro & (v >= alto - 2)] = tono * 0.55
    return ancho, pintar


def _lata(rng):
    tono, otro = _elige(rng, VIVOS), _elige(rng, ("#E8E2D0", "#D9A21B", "#1A1A1A"))

    def pintar(rgb, u, v):
        for base in (0, 14):
            d = (u >= 0) & (u < 8) & (v >= base) & (v < base + 13)
            rgb[d] = tono * 0.85
            rgb[d & (v > base + 4) & (v < base + 9)] = otro
            rgb[d & (u == 2)] = np.minimum(1, rgb[d & (u == 2)] * 1.4)
            rgb[d & (u > 5)] *= 0.65
            rgb[d & ((v == base) | (v == base + 12))] = 0.6
    return 8, pintar


def _caja(rng):
    ancho, alto = int(rng.integers(9, 17)), int(rng.integers(17, 29))
    tono, otro = _elige(rng, VIVOS), _elige(rng, VIVOS + ("#F0E6C8",))

    def pintar(rgb, u, v):
        d = (u >= 0) & (u < ancho) & (v < alto)
        rgb[d] = tono * 0.85
        rgb[d & (v > alto * 0.55) & (v < alto * 0.85)] = otro
        rgb[d & (v > 3) & (v < alto * 0.4) & (u > 2) & (u < ancho - 3)] = (otro + tono) / 2
        rgb[d & (u == ancho - 1)] = tono * 0.5
    return ancho, pintar


def _botella(vidrios, etiquetas, tapones, cuerpo=(13, 19)):
    def producto(rng):
        ancho, alto = int(rng.integers(7, 11)), int(rng.integers(*cuerpo))
        vidrio, etiqueta, tapon = _elige(rng, vidrios), _elige(rng, etiquetas), _elige(rng, tapones)
        arriba = min(30, alto + int(rng.integers(7, 11)))

        def pintar(rgb, u, v):
            medio = (ancho - 1) / 2
            d = (u >= 0) & (u < ancho) & (v < alto)
            cuello = (abs(u - medio) <= 1.5) & (v >= alto) & (v < arriba)
            hombro = (abs(u - medio) <= ancho / 2 - (v - alto)) & (v >= alto) & (v < alto + 3)
            for zona in (d, cuello, hombro):
                rgb[zona] = vidrio
            rgb[d & (u == 1)] = np.minimum(1, vidrio * 1.9 + 0.08)
            rgb[d & (u == ancho - 1)] = vidrio * 0.6
            rgb[d & (v > 3) & (v < alto - 4)] = etiqueta
            rgb[d & (v > 6) & (v < 9) & (u > 1) & (u < ancho - 2)] = etiqueta * 0.45
            rgb[cuello & (v >= arriba - 4)] = tapon
        return ancho, pintar
    return producto


_licor = _botella(("#5B2E12", "#2E4A2A", "#B9C4C4", "#1B1512", "#8A4A16"), ("#E4D8B4", "#151515", "#B08A35", "#8E2A22", "#DAD6CC"),
                  ("#B08A35", "#151515", "#8E2A22"))
_refresco = _botella(("#3A1A10", "#2F7A3A", "#B5471C", "#A8C4CE", "#7A2046"), ("#B3261E", "#234C8C", "#D9A21B", "#E8E2D0"),
                     ("#E8E2D0", "#B3261E", "#234C8C"), (15, 21))
_cerveza = _botella(("#5B2E12", "#2E4A2A", "#8A4A16"), ("#E4D8B4", "#B3261E", "#234C8C"), ("#D9A21B",))


def _tabaco(rng):
    tono = _elige(rng, ("#B3261E", "#E8E2D0", "#D9A21B", "#2E6B3A", "#234C8C", "#E8E2D0"))

    def pintar(rgb, u, v):
        for base in (0, 11, 22):
            d = (u >= 0) & (u < 7) & (v >= base) & (v < base + 10)
            rgb[d] = (0.88, 0.86, 0.8)
            rgb[d & (v > base + 4)] = tono * 0.9
            rgb[d & (u == 6)] *= 0.6
    return 7, pintar


def _chuche(rng):
    tono, otro = _elige(rng, VIVOS), _elige(rng, ("#F0E6C8", "#D9A21B", "#E7508A"))

    def pintar(rgb, u, v):
        for base in (1, 12, 23):
            d = (u >= 0) & (u < 11) & (v >= base) & (v < base + 8)
            rgb[d] = tono
            rgb[d & (abs(v - base - 4) < 2) & (u > 1) & (u < 9)] = otro
    return 11, pintar


def genero(*productos, fondo=(0.07, 0.07, 0.07), hueco=0.05):
    """Cuatro baldas distintas en un trozo del atlas."""
    def pintar(rng):
        filas = [_tira(rng, productos[i % len(productos)], fondo, hueco) for i in range(4)]
        return np.clip(np.concatenate(filas) * (1 + _grano(rng, 0.08)[..., None]), 0, 1)
    return pintar


# ---------------------------------------------------------------- superficies

def liso(hexa, fuerza=0.08):
    def pintar(rng):
        tono = 1 + _manchas(rng, 8, fuerza) + _grano(rng, 0.06)
        return np.clip(np.array(color(hexa)) * tono[..., None], 0, 1)
    return pintar


def pintar_chapa(rng):
    """Chapa abollada y rayada, con óxido abajo."""
    u, v = _rejilla()
    tono = 0.95 + _manchas(rng, 8, 0.28) + (rng.random((TEX, 1)) - 0.5) * 0.12 + _grano(rng, 0.06)
    for _ in range(7):
        cu, cv, r = rng.integers(8, 120), rng.integers(20, 120), rng.integers(5, 13)
        tono += np.where(np.hypot(u - cu, v - cv) < r, (v - cv) / r * 0.22, 0)
    rgb = np.array((0.52, 0.53, 0.53)) * tono[..., None]
    oxido = np.clip((22 - v) / 22 + _manchas(rng, 16, 0.7), 0, 0.8)[..., None]
    return np.clip(rgb * (1 - oxido) + np.array((0.33, 0.18, 0.09)) * oxido, 0, 1)


def pintar_carton(rng):
    """Cajas de cerveza apiladas, 2 × 2, sin marca."""
    u, v = _rejilla()
    rgb = np.zeros((TEX, TEX, 3))
    for f in range(2):
        for c in range(2):
            d = (u // 64 == c) & (v // 64 == f)
            rgb[d] = np.array(color("#9A7B52")) if (f + c) % 2 else _elige(rng, VIVOS) * 0.75
            rgb[d & (abs(v % 64 - 32) < 9) & (abs(u % 64 - 32) < 22)] = (0.85, 0.8, 0.68)
    rgb[(u % 64 < 2) | (v % 64 < 2)] *= 0.4
    return np.clip(rgb * (1 + _manchas(rng, 8, 0.1) + _grano(rng, 0.08))[..., None], 0, 1)


def pintar_colgado(rng):
    """Panel perforado con género colgado: guantes, gorros, pilas, mecheros."""
    u, v = _rejilla()
    rgb = np.full((TEX, TEX, 3), 0.62)
    rgb[(u % 8 == 4) & (v % 8 == 4)] = 0.2
    for f in range(4):
        for c in range(6):
            if rng.random() < 0.14:
                continue
            x, y, tono = c * 21 + 3, f * 32 + 3, _elige(rng, VIVOS + ("#1A1A1A",))
            d = (u >= x) & (u < x + 16) & (v >= y) & (v < y + 25)
            rgb[d] = (0.86, 0.84, 0.78)
            rgb[d & (v < y + 18) & (abs(u - x - 8) < 6)] = tono * 0.85
            rgb[(abs(u - x - 8) < 1) & (v >= y + 25) & (v < y + 28)] = 0.3
    return np.clip(rgb * (1 + _grano(rng, 0.08)[..., None]), 0, 1)


def pintar_varios(rng):
    """Cuatro cuartos: 0 naranja del pez (izquierda) y agua sucia (derecha), 1 grava, 2 rasca y gana, 3 blanco roto (etiquetas de precio)."""
    rgb = np.zeros((TEX, TEX, 3))
    rgb[:64, :32] = color("#E8781E")
    rgb[:64, 32:64] = np.array(color("#4A5A2C")) * (1 + _grano(rng, 0.25))[:64, 32:64, None]
    rgb[:64, 64:] = np.array(color("#7A6A4E")) * (0.6 + 0.8 * np.kron(rng.random((16, 16)), np.ones((4, 4))))[..., None]
    for i in range(4):
        rgb[64 + i * 16:80 + i * 16, :64] = _elige(rng, VIVOS)
        rgb[68 + i * 16:74 + i * 16, 6:58] = (0.75, 0.75, 0.72)
    rgb[64:, 64:] = (0.82, 0.8, 0.72)
    return np.clip(rgb * (1 + _grano(rng, 0.08)[..., None]), 0, 1)


# ---------------------------------------------------------------- carteles

def _papel(rng, hexa):
    return np.clip(np.array(color(hexa)) * (1 + _manchas(rng, 4, 0.06) + _grano(rng, 0.04))[..., None], 0, 1)


def cartel(papel, tinta, lineas, mano=True, marco=False):
    """Papel con líneas [(texto, altura, escala)]. mano: letra a rotulador; si no, impreso."""
    def pintar(rng):
        rgb = _papel(rng, papel)
        for texto, v, escala in lineas:
            letras.escribir(rgb, texto, TEX / 2, v, escala, color(tinta), rng if mano else None)
        if marco:
            u, v = _rejilla()
            rgb[(u < 5) | (u > 122) | (v < 5) | (v > 122)] = color(tinta)
        return rgb
    return pintar


def rotulos(arriba, abajo, papel, tinta):
    """Dos letreros alargados en un trozo: cada uno ocupa media altura."""
    def pintar(rng):
        rgb = _papel(rng, papel)
        for texto, v in ((arriba, 64), (abajo, 0)):
            escala = 3 if letras.ancho(texto, 3) < 122 else 2
            letras.escribir(rgb, texto, TEX / 2, v + 32 - 3.5 * escala, escala, color(tinta))
        return rgb
    return pintar


def pintar_precios(rng):
    """Cuatro cartones de precio."""
    rgb = np.zeros((TEX, TEX, 3))
    for i, (texto, papel) in enumerate((("2/$1", "#E9D24A"), ("$.99", "#E98A3A"), ("$1.50", "#E9E4D2"), ("$3.99", "#E9D24A"))):
        f, c = divmod(i, 2)
        trozo = np.tile(np.array(color(papel)), (64, 64, 1))
        letras.escribir(trozo, texto, 32, 24, 2, color("#8E1A14"), rng)
        rgb[f * 64:f * 64 + 64, c * 64:c * 64 + 64] = trozo
    return rgb


def pintar_reloj(rng):
    u, v = _rejilla()
    d, rgb = np.hypot(u - 64, v - 64), np.full((TEX, TEX, 3), 0.1)
    rgb[d < 56] = (0.88, 0.86, 0.78)
    for h in range(12):
        a = math.tau * h / 12
        rgb[np.hypot(u - 64 - 46 * math.sin(a), v - 64 - 46 * math.cos(a)) < 4] = 0.1
    for a, largo, grueso in ((math.tau * 0.78, 28, 3), (math.tau * 0.2, 42, 2)):
        s = (u - 64) * math.sin(a) + (v - 64) * math.cos(a)
        rgb[(s > 0) & (s < largo) & (abs((u - 64) * math.cos(a) - (v - 64) * math.sin(a)) < grueso)] = 0.1
    return rgb


def pintar_anuncio(rng):
    """Papel de vecino con tiras para arrancar."""
    rgb = _papel(rng, "#E6E2D2")
    letras.escribir(rgb, "ROOM", 64, 96, 3, (0.12, 0.12, 0.14), rng)
    letras.escribir(rgb, "FOR RENT", 64, 72, 2, (0.12, 0.12, 0.14), rng)
    rgb[44:60:6, 16:112] = 0.45
    for i in range(8):
        rgb[:30, i * 16:i * 16 + 1] = 0.35
        if rng.random() < 0.4:
            rgb[:28, i * 16 + 1:i * 16 + 16] = 0.62      # tira arrancada
    return rgb


def pintar_cerveza(rng):
    """Cartel de cerveza fría, sin marca: una botella con gotas."""
    u, v = _rejilla()
    rgb = np.array(color("#16406B")) * (0.6 + 0.7 * v / TEX)[..., None]
    cuerpo = (abs(u - 64) < 17) & (v > 26) & (v < 74)
    hombro = (abs(u - 64) < 17 - (v - 74) * 0.8) & (v >= 74) & (v < 88)
    cuello = (abs(u - 64) < 6) & (v >= 86) & (v < 104)
    rgb[cuerpo | hombro | cuello] = color("#8A4A16")
    rgb[cuerpo & (v > 38) & (v < 62)] = color("#E4D8B4")
    rgb[(rng.random((TEX, TEX)) < 0.02) & (abs(u - 64) < 20)] = 0.85
    letras.escribir(rgb, "ICE COLD", 64, 8, 2, (0.92, 0.92, 0.95))
    letras.escribir(rgb, "BEER", 64, 107, 2, (0.95, 0.8, 0.3))
    return np.clip(rgb, 0, 1)


# ---------------------------------------------------------------- lo que luce

def pintar_camaras(rng):
    """Monitor partido en cuatro: cada cámara ve un trozo de tienda en gris verdoso."""
    u, v = _rejilla()
    a, b = u % 64, v % 64
    rgb = np.zeros((TEX, TEX, 3))
    for i in range(4):
        f, c = divmod(i, 2)
        gris = np.where(b < 26 + a * (0.2 if c else -0.2), 0.42, 0.22)
        gris = np.where((abs(a - 20 - 8 * f) < 9) & (b > 12) & (b < 40), 0.12, gris)
        gris = np.where((abs(a - 46) < 7) & (b > 18) & (b < 46), 0.5, gris)
        d = (u // 64 == c) & (v // 64 == f)
        rgb[d] = (gris[..., None] * np.array((0.8, 1.0, 0.9)))[d]
    rgb[(a < 2) | (b < 2)] = 0.02
    rgb[v % 3 == 0] *= 0.8
    return np.clip(rgb * (1 + _grano(rng, 0.3)[..., None]), 0, 1)


def pintar_tele(rng):
    """Tele pequeña con el tiempo: mapa inventado, nube y grados."""
    u, v = _rejilla()
    rgb = np.tile(np.array(color("#2A5C9A")), (TEX, TEX, 1))
    rgb[np.hypot((u - 50) / 1.5, v - 60 + 6 * np.sin(u / 9)) < 28] = color("#3E7A48")
    for cu, cv in ((82, 82), (94, 88), (104, 80)):
        rgb[np.hypot(u - cu, v - cv) < 11] = 0.9
    rgb[v < 24] = color("#8E1A14")
    letras.escribir(rgb, "SNOW 18", 64, 6, 2, (1, 1, 1))
    rgb[v % 4 == 0] *= 0.8
    return np.clip(rgb * (1 + _grano(rng, 0.15)[..., None]), 0, 1)


def pintar_loteria(rng):
    u, v = _rejilla()
    rgb = np.tile(np.array(color("#7A1E6A")), (TEX, TEX, 1))
    rgb[(u // 16 + v // 16) % 2 == 0] = color("#A8307A")
    rgb[(v > 78) & (v < 112) & (u > 10) & (u < 118)] = color("#F0D040")
    letras.escribir(rgb, "LOTTO", 64, 84, 3, color("#5A1050"))
    for i, n in enumerate(("7", "21", "40")):
        cu = 26 + i * 38
        rgb[np.hypot(u - cu, v - 40) < 16] = 0.95
        letras.escribir(rgb, n, cu, 36, 1, (0.1, 0.1, 0.1))
    return rgb


def pintar_salida(rng):
    rgb = np.tile(np.array(color("#5A0E0A")), (TEX, TEX, 1))
    letras.escribir(rgb, "EXIT", 64, 50, 4, (1.0, 0.55, 0.45))
    return rgb


# ---------------------------------------------------------------- materiales

class Surtido:
    """Los materiales de la familia y, por nombre, dónde está cada dibujo (g: género; c: carteles; l: lo que luce)."""

    def __init__(self):
        frio = (0.42, 0.50, 0.54)
        img, self.g = atlas("Licores", {
            "bolsas": genero(_bolsa, hueco=0.08), "latas": genero(_lata, _caja), "cajas": genero(_caja, _lata, _bolsa),
            "refresco": genero(_refresco), "licor1": genero(_licor), "licor2": genero(_licor, hueco=0.1),
            "tabaco": genero(_tabaco, hueco=0.02), "chuches": genero(_chuche, hueco=0.03),
            "chapa": pintar_chapa, "carton": pintar_carton, "aluminio": liso("#A9ADAD"), "negro": liso("#1C1D1E"),
            "beis": liso("#B8AE94", 0.14), "caja": pintar_caja, "colgado": pintar_colgado, "varios": pintar_varios})
        self.mueble = material("Licores", img)
        img, self.c = atlas("CartelesLicores", {
            "no_credit": cartel("#F08A2C", "#161616", [("NO", 80, 5), ("CREDIT", 34, 3)]),
            "ebt": cartel("#E9E6DA", "#1E6A3A", [("EBT", 72, 5), ("ACCEPTED", 34, 2)], mano=False, marco=True),
            "no_loitering": cartel("#E9E6DA", "#A01C16", [("NO", 76, 5), ("LOITERING", 40, 2)], mano=False, marco=True),
            "rotulos1": rotulos("COLD BEER", "LIQUOR", "#7E1F18", "#F0E2B8"),
            "rotulos2": rotulos("CIGARETTES", "LOTTERY", "#7E1F18", "#F0E2B8"),
            "precios": pintar_precios, "reloj": pintar_reloj, "anuncio": pintar_anuncio, "cerveza": pintar_cerveza,
            "mostaza": liso("#C9951F"), "gris": liso("#8B8D8A", 0.12)})
        self.cartel = material("CartelesLicores", img)
        img, self.l = atlas("LuzLicores", {
            "nevera1": genero(_refresco, _lata, _cerveza, fondo=frio, hueco=0.1), "nevera2": genero(_lata, _cerveza, fondo=frio, hueco=0.16),
            "frio": liso("#6F8089"), "camaras": pintar_camaras, "tele": pintar_tele, "loteria": pintar_loteria, "salida": pintar_salida})
        self.luz = material("LuzLicores", img, brillo=0.75)
        blanco = textura("Liso", pintar_liso)
        self.tubo = material("Tubo", blanco, "#F2F7FF", brillo=1.6)
        self.tubo_malo = material("TuboMalo", blanco, "#F2F7FF", brillo=1.6)
        self.cristal = material("Blindado", blanco, "#C7DBDB", alfa=0.2, pulido=0.8)
        self.agua = material("AguaTurbia", blanco, "#5E7A3C", alfa=0.45, pulido=0.6)


def parte(sitio, u0, v0, u1, v1):
    """Un pedazo (de 0 a 1) de un trozo del atlas."""
    a, b, c, d = sitio
    return a + (c - a) * u0, b + (d - b) * v0, a + (c - a) * u1, b + (d - b) * v1


def balda(sitio, n, largo=1.0):
    """La tira n de un trozo de género (hay cuatro); largo: qué parte de sus 1,2 m se usa."""
    n %= 4
    return parte(sitio, 0, n / 4 + 0.004, largo, (n + 1) / 4 - 0.004)


def cuarto(sitio, n):
    f, c = divmod(n, 2)
    return parte(sitio, c / 2 + 0.02, f / 2 + 0.02, c / 2 + 0.48, f / 2 + 0.48)


def mitad(sitio, arriba):
    return parte(sitio, 0, 0.5, 1, 1) if arriba else parte(sitio, 0, 0, 1, 0.5)

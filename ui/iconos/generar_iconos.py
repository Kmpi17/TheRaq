"""Iconos de la interfaz «Bajo las vías»: siluetas macizas de plantilla de espray (con sus puentes cortados).

Cada icono se define una vez, en una rejilla de 24 × 24 (y hacia abajo), y sale en dos sitios:
  - Assets/_Project/Resources/UI/Iconos/<nombre>.png (blanco, 128 px; el juego lo tiñe)
  - ui/iconos/iconos.json (trazados SVG, los que usa el archivo de Figma)
Uso: python ui/iconos/generar_iconos.py   (necesita Pillow y shapely)
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw
from shapely.affinity import rotate
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/_Project/Resources/UI/Iconos"
SIZE, SS = 128, 4


def P(*c): return Polygon([(c[i], c[i + 1]) for i in range(0, len(c), 2)])
def R(x, y, w, h): return box(x, y, x + w, y + h)
def C(x, y, r): return Point(x, y).buffer(r, 12)
def L(w, *c): return LineString([(c[i], c[i + 1]) for i in range(0, len(c), 2)]).buffer(w / 2, cap_style=2, join_style=2)
def U(*s): return unary_union(s)
def T(s, a): return rotate(s, a, origin=(12, 12))


ICONS = {
    # HUD
    "vida": U(R(9, 3, 6, 18), R(3, 9, 18, 6)) - R(11.5, 3, 1, 4.5) - R(11.5, 16.5, 1, 4.5),
    "chaleco": P(5, 3, 9, 3, 10, 7, 14, 7, 15, 3, 19, 3, 19, 8, 21, 11, 21, 21, 3, 21, 3, 11, 5, 8) - R(11.5, 9, 1, 12) - R(5, 14, 5, 1) - R(14, 14, 5, 1),
    "energia": P(14, 2, 5, 13.5, 11, 13.5, 9, 22, 19, 9.5, 13, 9.5),
    "dinero": R(2, 6, 20, 12) - (C(12, 12, 4) - C(12, 12, 2.6)) - R(4, 8, 2, 2) - R(18, 14, 2, 2),
    "placa": P(12, 2, 15, 4, 20, 4, 20, 12, 17, 18, 12, 22, 7, 18, 4, 12, 4, 4, 9, 4) - P(12, 7, 13.4, 10.3, 17, 10.6, 14.3, 13, 15.1, 16.5, 12, 14.6, 8.9, 16.5, 9.7, 13, 7, 10.6, 10.6, 10.3),
    "pistola": U(P(2, 6, 21, 6, 22, 7.5, 22, 11, 13, 11, 12, 14, 9, 14, 7.5, 20, 2.5, 20, 4.5, 11, 2, 11)) - R(8.5, 6, .9, 3) - R(10.6, 6, .9, 3) - P(9.4, 11, 11.8, 11, 11.2, 12.8, 9, 12.8),
    "larga": U(P(1, 10, 6, 9, 22.5, 9, 22.5, 11, 17, 11, 17, 12.5, 12, 12.5, 11, 13, 9.8, 17, 7.2, 17, 8, 13, 5.5, 13, 1, 16), P(12, 13.3, 15, 13.3, 16, 19, 13.2, 19), R(9, 6.8, 5, 1.4)) - R(16, 9, .8, 2),
    "blanca": U(T(P(11, 1, 13.5, 4, 13.5, 14, 11, 14), 45), T(R(9.5, 14.8, 5.5, 1.6), 45), T(R(10.8, 17, 2.9, 6), 45)),
    "municion": U(*[U(R(x, 10, 4.5, 9), P(x, 9, x + .6, 5.5, x + 2.25, 3, x + 3.9, 5.5, x + 4.5, 9), R(x, 19.8, 4.5, 1.7)) for x in (3, 9.75, 16.5)]),
    "punos": U(R(4, 8, 3.4, 7), R(8, 6, 3.4, 9), R(12, 6, 3.4, 9), R(16, 7, 3.4, 8), P(4, 15.8, 20, 15.8, 18, 21, 7, 21)),
    # Objetos
    "botiquin": (U(R(2, 7, 20, 14), R(8, 3.5, 8, 3.6)) - R(9.5, 5, 5, 2)) - U(R(10.8, 9.5, 2.4, 9), R(7.5, 12.8, 9, 2.4)),
    "comida": U(P(4, 10, 6, 6, 18, 6, 20, 10), R(3, 11.3, 18, 2), P(4, 14.6, 20, 14.6, 19, 19, 5, 19)) - R(8, 7.5, 1.2, 1) - R(13, 7.2, 1.2, 1),
    "pollo": U(rotate(P(12, 1, 16, 2.5, 18.2, 6.5, 17.6, 10.5, 15, 14, 13.6, 15.4, 10.4, 15.4, 9, 14, 6.4, 10.5, 5.8, 6.5, 8, 2.5), 45, origin=(12, 12)),
               rotate(U(R(11, 16.2, 2, 4.6), C(10.6, 21.4, 1.7), C(13.4, 21.4, 1.7)), 45, origin=(12, 12))) - rotate(U(L(.9, 8.6, 5, 8.6, 9), L(.9, 12, 4, 12, 7)), 45, origin=(12, 12)),
    "pizza": U(P(2, 6.5, 4, 3.5, 12, 2, 20, 3.5, 22, 6.5), P(3.2, 7.7, 20.8, 7.7, 12, 22.5)) - C(9, 10.6, 1.6) - C(14.6, 11.4, 1.6) - C(11.8, 16, 1.4),
    "bebida": P(8, 8, 9.5, 5, 9.5, 2, 14.5, 2, 14.5, 5, 16, 8, 16, 22, 8, 22) - R(8, 11, 8, 1) - R(8, 17, 8, 1) - R(9.5, 4, 5, .7),
    "hierba": U(*[rotate(P(12, 2, 14, 9, 12, 15, 10, 9), a, origin=(12, 15)) for a in (0, 42, -42, 84, -84)], R(11.5, 14, 1, 8)),
    "pastillas": U(rotate(C(6, 8, 4).union(C(15, 8, 4)).union(R(6, 4, 9, 8)), 35, origin=(10.5, 8)) - rotate(R(10, 3, 1, 10), 35, origin=(10.5, 8)), C(17, 18, 4)) - L(.9, 14, 18, 20, 18),
    "paquete": P(2, 7, 12, 3, 22, 7, 22, 18, 12, 22, 2, 18) - L(.9, 2, 7, 12, 11, 22, 7) - L(.9, 12, 11, 12, 22) - L(1.4, 7, 5, 17, 9),
    "joya": P(6, 4, 18, 4, 22, 9.5, 12, 21, 2, 9.5) - L(.9, 2, 9.5, 22, 9.5) - L(.9, 8.5, 9.5, 12, 21) - L(.9, 15.5, 9.5, 12, 21),
    "pieza": (C(12, 12, 7).union(U(*[T(R(10, 2, 4, 5), a) for a in range(0, 360, 45)]))) - C(12, 12, 3.2),
    "ropa": P(8, 3, 10, 5, 14, 5, 16, 3, 22, 7, 20, 11.5, 17.5, 10.5, 17.5, 21, 6.5, 21, 6.5, 10.5, 4, 11.5, 2, 7) - R(11.6, 8, .8, 13),
    # Lugares
    "casa": U(P(12, 2, 22, 11, 2, 11), R(4, 12, 16, 9)) - R(10, 14.5, 4, 6.5) - R(16, 3, 0, 0),
    "torre": U(R(5, 3, 14, 18)) - U(*[R(x, y, 2, 2.2) for x in (7.5, 11, 14.5) for y in (5.5, 9.3, 13.1)]) - R(10.5, 17, 3, 4),
    "caja": U(R(3, 3, 18, 16), R(5, 20, 3, 2), R(16, 20, 3, 2)) - (C(12, 11, 5) - C(12, 11, 3.8)) - R(11.5, 6.5, 1, 2) - C(12, 11, 1.1),
    "almacen": P(2, 8, 12, 3, 22, 8, 22, 21, 2, 21) - R(5, 11, 14, 1) - R(5, 14, 14, 1) - R(5, 17, 14, 1),
    "esquina": U(R(11, 9, 2, 13), P(2, 2, 19, 2, 22, 4.5, 19, 7, 2, 7)) - R(5, 4, 11, 1),
    "trampa": U(R(5, 2, 14, 20)) - R(5, 8, 5, 1) - R(14, 8, 5, 1) - C(15.5, 13, 1.2) - L(1, 10, 2, 12, 7, 10, 12, 12.5, 17, 11, 22),
    "tienda": U(P(3, 3, 21, 3, 23, 9, 1, 9), R(3, 10, 18, 11)) - R(13, 12, 5, 9) - R(5, 12, 6, 5) - R(7, 3, .9, 6) - R(11.5, 3, .9, 6) - R(16, 3, .9, 6),
    # Menú
    "jugar": P(5, 3, 20, 12, 5, 21) - R(5, 11.5, 5, 1),
    "ajustes": U(R(3, 5, 18, 2), R(3, 11, 18, 2), R(3, 17, 18, 2), R(6, 3, 4, 6), R(14, 9, 4, 6), R(8, 15, 4, 6)),
    "pantalla": R(2, 4, 20, 13).union(R(7, 19, 10, 2)) - R(4, 6, 8, 1.2) - R(4, 8.5, 4, 1.2),
    "sonido": U(P(2, 9, 6, 9, 12, 4, 12, 20, 6, 15, 2, 15), (C(12, 12, 6) - C(12, 12, 4.4)).intersection(R(13.5, 0, 12, 24)), (C(12, 12, 10) - C(12, 12, 8.3)).intersection(R(14.5, 4.5, 12, 15))),
    "mando": P(5, 6, 19, 6, 22, 11, 22.5, 18, 19, 19, 15.5, 15, 8.5, 15, 5, 19, 1.5, 18, 2, 11) - U(R(6, 9.8, 4, 1.2), R(7.4, 8.4, 1.2, 4)) - C(15.5, 11.6, 1) - C(17.8, 9.2, 1),
    "salir": U(R(3, 2, 11, 20) - R(10, 11, 2, 2), P(15.5, 10.6, 18, 10.6, 18, 7.5, 23, 12, 18, 16.5, 18, 13.4, 15.5, 13.4)),
    "mochila": U(R(5, 7, 14, 14), (R(8, 2.5, 8, 6) - R(9.6, 4.1, 4.8, 3)), R(2, 12, 2, 8), R(20, 12, 2, 8)) - R(5, 11, 14, 1) - R(11, 10, 2, 4),
    "mapa": P(2, 5, 8, 3, 16, 5, 22, 3, 22, 19, 16, 21, 8, 19, 2, 21) - R(7.6, 3, .8, 17) - R(15.6, 4, .8, 17),
    "candado": U(R(4, 10, 16, 12), (R(7, 2, 10, 9) - R(9.2, 4.2, 5.6, 7))) - C(12, 15, 1.6) - R(11.4, 15, 1.2, 4),
    "fama": P(12, 2, 14.6, 9, 22, 9.4, 16.2, 14, 18.2, 21.5, 12, 17.2, 5.8, 21.5, 7.8, 14, 2, 9.4, 9.4, 9) - R(11.6, 2, .8, 6),
}


def polys(g): return [p for p in (g.geoms if hasattr(g, "geoms") else [g]) if p.geom_type == "Polygon" and not p.is_empty]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    paths = {}
    for name, g in ICONS.items():
        img = Image.new("L", (SIZE * SS, SIZE * SS), 0)
        d, k, path = ImageDraw.Draw(img), SIZE * SS / 24, ""
        for p in polys(g):
            for ring, fill in [(p.exterior, 255)] + [(r, 0) for r in p.interiors]:
                d.polygon([(x * k, y * k) for x, y in ring.coords], fill=fill)
                path += "M" + "L".join(f"{round(x, 2):g} {round(y, 2):g}" for x, y in list(ring.coords)[:-1]) + "Z"
        a = img.resize((SIZE, SIZE), Image.LANCZOS)
        out = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
        out.putalpha(a)
        out.save(OUT / f"{name}.png")
        paths[name] = path
    (Path(__file__).parent / "iconos.json").write_text(json.dumps(paths, indent=0), encoding="utf-8")
    cols = 10
    sheet = Image.new("RGB", (cols * 112, -(-len(ICONS) // cols) * 130), (17, 20, 22))
    d = ImageDraw.Draw(sheet)
    for i, name in enumerate(ICONS):
        im = Image.open(OUT / f"{name}.png").resize((88, 88))
        x, y = i % cols * 112 + 12, i // cols * 130 + 10
        sheet.paste(Image.new("RGB", im.size, (230, 226, 214)), (x, y), im)
        d.text((x, y + 96), name, fill=(255, 154, 46))
    sheet.save(Path(__file__).parent / "hoja.png")
    print(len(ICONS), "iconos")


if __name__ == "__main__":
    main()

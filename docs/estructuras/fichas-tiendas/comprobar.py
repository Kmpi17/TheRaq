"""
Comprueba las fichas de tienda y escribe sus tablas y planos:  python docs/estructuras/fichas-tiendas/comprobar.py

Fuente: fichas.json (qué tiene cada local) y distribuciones.py (dónde va cada mueble).
Sale: un .md por tipo y planos/<tipo>.png. No los edites a mano: se sobrescriben. Si algo falla, no escribe nada.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

AQUI = Path(__file__).parent
sys.path.insert(0, str(AQUI))
sys.dont_write_bytecode = True
from distribuciones import DISTRIBUCIONES, FONDO, PASO, PUERTA  # noqa: E402

CELDA = 0.02         # rejilla de comprobación, m
MUROS = 0.44         # lo que quitan los dos muros al ancho
JAMBA = 0.48         # de la pared al hueco de la puerta
TOTAL = {"licores": 4, "pollo": 3, "alitas": 4, "pizza": 3, "empenos": 2, "dolar": 2, "belleza": 4,
         "barberia": 4, "gasolinera": 1, "bar": 1, "ropa": 1}
# Clientes a la vez como máximo (#72); la barbería y el bar se quedan como están.
CLIENTES = {"licores": 3, "pollo": 3, "alitas": 3, "pizza": 4, "empenos": 1, "dolar": 2, "belleza": 2, "gasolinera": 2, "ropa": 3}
TITULO = {"licores": "Tiendas de licores", "pollo": "Pollo frito", "alitas": "Alitas", "pizza": "Pizzerías", "empenos": "Casas de empeños",
          "dolar": "Todo a un dólar", "belleza": "Tiendas de belleza", "barberia": "Barberías", "gasolinera": "Tienda de la gasolinera",
          "bar": "Bar LOUNGE", "ropa": "Ropa, CITY FASHIONS"}
# Colores de docs/npcs/facciones.md (raíz de la palabra, para aceptar género y número).
COLOR_BANDA = {"Ash Block": "gris", "Dunmore": "mostaza", "Holloway": "morad", "Merrin Court": "naranja tostado", "Crestline": "negr"}


def celdas(v):
    return int(round(v / CELDA))


def metros(v):
    return f"{v:.2f}".rstrip("0").rstrip(".").replace(".", ",")


def donde_cabe(libre, lado):
    """Esquinas (x, z mínimos) donde cabe un cuadrado libre de lado x lado."""
    s = np.pad(libre.astype(np.int32).cumsum(0).cumsum(1), ((1, 0), (1, 0)))
    return (s[lado:, lado:] - s[:-lado, lado:] - s[lado:, :-lado] + s[:-lado, :-lado]) == lado * lado


def cubierto(esquinas, lado, forma):
    """Celdas que tapa algún cuadrado puesto en esas esquinas."""
    marca = np.zeros((forma[0] + 1, forma[1] + 1), np.int32)
    i, j = np.nonzero(esquinas)
    np.add.at(marca, (i, j), 1)
    np.add.at(marca, (i + lado, j), -1)
    np.add.at(marca, (i, j + lado), -1)
    np.add.at(marca, (i + lado, j + lado), 1)
    return marca.cumsum(0).cumsum(1)[:-1, :-1] > 0


def alcanzable(cabe, inicio):
    """Posiciones a las que llega el cuadrado de paso moviéndose desde la puerta."""
    visto = np.zeros_like(cabe)
    if not cabe[inicio]:
        return visto
    pila = [inicio]
    visto[inicio] = True
    while pila:
        a, b = pila.pop()
        for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
            if 0 <= q[0] < cabe.shape[0] and 0 <= q[1] < cabe.shape[1] and cabe[q] and not visto[q]:
                visto[q] = True
                pila.append(q)
    return visto


def comprobar_sala(tipo, s):
    """Fallos de una sala: que quepa, 1,8 m libres en todas partes y puntos alcanzables y suficientes."""
    W = s.W
    fallos = [f"{m[0]} no cabe" for m in s.muebles if m[1] < -1e-6 or m[2] < -1e-6 or m[3] > W + 1e-6 or m[4] > FONDO + 1e-6 or m[3] <= m[1] or m[4] <= m[2]]
    if fallos or not s.comprobar:
        return fallos
    for a, p in enumerate(s.muebles):
        for q in s.muebles[:a]:
            if min(p[3], q[3]) - max(p[1], q[1]) > CELDA and min(p[4], q[4]) - max(p[2], q[2]) > CELDA:
                fallos.append(f"{p[0]} pisa {q[0]}")

    libre = np.ones((celdas(W), celdas(FONDO)), bool)
    for x0, z0, x1, z1 in [m[1:5] for m in s.muebles] + s.servicio:
        libre[celdas(x0):celdas(x1), celdas(z0):celdas(z1)] = False
    lado = celdas(PASO)
    cabe = donde_cabe(libre, lado)
    estrecho = libre & ~cubierto(cabe, lado, libre.shape)
    if estrecho.any():
        i, j = np.nonzero(estrecho)
        fallos.append(f"hueco de menos de 1,8 m: x {i.min() * CELDA:.2f}…{(i.max() + 1) * CELDA:.2f}, z {j.min() * CELDA:.2f}…{(j.max() + 1) * CELDA:.2f}")
    inicio = (min(celdas(W - JAMBA - PUERTA / 2 - PASO / 2), cabe.shape[0] - 1), 0)
    if (libre & ~estrecho & ~cubierto(alcanzable(cabe, inicio), lado, libre.shape)).any():
        fallos.append("hay una parte a la que no se llega desde la puerta")

    holgura = celdas(0.3)
    for nombre, (x, z) in s.puntos.items():
        if nombre in ("dependiente", "caja") or nombre.startswith("asiento"):
            continue
        i, j = celdas(x), celdas(z)
        trozo = libre[max(i - holgura, 0):i + holgura, max(j - holgura, 0):j + holgura]
        if trozo.shape != (2 * holgura, 2 * holgura) or not trozo.all():
            fallos.append(f"el punto {nombre} está pegado a un mueble o una pared")
    dx, dz = s.puntos["dependiente"]
    if not any(x0 <= dx <= x1 and z0 <= dz <= z1 for x0, z0, x1, z1 in s.servicio):
        fallos.append("el dependiente no está en su zona")
    if any(min(x1 - x0, z1 - z0) < 0.9 - 1e-6 for x0, z0, x1, z1 in s.servicio):
        fallos.append("zona del dependiente de menos de 0,9 m")
    (ax, az), (bx, bz) = s.puntos["pagar"], s.puntos["jugador"]
    if (ax - bx) ** 2 + (az - bz) ** 2 < 1:
        fallos.append("el sitio del jugador y el de pagar están a menos de 1 m")

    k = CLIENTES[tipo]
    pide = {"cola": k - 1}
    if tipo in ("pollo", "alitas"):
        pide["espera"] = k - 1
    elif tipo == "pizza":
        pide["asiento"] = k
    else:
        pide["mirar"] = k
    for que, minimo in pide.items():
        if sum(p.startswith(que) for p in s.puntos) < minimo:
            fallos.append(f"faltan puntos de {que} para {k} clientes")
    return fallos


def sala(f):
    return DISTRIBUCIONES[f["tipo"]][f["dist"]](round(f["ancho"] - MUROS, 2))


def comprobar(fichas):
    fallos = [f"{t}: tiene que haber {k} fichas" for t, k in TOTAL.items() if sum(f["tipo"] == t for f in fichas) != k]
    for clave in ("id", "objeto", "sitio"):
        if len({f[clave] for f in fichas}) != len(fichas):
            fallos.append(f"hay dos fichas con el mismo {clave}")
    for f in fichas:
        otros = [g for g in fichas if g["tipo"] == f["tipo"] and g is not f]
        for clave in ("pared", "suelo", "mostrador"):
            if any(g[clave][1:] == f[clave][1:] for g in otros):
                fallos.append(f"{f['id']}: mismo color de {clave} que otro local de su tipo")
        if f["puerta"] not in ("izq", "der"):
            fallos.append(f"{f['id']}: puerta sin lado")
        for banda in (f["banda"] or "").split(" / "):
            if banda and COLOR_BANDA[banda] not in f["barrio"].lower():
                fallos.append(f"{f['id']}: el detalle no lleva el color de {banda}")
        if not f["banda"] and not f["barrio"].startswith("Sin banda"):
            fallos.append(f"{f['id']}: sin banda, pero el detalle no lo dice")
        fallos += [f"{f['id']} ({f['dist']}): {x}" for x in comprobar_sala(f["tipo"], sala(f))]
    return fallos


# ---------- Planos y tablas ----------

ESCALA = 40          # píxeles por metro
MARGEN, CABECERA = 12, 46
CLASE = {"alto": "#8C7A66", "bajo": "#C2AE93", "mostrador": "#B98259", "blindado": "#7FACC6", "vitrina": "#A9CBD4"}


def fuente(t):
    try:
        return ImageFont.truetype("arial.ttf", t)
    except OSError:
        return ImageFont.load_default()


def plan(dist):
    return "distribución única" if dist == "unica" else f"distribución {dist}"


def dibujar(f):
    s = sala(f)
    izq = f["puerta"] == "izq"
    ancho, alto = int(s.W * ESCALA), int(FONDO * ESCALA)
    img = Image.new("RGB", (ancho + 2 * MARGEN, alto + 2 * MARGEN + CABECERA), "white")
    d = ImageDraw.Draw(img)
    d.text((MARGEN, 4), f"{f['id']} · {f['ancho']} m · {plan(f['dist'])}", fill="black", font=fuente(16))
    muestras = ((0, f["pared"][1], "pared"), (62, f["suelo"][1], None), (80, f["suelo"][2], "suelo"), (144, f["mostrador"][1], "mostrador"))
    for x, color, texto in muestras:
        d.rectangle((MARGEN + x, 26, MARGEN + x + 16, 42), fill=color, outline="black")
        if texto:
            d.text((MARGEN + x + 20, 27), texto, fill="black", font=fuente(12))

    def px(x, z):
        return MARGEN + (s.W - x if izq else x) * ESCALA, MARGEN + CABECERA + (FONDO - z) * ESCALA

    def caja(x0, z0, x1, z1):
        (a, b), (c, e) = px(x0, z1), px(x1, z0)
        return min(a, c), b, max(a, c), e

    d.rectangle(caja(0, 0, s.W, FONDO), fill="#F3F0E8", outline="black", width=2)
    for z in s.servicio:
        d.rectangle(caja(*z), fill="#DDE3D3")
    letra = fuente(12)
    for nombre, x0, z0, x1, z1, clase in s.muebles:
        q = caja(x0, z0, x1, z1)
        d.rectangle(q, fill=CLASE[clase], outline="black")
        largo = d.textlength(nombre, font=letra)
        if q[2] - q[0] >= largo + 4:
            d.text(((q[0] + q[2] - largo) / 2, (q[1] + q[3]) / 2 - 7), nombre, fill="black", font=letra)
        elif q[3] - q[1] >= largo + 4:
            t = Image.new("RGBA", (int(largo) + 2, 15), (0, 0, 0, 0))
            ImageDraw.Draw(t).text((0, 0), nombre, fill="black", font=letra)
            t = t.rotate(90, expand=True)
            img.paste(t, (int((q[0] + q[2]) / 2 - 7), int((q[1] + q[3] - largo) / 2)), t)
    puerta = caja(s.W - JAMBA - PUERTA, 0, s.W - JAMBA, 0)
    d.rectangle((puerta[0], puerta[1] - 3, puerta[2], puerta[1] + 6), fill="#D23A2E")
    for nombre, (x, z) in s.puntos.items():
        if nombre == "caja":
            continue
        cx, cy = px(x, z)
        d.ellipse((cx - 5, cy - 5, cx + 5, cy + 5), fill={"dependiente": "#1E6B34", "jugador": "#E07A1F"}.get(nombre, "#2F57C2"), outline="white")
    return img


def hoja_de_planos(grupo, destino):
    planos = [dibujar(f) for f in grupo]
    columnas = 1 if len(planos) == 1 else 2
    w, h = max(p.width for p in planos), planos[0].height
    hoja = Image.new("RGB", (w * columnas, h * ((len(planos) + columnas - 1) // columnas)), "white")
    for k, p in enumerate(planos):
        hoja.paste(p, (w * (k % columnas), h * (k // columnas)))
    hoja.save(destino)


def tabla(tipo, grupo):
    md = [f"# {TITULO[tipo]}", "", "<!-- Lo escribe comprobar.py desde fichas.json y distribuciones.py: no se edita a mano. -->", "",
          f"![Planos](planos/{tipo}.png)", "", "| Local | Ancho | Puerta | Distribución | Paredes | Suelo | Mostrador |", "|---|---|---|---|---|---|---|"]
    for f in grupo:
        md.append(f"| **{f['id']}**: {f['sitio']} | {f['ancho']} m | {f['puerta']} | {f['dist'].replace('unica', 'única')} | {f['pared'][0]} `{f['pared'][1]}` | "
                  f"{f['suelo'][0]} `{f['suelo'][1]}` `{f['suelo'][2]}` | {f['mostrador'][0]} `{f['mostrador'][1]}` |")
    md += ["", "| Local | Estado | Carteles | Objeto único | Detalle del barrio |", "|---|---|---|---|---|"]
    for f in grupo:
        banda = f" ({f['banda']})" if f["banda"] else ""
        md.append(f"| **{f['id']}** | {f['estado']} | {' · '.join(f['carteles'])} | {f['objeto']} | {f['barrio']}{banda} |")
    for dist, funcion in DISTRIBUCIONES[tipo].items():
        usan = [f for f in grupo if f["dist"] == dist]
        f = min(usan, key=lambda g: g["ancho"])
        s = sala(f)
        md += ["", f"## D{plan(dist)[1:]}", "", funcion.__doc__.strip(), "",
               f"La usan: {', '.join(g['id'] for g in usan)}. Medidas en el más estrecho ({f['ancho']} m; {metros(s.W)} × 7,06 m por dentro). "
               "x, desde la pared lejos de la puerta; z, desde el frente.", "", "| Mueble | x | z | Ancho × fondo |", "|---|---|---|---|"]
        for nombre, x0, z0, x1, z1, _ in s.muebles:
            md.append(f"| {nombre} | {metros(x0)}…{metros(x1)} | {metros(z0)}…{metros(z1)} | {metros(x1 - x0)} × {metros(z1 - z0)} |")
        if not s.comprobar:
            md += ["", "Es la sala de hoy y no se mueve (#62), así que no pasa por la comprobación de 1,8 m. Medidas aproximadas, del generador."]
    return "\n".join(md) + "\n"


if __name__ == "__main__":
    fichas = json.loads((AQUI / "fichas.json").read_text(encoding="utf-8"))["fichas"]
    fallos = comprobar(fichas)
    if fallos:
        print("\n".join(fallos))
        sys.exit(1)
    (AQUI / "planos").mkdir(exist_ok=True)
    for tipo in TOTAL:
        grupo = [f for f in fichas if f["tipo"] == tipo]
        hoja_de_planos(grupo, AQUI / "planos" / f"{tipo}.png")
        (AQUI / f"{tipo}.md").write_text(tabla(tipo, grupo), encoding="utf-8", newline="\n")
    print(f"{len(fichas)} fichas correctas; tablas y planos escritos.")

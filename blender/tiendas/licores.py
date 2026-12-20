"""
Muebles de las tiendas de licores y lo propio de cada local (issue #82; el carácter, en #58). Lo usa tiendas.py.
Los dibujos están en licores_dibujos.py. Las medidas, en el espacio de la sala (ver salas.py).
"""
import math

from licores_dibujos import Surtido, balda, cuarto, mitad, parte
from salas import ALTO

TAPA = 1.04                     # altura del mostrador de la jaula
_surtidos = {}


def surtido(t):
    """Los materiales de la familia, una vez por sala."""
    if _surtidos.get("sala") is not t:
        _surtidos.update(sala=t, m=Surtido())
    return _surtidos["m"]


# ---------------------------------------------------------------- piezas

class Frente:
    """
    Trabaja sobre el frente de un mueble sin pensar en ejes: s a lo largo de él, d lo que sale desde su espalda hacia quien
    lo mira. mira: «calle», «fondo» o «puerta».
    """
    ESPALDA = {"calle": "fondo", "fondo": "calle", "puerta": "lejos"}

    def __init__(self, t, mira, espalda):
        self.t, self.mira, self.e = t, mira, espalda

    def _sitio(self, s, d):
        hondo = (self.e - d[1], self.e - d[0]) if self.mira == "calle" else (self.e + d[0], self.e + d[1])
        return (hondo, s) if self.mira == "puerta" else (s, hondo)

    def caja(self, nombre, s, y, d, mat, trozo=None, frente=None, encima=None, sin=("abajo",)):
        """Caja sin la cara de atrás. frente y encima: su dibujo, si no es el de los costados."""
        x, z = self._sitio(s, d)
        trozos = {"resto": trozo, self.mira: frente or trozo, "arriba": encima or trozo}
        return self.t.caja(nombre, x, y, z, mat, trozo=trozos, sin=(self.ESPALDA[self.mira], *sin))

    def plano(self, nombre, s, y, d, mat, trozo):
        x, z = self._sitio(s, (d, d))
        if self.mira == "puerta":
            return self.t.plano(nombre, x[0], y, z, self.mira, mat, trozo=trozo)
        return self.t.plano(nombre, x, y, z[0], self.mira, mat, trozo=trozo)


def estantes(f, m, nombre, s0, s1, alturas, d, elegir, alto=0.27):
    """
    Baldas de s0 a s1 con su género, en tramos de 1,2 m o menos. alturas: la de cada balda; d: (espalda, canto);
    elegir(tramo, balda) -> tira del atlas, o None si está vacía.
    """
    n = math.ceil((s1 - s0) / 1.2 - 1e-6)
    largo = (s1 - s0) / n
    for j, y in enumerate(alturas):
        f.caja(nombre + "Tabla", (s0, s1), (y - 0.03, y), d, m.mueble, m.g["beis"], frente=cuarto(m.g["varios"], 3), sin=())
        for i in range(n):
            tira = elegir(i, j)
            if tira is None:
                continue
            u0, v0, u1, v1 = tira
            f.caja(nombre + "Genero", (s0 + i * largo + 0.01, s0 + (i + 1) * largo - 0.01), (y, y + alto), (d[0], d[1] - float(f.t.rng.uniform(0.02, 0.07))),
                   m.mueble, m.g["negro"], frente=tira, encima=(u0, v0 + (v1 - v0) * 0.25, u1, v0 + (v1 - v0) * 0.5))


def de_un_color(ob, sitio):
    """Deja toda la malla en un solo punto del atlas."""
    for x in ob.data.uv_layers.active.data:
        x.uv = ((sitio[0] + sitio[2]) / 2, (sitio[1] + sitio[3]) / 2)
    return ob


def botella(t, m, x, z, y, vidrio, etiqueta):
    """Botella suelta de seis lados con su etiqueta."""
    alto, r = float(t.rng.uniform(0.26, 0.32)), float(t.rng.uniform(0.034, 0.042))
    de_un_color(t.torno("Botella", x, z, [(y, r), (y + alto * 0.58, r), (y + alto * 0.72, r * 0.38), (y + alto, r * 0.36)], m.mueble, lados=6), vidrio)
    de_un_color(t.torno("BotellaEtiqueta", x, z, [(y + alto * 0.14, r * 1.05), (y + alto * 0.46, r * 1.05)], m.mueble, lados=6), etiqueta)


def trazo(t, nombre, puntos, grueso, mat, sitio, z):
    """Pintada en la pared del frente: una cinta que sigue los puntos (x, y), a ras de pared y mirando a la sala."""
    caras = []
    for (ax, ay), (bx, by) in zip(puntos, puntos[1:]):
        ax, bx = t.X(ax), t.X(bx)
        largo = math.hypot(bx - ax, by - ay)
        dx, dy = (bx - ax) / largo * grueso / 2, (by - ay) / largo * grueso / 2
        caras.append(([(ax - dx + dy, z, ay - dy - dx), (ax - dx - dy, z, ay - dy + dx), (bx + dx - dy, z, by + dy + dx), (bx + dx + dy, z, by + dy - dx)],
                      [(0, 0)] * 4))
    return de_un_color(t._objeto(nombre, caras, mat, "detalle"), sitio)


# ---------------------------------------------------------------- muebles de distribuciones.py

def neveras(t, mats, ficha, r, clase):
    """Neveras de cerveza y refrescos contra la pared lejos de la puerta: marco negro, luz dentro y puertas de cristal."""
    x0, z0, x1, z1 = r
    if x1 - x0 > z1 - z0:
        raise SystemExit(f"{t.id}: las neveras al fondo (distribución B) están por modelar")
    m, f, d = surtido(t), Frente(t, "puerta", x0), x1 - x0
    n = round((z1 - z0) / 0.78)
    paso, negro = (z1 - z0) / n, m.g["negro"]
    f.caja("NeveraZocalo", (z0, z1), (0, 0.14), (0, d - 0.03), m.mueble, negro)
    f.caja("NeveraCabecera", (z0, z1), (2.0, 2.4), (0, d), m.mueble, negro, sin=())
    for i in range(0, n, 2):
        s = z0 + (i + 1) * paso
        f.plano("NeveraRotulo", (s - 0.36, s + 0.36), (2.02, 2.38), d + 0.004, m.cartel, mitad(m.c["rotulos1"], True))
    for i in range(n + 1):
        s = min(max(z0 + i * paso, z0 + 0.035), z1 - 0.035)
        f.caja("NeveraMontante", (s - 0.035, s + 0.035), (0.14, 2.0), (0, d), m.mueble, negro, sin=("abajo", "arriba"))
    for i in range(n):
        a, b = z0 + i * paso + 0.035, z0 + (i + 1) * paso - 0.035
        f.plano("NeveraFondo", (a, b), (0.14, 2.0), 0.3, m.luz, m.l["frio"])
        for j, y in enumerate((0.16, 0.53, 0.9, 1.27, 1.64)):
            f.caja("NeveraTabla", (a, b), (y - 0.02, y), (0.3, d - 0.1), m.mueble, m.g["aluminio"], frente=cuarto(m.g["varios"], 3), sin=())
            if t.rng.random() < 0.08:
                continue
            sitio = m.l["nevera1" if (i + j) % 3 else "nevera2"]
            f.caja("NeveraGenero", (a + 0.01, b - 0.01), (y, y + 0.28), (0.3, d - 0.12 - float(t.rng.uniform(0, 0.06))), m.luz, m.l["frio"],
                   frente=balda(sitio, i * 2 + j, 0.6))
        f.plano("NeveraCristal", (a, b), (0.14, 2.0), d - 0.015, m.cristal, (0, 0, 1, 1))
        tirador = b - 0.07 if i % 2 == 0 else a + 0.07
        f.caja("NeveraTirador", (tirador - 0.012, tirador + 0.012), (0.85, 1.35), (d - 0.014, d + 0.03), m.mueble, m.g["aluminio"], sin=())
    s = z0 + 0.15                       # cajas de cerveza encima
    while s + 0.5 < z1:
        if t.rng.random() < 0.75:
            f.caja("CajaCerveza", (s, s + 0.44), (2.4, 2.4 + float(t.rng.choice([0.27, 0.54]))), (0.1, 0.55), m.mueble, m.g["carton"])
        s += 0.52
    t.colision("Neveras", (x0, x1), (0, 2.4), (z0, z1))


def gondola(t, mats, ficha, r, clase):
    """Estantería baja de dos caras, con cabeceras; se salta por encima y cubre."""
    x0, z0, x1, z1 = r
    if x1 - x0 < z1 - z0:
        raise SystemExit(f"{t.id}: las góndolas a lo hondo (distribución B) están por modelar")
    m, medio, d, beis = surtido(t), (z0 + z1) / 2, (z1 - z0) / 2, surtido(t).g["beis"]
    t.caja("GondolaZocalo", (x0 + 0.03, x1 - 0.03), (0, 0.15), (z0 + 0.03, z1 - 0.03), m.mueble, trozo=m.g["negro"], sin=("abajo", "arriba", "lejos", "puerta"))
    t.caja("GondolaPanel", (x0 + 0.03, x1 - 0.03), (0.15, 1.38), (medio - 0.02, medio + 0.02), m.mueble, trozo=beis, sin=("abajo", "lejos", "puerta"))
    for x in ((x0, x0 + 0.03), (x1 - 0.03, x1)):
        t.caja("GondolaCabecera", x, (0, 1.38), (z0 + 0.04, z1 - 0.04), m.mueble, trozo=beis, sin=("abajo",))
    familias = ("bolsas", "cajas", "latas", "refresco", "bolsas", "chuches")
    for mira, salto in (("calle", 0), ("fondo", 3)):
        f = Frente(t, mira, medio)

        def abajo(i, j):
            return None if t.rng.random() < 0.06 else balda(m.g[familias[(i + salto) % 6]], j + i)

        def arriba(i, j):
            return balda(m.g[familias[(i + salto + 2) % 6]], i + 1)
        estantes(f, m, "Gondola", x0 + 0.03, x1 - 0.03, (0.18, 0.52, 0.86), (0.02, d), abajo, alto=0.28)
        estantes(f, m, "Gondola", x0 + 0.03, x1 - 0.03, (1.18,), (0.02, d - 0.14), arriba, alto=0.2)
        for i in range(int((x1 - x0) / 1.6)):
            s = x0 + 0.5 + i * 1.6 + float(t.rng.uniform(-0.2, 0.2))
            f.plano("GondolaPrecio", (s, s + 0.16), (0.74, 0.9), d + 0.004, m.cartel, cuarto(m.c["precios"], int(t.rng.integers(4))))
    for x, mira in ((x0 - 0.004, "lejos"), (x1 + 0.004, "puerta")):
        t.plano("GondolaColgado", x, (0.2, 1.3), (z0 + 0.1, z1 - 0.1), mira, m.mueble, trozo=m.g["colgado"])
    t.colision("Gondola", (x0, x1), (0, 1.38), (z0, z1), trepar=True)


def loteria(t, mats, ficha, r, clase):
    """Máquina de lotería de pie: pantalla arriba, rasca y gana y cajetín. Decorado."""
    x0, z0, x1, z1 = r
    m, f, d = surtido(t), Frente(t, "calle", z1), z1 - z0
    f.caja("LoteriaCuerpo", (x0, x1), (0, 1.5), (0, d), m.mueble, m.g["negro"])
    f.caja("LoteriaCabeza", (x0, x1), (1.5, 1.95), (0, d - 0.12), m.mueble, m.g["negro"])
    f.plano("LoteriaPantalla", (x0 + 0.05, x1 - 0.05), (1.54, 1.91), d - 0.116, m.luz, m.l["loteria"])
    for j in range(3):
        f.plano("LoteriaRascas", (x0 + 0.06, x1 - 0.06), (0.7 + j * 0.25, 0.92 + j * 0.25), d + 0.004, m.mueble, cuarto(m.g["varios"], 2))
    f.plano("LoteriaCajetin", (x0 + 0.12, x1 - 0.12), (0.22, 0.42), d + 0.004, m.mueble, m.g["aluminio"])
    t.plano("LoteriaRotulo", x0 - 0.004, (1.02, 1.3), (z0 + 0.03, z1 - 0.03), "lejos", m.cartel, trozo=mitad(m.c["rotulos2"], False))
    t.colision("Loteria", (x0, x1), (0, 1.95), (z0, z1))


def mostrador_blindado(t, mats, ficha, r, clase):
    """Mostrador de la jaula: madera con chapa, golosinas en el frente y cristal hasta el techo con montantes."""
    x0, z0, x1, z1 = r
    if x1 - x0 < t.W - 0.01:
        raise SystemExit(f"{t.id}: el mostrador en esquina (distribución B) está por modelar")
    m, f, d, lados = surtido(t), Frente(t, "calle", z1), z1 - z0, ("lejos", "puerta")
    t.caja("Mostrador", (x0, x1), (0, TAPA - 0.04), (z0, z1), mats["mostrador"], "fijo", sin=("abajo", "arriba", *lados))
    t.caja("Encimera", (x0, x1), (TAPA - 0.04, TAPA), (z0, z1), mats["mostrador"], "fijo", sin=("abajo", *lados))
    t.colision("Mostrador", (x0, x1), (0, TAPA), (z0, z1))
    n = round((x1 - x0) / 1.3)
    paso, caja = (x1 - x0) / n, x0 + (x1 - x0) * 0.6
    for i in range(n):
        a = x0 + i * paso
        f.plano("Chapa", (a, a + paso - 0.012), (0.02, 0.4), d + 0.004, m.mueble, m.g["chapa"])
        f.plano("Junta", (a + paso - 0.012, a + paso), (0.02, 1.0), d + 0.004, m.mueble, m.g["negro"])
    for i, s in enumerate((caja - 3.2, caja - 1.9, caja + 0.7, caja + 2.0)):
        f.caja("Golosinas", (s, s + 1.15), (0.46, 0.94), (d, d + 0.02), m.mueble, m.g["aluminio"], sin=())
        for j in range(2):
            f.plano("GolosinasFila", (s + 0.03, s + 1.12), (0.48 + j * 0.23, 0.69 + j * 0.23), d + 0.024, m.mueble, balda(m.g["chuches"], j + i))
    c0, c1 = z0 + 0.06, z0 + 0.1
    t.caja("Cristal", (x0, x1), (TAPA, ALTO), (c0, c1), m.cristal, sin=("abajo", "arriba", *lados), trozo=(0, 0, 1, 1))
    t.colision("Cristal", (x0, x1), (TAPA, ALTO), (c0, c1), cubre=False)
    for y in ((TAPA, TAPA + 0.05), (2.3, 2.36), (ALTO - 0.06, ALTO - 0.002)):
        t.caja("CristalTravesano", (x0, x1), y, (c0 - 0.02, c1 + 0.02), m.mueble, trozo=m.g["aluminio"], sin=lados)
    for i in range(n + 1):
        s = min(max(x0 + i * paso, x0 + 0.03), x1 - 0.03)
        t.caja("CristalMontante", (s - 0.025, s + 0.025), (TAPA, ALTO - 0.003), (c0 - 0.025, c1 + 0.025), m.mueble, trozo=m.g["aluminio"], sin=("abajo", "arriba"))
    # Cajón de acero por donde pasan el dinero y la compra.
    t.caja("Cajetin", (caja - 0.28, caja + 0.28), (TAPA, TAPA + 0.16), (z0 + 0.01, z1 - 0.2), m.mueble, trozo=m.g["aluminio"], sin=("abajo",))
    t.plano("CajetinHueco", (caja - 0.22, caja + 0.22), (TAPA + 0.02, TAPA + 0.13), z0 + 0.006, "calle", m.mueble, trozo=m.g["negro"])


def licor_y_tabaco(t, mats, ficha, r, clase):
    """Pared de licor detrás de la jaula, con el tabaco en el tramo del dependiente."""
    x0, z0, x1, z1 = r
    if x1 - x0 < t.W - 0.01:
        raise SystemExit(f"{t.id}: el licor de la jaula en esquina (distribución B) está por modelar")
    m, f, d = surtido(t), Frente(t, "calle", z1), z1 - z0
    c, alturas = t.W * 0.6, (0.45, 0.82, 1.19, 1.56, 1.93)
    t0, t1 = c - 1.2, c + 1.2
    t.caja("LicorArmario", (x0, x1), (0, 0.42), (z0, z1), mats["mostrador"], sin=("abajo", "arriba", "fondo", "lejos", "puerta"))
    f.plano("LicorFondo", (x0, x1), (0.42, 2.3), 0.01, m.mueble, m.g["negro"])

    def licor(i, j):
        return None if t.rng.random() < 0.05 else balda(m.g["licor1" if (i + j) % 2 else "licor2"], int(t.rng.integers(4)))
    for a, b in ((x0 + 0.03, t0 - 0.015), (t1 + 0.015, x1 - 0.03)):
        estantes(f, m, "Licor", a, b, alturas, (0.01, d), licor, alto=0.3)
    estantes(f, m, "Tabaco", t0 + 0.015, t1 - 0.015, (0.82, 1.14, 1.46, 1.78), (0.01, d - 0.1), lambda i, j: balda(m.g["tabaco"], i + j), alto=0.28)
    f.caja("LicorRemate", (x0, x1), (2.26, 2.3), (0, d), m.mueble, m.g["beis"], sin=("lejos", "puerta"))
    for s in (x0 + 0.015, t0, t1, x1 - 0.015):
        f.caja("LicorCostado", (s - 0.015, s + 0.015), (0.42, 2.26), (0, d), m.mueble, m.g["beis"], sin=("abajo", "arriba"))
    # Botellas sueltas en las baldas de arriba, delante de la tira pintada: dan bulto a lo que se ve desde la caja.
    for y in alturas[2:]:
        s = x0 + 0.3
        while s < x1 - 0.2:
            if not t0 - 0.1 < s < t1 + 0.1:
                vidrio = m.g["negro"] if t.rng.random() < 0.65 else cuarto(m.g["varios"], 1)
                botella(t, m, s, z0 + 0.045, y, vidrio, cuarto(m.g["varios"], 3) if t.rng.random() < 0.7 else m.c["mostaza"])
            s += float(t.rng.uniform(0.5, 1.5))
    for s, sitio in ((c - 5.2, mitad(m.c["rotulos1"], False)), (c, mitad(m.c["rotulos2"], True)), (c + 4.4, mitad(m.c["rotulos1"], False))):
        if x0 + 0.9 < s < x1 - 0.9:
            f.caja("RotuloPared", (s - 0.62, s + 0.62), (2.36, 2.96), (0, 0.05), m.mueble, m.g["negro"], sin=())
            f.plano("RotuloTexto", (s - 0.58, s + 0.58), (2.39, 2.93), 0.054, m.cartel, sitio)
    t.colision("LicorYTabaco", (x0, x1), (0, 2.3), (z0, z1))


MUEBLES = {"Neveras": neveras, "Góndola": gondola, "Lotería": loteria, "Mostrador blindado": mostrador_blindado, "Licor y tabaco": licor_y_tabaco}


# ---------------------------------------------------------------- detalles de la sala

def fluorescente(t, m, x, z, tubo):
    """Pantalla de 1,3 m pegada al techo con dos tubos."""
    t.caja("Pantalla", (x - 0.68, x + 0.68), (ALTO - 0.05, ALTO - 0.002), (z - 0.16, z + 0.16), m.mueble, trozo=cuarto(m.g["varios"], 3), sin=("arriba",))
    for dz in (-0.07, 0.07):
        t.caja("Tubo", (x - 0.62, x + 0.62), (ALTO - 0.09, ALTO - 0.05), (z + dz - 0.02, z + dz + 0.02), tubo, trozo=(0, 0, 1, 1), sin=("arriba",))


def camara(t, m, x, z, mira):
    """Cámara de vigilancia colgada del techo. mira: «calle» o «fondo»."""
    t.caja("CamaraSoporte", (x - 0.02, x + 0.02), (ALTO - 0.2, ALTO - 0.002), (z - 0.02, z + 0.02), m.mueble, trozo=m.g["negro"], sin=("arriba", "abajo"))
    t.caja("Camara", (x - 0.06, x + 0.06), (ALTO - 0.3, ALTO - 0.2), (z - 0.14, z + 0.14), m.mueble, trozo=cuarto(m.g["varios"], 3))
    t.plano("CamaraLente", (x - 0.045, x + 0.045), (ALTO - 0.29, ALTO - 0.21), z + (0.144 if mira == "fondo" else -0.144), mira, m.mueble, trozo=m.g["negro"])


def acuario(t, m, x, z):
    """Acuario turbio con un solo pez, sobre el mostrador de la jaula."""
    a, b, z0, z1, y, negro = x - 0.5, x + 0.5, z - 0.19, z + 0.19, TAPA, m.g["negro"]
    t.caja("AcuarioBase", (a - 0.02, b + 0.02), (y, y + 0.05), (z0 - 0.02, z1 + 0.02), m.mueble, trozo=negro, sin=("abajo",))
    t.caja("AcuarioGrava", (a + 0.02, b - 0.02), (y + 0.05, y + 0.12), (z0 + 0.02, z1 - 0.02), m.mueble, trozo=cuarto(m.g["varios"], 1), sin=("abajo",))
    t.caja("AcuarioAgua", (a, b), (y + 0.051, y + 0.55), (z0, z1), m.agua, trozo=(0, 0, 1, 1), sin=("abajo", "arriba"))
    t.plano("AcuarioFondo", (a + 0.01, b - 0.01), (y + 0.06, y + 0.54), z1 - 0.03, "calle", m.mueble,
            trozo=parte(m.g["varios"], 0.28, 0.02, 0.48, 0.48))
    t.caja("AcuarioTapa", (a - 0.02, b + 0.02), (y + 0.55, y + 0.63), (z0 - 0.02, z1 + 0.02), m.mueble, trozo=negro)
    t.plano("AcuarioLuz", (a + 0.08, b - 0.08), y + 0.545, (z - 0.05, z + 0.05), "abajo", m.tubo, trozo=(0, 0, 1, 1))
    for s in (a, b):
        t.caja("AcuarioCanto", (s - 0.01, s + 0.01), (y + 0.05, y + 0.55), (z0 - 0.01, z0 + 0.01), m.mueble, trozo=negro, sin=("abajo", "arriba"))
    px, py, pz, naranja = x + 0.12, y + 0.32, z0 + 0.06, parte(m.g["varios"], 0.02, 0.02, 0.22, 0.48)
    pez = de_un_color(t.torno("Pez", px, pz, [(py - 0.055, 0.004), (py, 0.032), (py + 0.055, 0.004)], m.mueble, lados=6), naranja)
    cx = t.X(px)
    for v in pez.data.vertices:                 # el huso, tumbado: largo en x, alto en y
        dx, dh = v.co.x - cx, v.co.z - py
        v.co.x, v.co.z = cx - dh * 2.0, py + dx * 1.5
    cola = de_un_color(t.caja("PezCola", (px - 0.16, px - 0.08), (py - 0.05, py + 0.05), (pz - 0.004, pz + 0.004), m.mueble, trozo=naranja), naranja)
    for v in cola.data.vertices:                # en abanico: estrecha donde se une al cuerpo
        if abs(v.co.x - cx) < 0.1:
            v.co.z = py + (v.co.z - py) * 0.2


def tras_el_cristal(t, m, c, atras):
    """Lo de la jaula: caja registradora, monitor de las cámaras, tele, radio y cajas apiladas al fondo. atras: canto interior del mostrador."""
    negro = m.g["negro"]
    t.caja("Registradora", (c + 0.5, c + 0.92), (TAPA, TAPA + 0.14), (atras - 0.42, atras - 0.04), m.mueble, trozo=negro, sin=("abajo",))
    t.caja("RegistradoraTeclas", (c + 0.53, c + 0.89), (TAPA + 0.14, TAPA + 0.36), (atras - 0.36, atras - 0.2), m.mueble,
           trozo={"fondo": m.g["caja"], "resto": negro}, sin=("abajo",))
    mx, mz = c - 1.75, atras - 0.3              # colgado del techo, con imagen por los dos lados
    t.caja("MonitorSoporte", (mx - 0.02, mx + 0.02), (2.2, ALTO - 0.002), (mz - 0.02, mz + 0.02), m.mueble, trozo=negro, sin=("arriba", "abajo"))
    t.caja("Monitor", (mx - 0.27, mx + 0.27), (1.8, 2.22), (mz - 0.13, mz + 0.13), m.mueble, trozo=negro)
    for z, mira in ((mz - 0.134, "calle"), (mz + 0.134, "fondo")):
        t.plano("MonitorImagen", (mx - 0.23, mx + 0.23), (1.84, 2.18), z, mira, m.luz, trozo=m.l["camaras"])
    tx, tz = c + 2.3, atras - 0.24
    t.caja("Tele", (tx - 0.24, tx + 0.24), (TAPA, TAPA + 0.4), (tz - 0.16, tz + 0.18), m.mueble, trozo=negro, sin=("abajo",))
    t.plano("TeleImagen", (tx - 0.2, tx + 0.2), (TAPA + 0.07, TAPA + 0.36), tz - 0.164, "calle", m.luz, trozo=m.l["tele"])
    rx = c + 3.2
    t.caja("Radio", (rx - 0.2, rx + 0.2), (TAPA, TAPA + 0.2), (tz - 0.07, tz + 0.07), m.mueble, trozo=m.g["aluminio"], sin=("abajo",))
    for dx in (-0.12, 0.12):
        t.plano("RadioAltavoz", (rx + dx - 0.06, rx + dx + 0.06), (TAPA + 0.04, TAPA + 0.16), tz - 0.074, "calle", m.mueble, trozo=negro)
    for x in ((0.05, 0.55), (0.6, 1.1)):
        alto = int(t.rng.integers(3, 5)) * 0.4
        t.caja("CajasJaula", x, (0, alto), (atras + 0.1, atras + 0.6), m.mueble, trozo=m.g["carton"], sin=("abajo",))
        t.colision("CajasJaula", x, (0, alto), (atras + 0.1, atras + 0.6))


# ---------------------------------------------------------------- lo propio de cada local

def franja(t, m):
    """licores_franja: gastada pero viva, con el acuario del pez solitario y la pintada mostaza tachada de gris."""
    W, c, z0 = t.W, t.W * 0.6, 4.66
    puerta, pegado = W - 1.18, z0 + 0.055       # pegado: por fuera del cristal

    for x in (2.6, 7.4, 12.2, W - 2.6):
        for z in (1.2, 3.6):
            fluorescente(t, m, x, z, m.tubo_malo if (x, z) == (W - 2.6, 1.2) else m.tubo)
    for x in (c - 6.2, c, c + 5.2):
        fluorescente(t, m, x, 6.0, m.tubo)
    t.lampara("Sala", W * 0.48, 2.1, 2.3, alcance=12.0, intensidad=2.1, sombra=True)
    t.lampara("TuboMalo", W - 2.6, 2.1, 1.6, alcance=6.5, intensidad=1.5, parpadea=m.tubo_malo)
    t.lampara("Neveras", 2.0, 2.1, 2.3, tinte="#DCEBFF", alcance=6.0, intensidad=1.2)
    t.lampara("Jaula", c, 2.1, 5.9, tinte="#FFF1D6", alcance=8.5, intensidad=1.5)

    tras_el_cristal(t, m, c, z0 + 0.7)
    camara(t, m, 1.1, 4.3, "calle")
    camara(t, m, W - 0.3, 0.4, "fondo")
    acuario(t, m, c - 3.4, z0 + 0.42)
    t.punto("objeto", c - 3.4, z0 + 0.42, altura=TAPA + 0.3)

    t.plano("CartelNoCredit", (c - 1.05, c - 0.6), (1.55, 2.0), pegado, "calle", m.cartel, trozo=m.c["no_credit"])
    t.plano("CartelEbt", (c + 0.62, c + 1.07), (1.55, 2.0), pegado, "calle", m.cartel, trozo=m.c["ebt"])
    t.plano("CartelNoLoitering", (W - 3.0, W - 2.4), (1.45, 2.05), 0.006, "fondo", m.cartel, trozo=m.c["no_loitering"])
    for i, x in enumerate((c - 2.5, c + 1.7, c + 4.1, c - 5.4, c + 5.5)):
        t.plano("CartelPrecio", (x, x + 0.24), (2.42, 2.66), pegado, "calle", m.cartel, trozo=cuarto(m.c["precios"], i % 4))

    # Pared del frente: género colgado, carteles de cerveza, anuncio, reloj y salida.
    for x in (5.2, 6.5, 9.4, 10.7):
        t.plano("PanelColgado", (x, x + 1.2), (0.75, 1.95), 0.006, "fondo", m.mueble, trozo=m.g["colgado"])
    for x in (4.1, 8.1, 12.4):
        t.plano("CartelCerveza", (x, x + 0.8), (1.1, 1.9), 0.006, "fondo", m.cartel, trozo=m.c["cerveza"])
    t.plano("Anuncio", (W - 4.0, W - 3.65), (1.3, 1.65), 0.006, "fondo", m.cartel, trozo=m.c["anuncio"])
    t.plano("Reloj", (W - 5.6, W - 5.2), (2.2, 2.6), 0.006, "fondo", m.cartel, trozo=m.c["reloj"])
    t.caja("Salida", (puerta - 0.2, puerta + 0.2), (2.42, 2.68), (0, 0.06), m.mueble, trozo=m.g["negro"], sin=("calle",))
    t.plano("SalidaTexto", (puerta - 0.18, puerta + 0.18), (2.43, 2.67), 0.064, "fondo", m.luz, trozo=m.l["salida"])
    t.plano("Felpudo", (puerta - 0.65, puerta + 0.65), 0.008, (0.1, 0.95), "arriba", m.mueble, trozo=m.g["negro"])

    # Garabato mostaza, sin letras ni símbolos, tachado con dos pasadas de rodillo gris.
    g = 1.35
    garabato = ((0, 1.15), (0.2, 1.75), (0.38, 1.2), (0.55, 1.8), (0.72, 1.3), (1.0, 1.35), (1.05, 1.7), (0.8, 1.72), (0.95, 1.1), (1.3, 1.05), (1.5, 1.75), (1.62, 1.3), (1.95, 1.6))
    trazo(t, "Pintada", [(g + x, y) for x, y in garabato], 0.055, m.cartel, m.c["mostaza"], 0.006)
    trazo(t, "PintadaTachon", [(g - 0.1, 1.5), (g + 1.7, 1.42)], 0.24, m.cartel, m.c["gris"], 0.009)
    trazo(t, "PintadaTachon", [(g + 0.25, 1.24), (g + 2.05, 1.3)], 0.2, m.cartel, m.c["gris"], 0.012)


LOCALES = {"licores_franja": franja}


def propio(t, mats, ficha):
    if t.id not in LOCALES:
        raise SystemExit(f"{t.id}: falta por modelar: lo propio del local")
    LOCALES[t.id](t, surtido(t))

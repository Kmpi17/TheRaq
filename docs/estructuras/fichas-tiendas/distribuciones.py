"""
Distribuciones de las salas de tienda (dos por tipo repetido, una por local único).

Cada función recibe W, el ancho interior (ancho del local - 0,44), y devuelve una Sala con rectángulos en metros.
Sistema: x = 0 en la pared LEJOS de la puerta, x = W en la de la puerta; z = 0 en la cara interior del frente,
z = 7,06 en el fondo. Se definen siempre con la puerta a la derecha (vista desde la calle); si la ficha dice
puerta «izq», la sala va en espejo (x -> W - x).
"""
from dataclasses import dataclass, field

FONDO = 7.06
PASO = 1.8              # hueco mínimo entre muebles
PUERTA = 1.4


@dataclass
class Sala:
    W: float
    muebles: list = field(default_factory=list)   # (nombre, x0, z0, x1, z1, clase)
    servicio: list = field(default_factory=list)  # zona del dependiente: (x0, z0, x1, z1)
    puntos: dict = field(default_factory=dict)    # nombre -> (x, z)
    comprobar: bool = True                        # False: distribución de hoy, que no se mueve (#62)

    def m(self, nombre, x0, z0, x1, z1, clase="alto"):
        self.muebles.append((nombre, x0, z0, x1, z1, clase))

    def p(self, **puntos):
        self.puntos.update(puntos)


def _gondolas(s, x, limite, z0, z1, ancho=0.9, nombre="Góndola"):
    """Góndolas a lo hondo, desde x y separadas 1,8 m, mientras quede 1,8 m hasta el límite."""
    while x + ancho + PASO <= limite + 1e-6:
        s.m(nombre, x, z0, x + ancho, z1, "bajo")
        x += ancho + PASO


def _caja_puerta(s, W, blindada, fondo=2.2):
    """Caja junto a la puerta, por dentro: la cara del cliente mira a la entrada y detrás queda el dependiente."""
    s.m("Mueble tras la caja", W - 6.1, 0, W - 5.7, fondo)
    s.servicio.append((W - 5.7, 0, W - 4.4, fondo))
    s.m("Caja", W - 4.4, 0, W - 3.7, fondo, "blindado" if blindada else "mostrador")
    s.p(dependiente=(W - 5.0, 1.1), caja=(W - 4.05, 1.1), pagar=(W - 3.2, 1.7), jugador=(W - 3.2, 0.6))


# ---------- Licores y gasolinera ----------

def licores_a(W):
    """Jaula a todo lo ancho del fondo; neveras en la pared lejana y góndolas paralelas a la calle."""
    s = Sala(W)
    s.m("Neveras", 0, 0, 0.76, 4.66)
    g0, g1 = 2.56, W - 2.4
    if g1 - g0 > 9:
        c = round((g0 + g1) / 2, 1)
        s.m("Góndola", g0, 1.84, c - 0.9, 2.76, "bajo")
        s.m("Góndola", c + 0.9, 1.84, g1, 2.76, "bajo")
    else:
        s.m("Góndola", g0, 1.84, g1, 2.76, "bajo")
    s.m("Lotería", W - 0.6, 4.06, W, 4.66)
    s.m("Mostrador blindado", 0, 4.66, W, 5.36, "blindado")
    s.servicio.append((0, 5.36, W, 6.66))
    s.m("Licor y tabaco", 0, 6.66, W, FONDO)
    c = W * 0.6
    s.p(dependiente=(c, 6.0), caja=(c, 5.0), jugador=(c - 1.2, 4.2), pagar=(c, 4.2), cola1=(c + 1.0, 4.2), cola2=(c + 2.0, 4.2),
        mirar1=(1.2, 1.5), mirar2=(1.2, 3.4), mirar3=(g0 + 1.2, 1.4))
    return s


def licores_b(W):
    """Jaula en la esquina del fondo del lado de la puerta; neveras al fondo y góndolas a lo hondo."""
    s = Sala(W)
    j = W - 4.2
    s.m("Estantería", 0, 0, 0.4, 6.3)
    s.m("Neveras", 0, 6.3, j, FONDO)
    _gondolas(s, 2.2, j, 1.8, 4.5)
    s.m("Mostrador blindado", j, 3.0, W, 3.7, "blindado")
    s.m("Mostrador blindado", j, 3.7, j + 0.7, FONDO, "blindado")
    s.servicio.append((j + 0.7, 3.7, W, 6.66))
    s.m("Licor y tabaco", j + 0.7, 6.66, W, FONDO)
    s.p(dependiente=(j + 2.1, 4.4), caja=(j + 2.1, 3.35), jugador=(j + 0.9, 2.5), pagar=(j + 2.1, 2.5), cola1=(j + 2.1, 1.5),
        cola2=(j + 1.1, 1.3), mirar1=(0.9, 2.5), mirar2=(1.6, 5.8), mirar3=(j - 1.0, 5.8))
    return s


def gasolinera(W):
    """Caja blindada junto a la puerta; neveras al fondo, café en la pared lejana y góndolas a lo hondo."""
    s = Sala(W)
    _caja_puerta(s, W, True)
    s.m("Café y perritos", 0, 0, 0.7, 6.3, "mostrador")
    s.m("Neveras", 0, 6.3, W, FONDO)
    _gondolas(s, 2.5, W - 6.1, 1.8, 4.5)
    s.m("Aceite y anticongelante", W - 5.5, 4.0, W - 2.4, 4.5, "bajo")
    s.p(cola1=(W - 2.2, 2.4), mirar1=(1.2, 3.0), mirar2=(W - 4.0, 5.8))
    return s


# ---------- Comida ----------

def pollo_a(W):
    """Pared de madera de lado a lado con la ventanilla blindada; la cocina, detrás."""
    s = Sala(W)
    s.m("Pared con ventanilla", 0, 4.2, W, 4.4, "blindado")
    s.servicio.append((0, 4.4, W, 6.26))
    s.m("Freidoras", 0, 6.26, W, FONDO, "mostrador")
    s.m("Repisa para comer de pie", 0, 0, 0.4, 3.4, "bajo")
    s.m("Refrescos", 0, 3.4, 0.8, 4.2)
    s.m("Banco de espera", W - 0.5, 2.2, W, 4.2, "bajo")
    c = W * 0.5
    s.p(dependiente=(c, 5.0), caja=(c, 4.3), pagar=(c, 3.7), jugador=(c - 1.2, 3.7), cola1=(c + 1.0, 3.5), cola2=(c + 1.9, 3.1),
        espera1=(1.0, 1.0), espera2=(1.0, 2.2))
    return s


def pollo_b(W):
    """Cocina en la pared lejos de la puerta, a todo el fondo; la ventanilla mira de lado."""
    s = Sala(W)
    s.m("Freidoras", 0, 0, 0.8, FONDO, "mostrador")
    s.servicio.append((0.8, 0, 3.0, FONDO))
    s.m("Pared con ventanilla", 3.0, 0, 3.2, FONDO, "blindado")
    s.m("Repisa para comer de pie", 3.2, 6.66, W, FONDO, "bajo")
    s.m("Banco de espera", W - 0.5, 2.2, W, 5.86, "bajo")
    s.m("Refrescos", W - 0.8, 5.86, W, 6.66)
    s.p(dependiente=(2.4, 3.4), caja=(3.1, 3.4), pagar=(3.7, 3.4), jugador=(3.7, 2.2), cola1=(4.7, 3.6), cola2=(5.6, 4.0),
        espera1=(5.0, 6.2), espera2=(6.4, 6.2))
    return s


def alitas_a(W):
    """Cristal recto de lado a lado al fondo; la cocina se ve detrás, entre los papeles."""
    s = Sala(W)
    s.m("Mostrador blindado", 0, 4.2, W, 4.9, "blindado")
    s.servicio.append((0, 4.9, W, 6.26))
    s.m("Cocina", 0, 6.26, W, FONDO, "mostrador")
    s.m("Nevera de bebidas", 0, 2.4, 0.8, 4.2)
    c = W * 0.55
    s.p(dependiente=(c, 5.5), caja=(c, 4.55), pagar=(c, 3.7), jugador=(c - 1.2, 3.7), cola1=(c + 1.0, 3.5), cola2=(c + 1.9, 3.1),
        espera1=(1.6, 1.2), espera2=(2.8, 1.0))
    return s


def alitas_b(W):
    """Cristal de lado a lado con un quiebro: la cocina avanza en la mitad lejos de la puerta."""
    s = Sala(W)
    q = round(W * 0.45, 1)
    s.m("Mostrador blindado", 0, 3.0, q, 3.7, "blindado")
    s.m("Mostrador blindado", q - 0.7, 3.7, q, 5.36, "blindado")
    s.m("Mostrador blindado", q, 4.66, W, 5.36, "blindado")
    s.servicio += [(0, 3.7, q - 0.7, 5.36), (0, 5.36, W, 6.26)]
    s.m("Cocina", 0, 6.26, W, FONDO, "mostrador")
    s.m("Nevera de bebidas", W - 0.8, 2.86, W, 4.66)
    c = q + 1.6
    s.p(dependiente=(c, 5.8), caja=(c, 5.0), pagar=(c, 4.2), jugador=(c + 1.2, 4.2), cola1=(c - 0.1, 3.2), cola2=(c - 0.3, 2.2),
        espera1=(1.4, 1.4), espera2=(2.8, 1.2))
    return s


def _mesa_banco(s, x, z0, z1):
    s.m("Banco", x, z0, x + 0.5, z1, "bajo")
    s.m("Mesa", x + 0.5, z0, x + 1.24, z1, "bajo")
    s.m("Banco", x + 1.24, z0, x + 1.74, z1, "bajo")


def pizza_a(W):
    """Mostrador abierto al fondo con la vitrina de porciones; tres mesas con bancos bajo el escaparate."""
    s = Sala(W)
    for i in range(3):
        _mesa_banco(s, 1.74 * i, 0, 1.2)
    s.m("Mostrador con vitrina", 0, 4.4, W, 5.1, "mostrador")
    s.servicio.append((0, 5.1, W, 6.26))
    s.m("Horno y cajas", 0, 6.26, W, FONDO)
    c = W * 0.6
    s.p(dependiente=(c, 5.7), caja=(c, 4.75), pagar=(c, 3.9), jugador=(c - 1.2, 3.9), cola1=(c + 1.0, 3.6), cola2=(c + 1.8, 3.0),
        cola3=(c + 2.2, 2.0), asiento1=(0.25, 0.7), asiento2=(1.49, 0.7), asiento3=(1.99, 0.7), asiento4=(3.73, 0.7))
    return s


def pizza_b(W):
    """Mostrador de lado en la pared lejos de la puerta; dos mesas con bancos al fondo."""
    s = Sala(W)
    s.m("Horno y cajas", 0, 0, 0.8, FONDO)
    s.servicio.append((0.8, 0, 2.1, FONDO))
    s.m("Mostrador con vitrina", 2.1, 0, 2.8, FONDO, "mostrador")
    x = W - 3.48
    for i in range(2):
        _mesa_banco(s, x + 1.74 * i, 5.86, FONDO)
    s.p(dependiente=(1.5, 3.0), caja=(2.45, 3.0), pagar=(3.3, 3.0), jugador=(3.3, 1.8), cola1=(4.3, 3.2), cola2=(5.2, 3.5),
        cola3=(6.0, 3.8), asiento1=(x + 0.25, 6.4), asiento2=(x + 1.49, 6.4), asiento3=(x + 1.99, 6.4), asiento4=(x + 3.23, 6.4))
    return s


# ---------- Empeños ----------

def empenos_a(W):
    """L corta: vitrinas en la pared de la puerta hasta la jaula, que cierra todo el fondo; trastos enfrente."""
    s = Sala(W)
    s.m("Estantería hasta el techo", 0, 0, 0.5, 4.2)
    s.m("Trastos en el suelo", 0.5, 0, 1.6, 4.2, "bajo")
    s.m("Vitrinas", W - 0.6, 2.0, W, 4.2, "vitrina")
    s.m("Jaula con ventanilla", 0, 4.2, W, 4.9, "blindado")
    s.servicio.append((0, 4.9, W, 6.6))
    s.m("Armas", 0, 6.6, W, FONDO)
    c = W * 0.5
    s.p(dependiente=(c, 5.5), caja=(c, 4.55), pagar=(c, 3.7), jugador=(c + 1.2, 3.7), mirar1=(W - 1.1, 2.8))
    return s


def empenos_b(W):
    """L larga: un pasillo junto a las vitrinas de la pared de la puerta y el fondo; jaula grande en la esquina lejana."""
    s = Sala(W)
    j = W - 3.2
    s.m("Muro de trastos", 0, 0, j - 0.6, 2.0)
    s.m("Jaula con ventanilla", 0, 3.8, j, 4.5, "blindado")
    s.m("Jaula con ventanilla", j - 0.7, 4.5, j, FONDO, "blindado")
    s.servicio.append((0, 4.5, j - 0.7, 6.6))
    s.m("Armas", 0, 6.6, j - 0.7, FONDO)
    s.m("Vitrinas", j, 6.46, W, FONDO, "vitrina")
    s.m("Vitrinas", W - 0.6, 2.0, W, 6.46, "vitrina")
    c = j - 1.4
    s.p(dependiente=(c, 5.1), caja=(c, 4.15), pagar=(c, 3.3), jugador=(c - 1.2, 3.3), mirar1=(W - 1.2, 5.4))
    return s


# ---------- Todo a un dólar y belleza ----------

def dolar_a(W):
    """Caja junto a la puerta; pasillos paralelos a la calle."""
    s = Sala(W)
    _caja_puerta(s, W, False)
    s.m("Estantería", 0, 0, 0.4, 6.66)
    s.m("Estantería del fondo", 0, 6.66, W, FONDO)
    s.m("Estante a la altura del pecho", 2.2, 1.8, W - 7.9, 2.42, "bajo")
    s.m("Estante a la altura del pecho", 2.2, 4.22, W - 1.9, 4.86, "bajo")
    s.p(cola1=(W - 2.2, 2.6), mirar1=(3.0, 3.3), mirar2=(6.0, 5.8))
    return s


def dolar_b(W):
    """Caja junto a la puerta; pasillos a lo hondo, perpendiculares a la calle."""
    s = Sala(W)
    _caja_puerta(s, W, False)
    s.m("Estantería", 0, 0, 0.4, 6.66)
    s.m("Estantería del fondo", 0, 6.66, W, FONDO)
    _gondolas(s, 2.2, W - 6.1, 1.8, 4.86, ancho=0.76, nombre="Estante a la altura del pecho")
    s.m("Cubos apilados", W - 6.1, 4.0, W - 1.9, 4.86, "bajo")
    s.p(cola1=(W - 2.2, 2.6), mirar1=(1.3, 3.0), mirar2=(W - 5.0, 5.8))
    return s


def belleza_a(W):
    """Caja al fondo con las gorras detrás; muro de pelo en la pared lejana y góndola de cremas en medio."""
    s = Sala(W)
    s.m("Muro de pelo y pelucas", 0, 0, 0.4, 4.66)
    s.m("Cremas", 2.2, 1.84, W - 2.4, 2.82, "bajo")
    s.m("Gafas (giratorio)", W - 0.5, 4.16, W, 4.66)
    s.m("Mostrador con cadenas", 0, 4.66, W, 5.36, "vitrina")
    s.servicio.append((0, 5.36, W, 6.66))
    s.m("Gorras y espejo", 0, 6.66, W, FONDO)
    c = W * 0.6
    s.p(dependiente=(c, 6.0), caja=(c, 5.0), pagar=(c, 4.2), jugador=(c + 1.2, 4.2), cola1=(c - 1.0, 4.0), mirar1=(0.9, 1.4), mirar2=(0.9, 3.2))
    return s


def belleza_b(W):
    """Caja de lado en la pared de la puerta; pelo al fondo, pelucas en la pared lejana y góndola a lo hondo."""
    s = Sala(W)
    j = W - 2.4
    s.m("Pelucas", 0, 0, 0.4, 6.66)
    s.m("Muro de pelo", 0, 6.66, j, FONDO)
    _gondolas(s, 2.2, j, 1.8, 4.86, nombre="Cremas")
    s.m("Mostrador con cadenas", j, 2.6, j + 0.7, 6.56, "vitrina")
    s.m("Gafas (giratorio)", j, 6.56, j + 0.7, FONDO)
    s.servicio.append((j + 0.7, 2.6, W - 0.4, FONDO))
    s.m("Gorras y espejo", W - 0.4, 2.6, W, FONDO)
    s.p(dependiente=(j + 1.3, 4.2), caja=(j + 0.35, 4.2), pagar=(j - 0.5, 4.2), jugador=(j - 0.5, 3.0), cola1=(j - 0.6, 5.3),
        mirar1=(0.9, 2.6), mirar2=(1.6, 6.1))
    return s


# ---------- Ropa, barbería y bar ----------

def ropa(W):
    """Caja junto a la puerta; camisetas y sudaderas al fondo, vaqueros en la pared lejana, zapatillas en la de la puerta."""
    s = Sala(W)
    _caja_puerta(s, W, False)
    s.m("Vaqueros", 0, 0, 0.5, 6.46)
    s.m("Camisetas y polos", 0, 6.46, 7.4, FONDO)
    s.m("Sudaderas", 7.4, 6.46, W - 1.8, FONDO)
    s.m("Probador", W - 1.8, 5.5, W, FONDO)
    s.m("Zapatillas y banco", W - 0.86, 2.2, W, 5.5)
    s.m("Abrigos", 2.4, 4.0, W - 3.6, 4.6, "bajo")
    s.p(cola1=(W - 2.2, 2.6), cola2=(W - 1.8, 3.4), mirar1=(3.5, 5.8), mirar2=(9.0, 5.8), mirar3=(1.0, 3.0))
    return s


def barberia(W):
    """La de hoy (`BarberRoom`): sillones ante el espejo de la pared lejana y espera en la de la puerta."""
    s = Sala(W, comprobar=False)
    s.m("Espejo y repisa", 0, 0.9, 0.5, 6.46)
    for i in range(3):
        z = 1.5 + 2.18 * i
        s.m("Sillón", 0.85, z - 0.3, 1.45, z + 0.3, "bajo")
        s.puntos[f"sillon{i + 1}"] = (1.15, z)
    s.m("Espera", W - 0.58, 1.9, W, 6.56, "bajo")
    s.m("Mesita", W - 0.58, 1.28, W - 0.12, 1.72, "bajo")
    s.p(dependiente=(2.0, 1.65), barbero2=(2.0, 3.83), espera=(W - 0.35, 4.2))
    return s


def bar(W):
    """La de hoy (`BarRoom`): barra al fondo, billar, mesa y gramola."""
    s = Sala(W, comprobar=False)
    s.m("Botellas", 0, 6.66, W, FONDO)
    s.servicio.append((0, 5.46, W, 6.66))
    s.m("Barra", 0, 4.76, W, 5.46, "mostrador")
    s.m("Billar", 1.03, 1.18, 2.28, 3.42, "bajo")
    s.m("Mesa", 4.64, 1.62, 5.4, 2.38, "bajo")
    s.m("Gramola", 0.05, 0.18, 0.65, 0.72)
    c = W * 0.5 - 2.1
    s.p(dependiente=(c, 6.0), jugador=(c, 4.2), billar=(2.7, 2.3), mesa1=(4.37, 2.0), mesa2=(5.67, 2.0))
    return s


DISTRIBUCIONES = {
    "licores": {"A": licores_a, "B": licores_b}, "pollo": {"A": pollo_a, "B": pollo_b}, "alitas": {"A": alitas_a, "B": alitas_b},
    "pizza": {"A": pizza_a, "B": pizza_b}, "empenos": {"A": empenos_a, "B": empenos_b}, "dolar": {"A": dolar_a, "B": dolar_b},
    "belleza": {"A": belleza_a, "B": belleza_b}, "gasolinera": {"unica": gasolinera}, "ropa": {"unica": ropa},
    "barberia": {"unica": barberia}, "bar": {"unica": bar},
}

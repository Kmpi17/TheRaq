# Fichas de los locales de tienda

Qué hace distinto a cada uno de los 29 locales con interior (28 de hoy y CITY FASHIONS), antes de modelarlos en Blender (épica #75). **Propuestas por Claude (2026-12-18) y aprobadas por el usuario (2026-12-20).** Construida: `licores_franja` (#82); las demás, con sus historias.

El carácter de cada tipo ya está decidido (#58 a #66); la ficha solo dice en qué se distingue un local de otro.

| Tipo | Locales | Ficha y plano |
|---|---|---|
| Licores | 4 | [licores.md](licores.md) |
| Gasolinera | 1 | [gasolinera.md](gasolinera.md) |
| Pollo frito | 3 | [pollo.md](pollo.md) |
| Alitas | 4 | [alitas.md](alitas.md) |
| Pizzería | 3 | [pizza.md](pizza.md) |
| Empeños | 2 | [empenos.md](empenos.md) |
| Todo a un dólar | 2 | [dolar.md](dolar.md) |
| Belleza | 4 | [belleza.md](belleza.md) |
| Barbería | 4 | [barberia.md](barberia.md) |
| Bar | 1 | [bar.md](bar.md) |
| Ropa (CITY FASHIONS) | 1 | [ropa.md](ropa.md) |

## Cómo se cambia una ficha

1. Edita `fichas.json` (colores, carteles, objeto, barrio, puerta) o `distribuciones.py` (muebles y puntos).
2. Ejecuta `python docs/estructuras/fichas-tiendas/comprobar.py`. Si algo falla, lo dice y no escribe nada; si está bien, reescribe las tablas `.md` y los planos. **Las tablas no se editan a mano.**

El script de Blender lee los mismos dos archivos, para que la sala y la ficha no se separen. Un local nuevo necesita su ficha y su fila en `ShopLocals` (`PrototypeSceneBuilder.ShopRooms.cs`), con el mismo lado de la puerta.

## Qué comprueba

- Son 29, y dos locales del mismo tipo no comparten color de pared, suelo ni mostrador; el objeto único no se repite en ninguno.
- Los muebles caben sin pisarse y **no queda ningún hueco de menos de 1,8 m**, en cada local que usa la distribución (también el más estrecho). Se llega desde la puerta a toda la sala.
- Hay puntos para todos sus clientes (#72), y el sitio del jugador está a 1 m o más del de pagar.
- El detalle del barrio lleva el color de su banda ([facciones](../../npcs/facciones.md)). En la zona este no hay banda y el detalle es neutro.

No sustituye a la prueba con la malla de navegación en Unity, que se hace con cada sala.

## Cómo se lee

- **Puerta:** `izq` o `der` vista desde la calle. Es el lado que tiene hoy cada local en la escena, así que las fachadas no cambian. CITY FASHIONS, que no existe todavía, va a la derecha.
- **Medidas:** x desde la pared lejos de la puerta, z desde el frente. Con la puerta a la izquierda, la sala va en espejo.
- **Plano:** raya roja, la puerta; azul, blindado; verde claro, zona del dependiente. Puntos: verde, dependiente; naranja, el jugador; azules, clientes (mirar, cola, pagar, asientos).
- **Barbería y bar:** la distribución de hoy no se mueve (#62). El bar deja menos de 1,8 m alrededor del billar, como ahora.
- **Lotería:** en la distribución A de licores es una máquina de pie; en la B, un terminal sobre el mostrador de la jaula.
- **Lo pequeño** (qué bote va dónde) lo reparte el azar, con semilla fija por local.
- **Objetos únicos:** van en la pared, el techo, un mueble o dentro de la zona del dependiente; nunca en el paso.

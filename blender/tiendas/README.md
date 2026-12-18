# Salas de tienda (Blender)

Los interiores de las tiendas se hacen enteros en Blender con un script y llegan al juego como JSON, sin FBX (issue #77, decidido en #69). Hoy solo está la **sala de prueba**; las de verdad llegan con sus historias (#82 en adelante) y, mientras tanto, cada local sigue con su interior de cajas.

| Archivo | Qué hace |
|---|---|
| `tiendas.py` | Lo que se ejecuta: monta cada sala, la exporta y, si se pide, saca capturas. Aquí van los muebles (`MUEBLES`) y lo propio de cada tipo (`PROPIO`) |
| `salas.py` | Las piezas: formas, texturas pintadas por código, materiales, atlas, colisiones, luces y puntos (`Taller`) |
| `exportar.py` | De Blender a `Assets/_Project/Models/Tiendas/<id>.json` y `Tex_Tienda_*.png`, con las comprobaciones |

## Hacerlo tú mismo

1. Abre Blender (un archivo vacío vale).
2. Pestaña *Scripting* → *Open* → `blender/tiendas/tiendas.py` → *Run Script*. Aparece la colección `Sala_prueba` y se escribe su JSON.
3. Para verla con colores, vista *Material Preview* (tecla Z).
4. Cambia algo en `prueba()`, por ejemplo el ancho de la góndola, y vuelve a ejecutar: la sala se rehace.
5. En Unity, *GTAChiraq > Construir escena prototipo*. La sala de prueba no sale en el juego, porque no es de ningún local: la usan los tests.

Sin abrir Blender, desde la raíz del proyecto:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --python blender/tiendas/tiendas.py -- prueba --captura capturas_sala
```

`--destino <carpeta>` exporta a otro sitio. Dos ejecuciones dan archivos idénticos (el azar lleva semilla por nombre).

**Retocar a mano:** el exportador lee lo que hay en la escena, así que una malla movida también sale. Para exportar sin rehacer la sala, en la consola de Python: `import exportar; exportar.exportar("prueba", r"E:/gtachiraq/Assets/_Project/Models/Tiendas")` (después de *Run Script*). Lo hecho a mano se pierde al volver a ejecutar el script: lo que valga, pásalo al script.

## Espacio

Metros, como en `docs/estructuras/fichas-tiendas/distribuciones.py`: `x` = 0 en la pared **lejos** de la puerta, `z` = 0 en la cara interior del frente y 7,06 en el fondo, `y` = altura sobre el suelo. Se escribe siempre con la puerta a la derecha; si la ficha dice `izq`, `Taller` hace el espejo (los carteles no salen al revés). La cáscara mide (ancho − 0,44) × 7,06 m y 3,13 m del suelo al techo (3,3 m desde la calle).

## Qué lee el exportador de la escena

| Objeto | Qué es | Propiedades |
|---|---|---|
| Malla | Va en un grupo: `fijo` (paredes, suelo, techo, mostrador) o `detalle` | `grupo` |
| `Col_*` (caja vacía) | Caja con la que se choca | `trepar`, `cubre` |
| `Luz_*` | Lámpara | `tinte`, `alcance`, `intensidad` (números de Unity); la sombra, la de la luz |
| `Punto_*` (ejes) | Sitio con nombre; su eje Y es hacia donde se mira | `actividad` (`Sit` o `Hangout`: pone gente del barrio), `plazas` |
| Material `Tienda_*` | Textura y acabado | `tinte`, `brillo`, `alfa`, `pulido` |

Puntos obligatorios: `dependiente`, `caja`, `jugador` (donde sale la F) y `pagar`; en la barbería, solo `dependiente`; en el bar, `dependiente` y `jugador`. Los de clientes (`mirar1`, `cola1`, `espera1`, `asiento1`…) los usarán los clientes (#83).

## Qué avisa

No escribe nada, y dice por qué, si la sala no cabe en la cáscara, falta un punto, un material no tiene textura, o pasa de 15.000 triángulos (25.000 en empeños, belleza, ropa y todo a un dólar), 12 materiales o 4 luces (una con sombra).

## Añadir un mueble

Una función `(taller, materiales, ficha, (x0, z0, x1, z1), clase)` en `MUEBLES`, con el nombre exacto que tiene en `distribuciones.py`. Los muebles de una familia comparten un `atlas` (varios dibujos de 128 px en una textura), para gastar un solo material. Si a una ficha le falta algún mueble, `tiendas.py -- <id>` dice cuáles.

Dos materiales con el mismo nombre son el mismo en Unity, en todas las salas: si cambia algo más que el tinte, ponle otro nombre.

# Armas (Blender)

Modelos de las armas del juego (2026-11-29, petición del usuario: «mejoraria los modelos de las armas»). Todo sale de código: `armas.py` construye las 13 armas, las guarda en `armas.blend` y las exporta a Unity.

```python
# En Blender (con el MCP o la consola de Python), con armas.blend abierto (o un archivo vacío):
exec(open(r"E:/gtachiraq/blender/armas/armas.py", encoding="utf-8").read())
```

Escribe `Assets/_Project/Models/Armas/armas.json` (vértices, normales, UV y submallas por material, en el espacio de Unity) y `Tex_Arma_*.png`. Después hay que regenerar la escena: lo lee `PrototypeSceneBuilder.Weapons.cs`.

## Estilo
- Low-poly con aire de PS2: siluetas de lado extruidas (`prism`), cajas con los cantos de arriba achaflanados (`box`), piezas de revolución de 8–12 lados (`lathe`, `tube` con el ánima negra). 40–400 triángulos por arma.
- Sombreado plano en los cantos de más de 35° y suave en lo redondo (`sharpen`). UV por proyección de caja (lo redondo, alrededor y a lo largo).
- Texturas pintadas por código, 128 px (en sRGB, como las del personaje): polímero granulado, pavonado gastado, fosfatado, inoxidable cepillado, madera con vetas (la del bate sin nudos, que se repetirían como lunares), cinta, vidrio, hoja, chapa perforada.
- Genéricas: sin marcas ni nombres de modelos reales.

## Espacio del arma
El de `WeaponModels.cs`: x a la derecha, y arriba, z hacia delante (el cañón). Se empuña por `GripLocal` (0, −0.07, −0.04); la boca va en `MuzzleLocal(id)` y la mano izquierda en `SupportLocal(id)`. En el script se escribe en ese espacio con `U(x, y, z)`; el exportador lo devuelve a Unity igual que el del personaje (`[-x, z, -y]` y triángulos al revés).

## Armas
`pistola`, `pistola_auto` (cargador largo y selector), `revolver`, `subfusil` (culata de varillas y empuñadura delantera), `subfusil_barato` (camisa perforada), `subfusil_bolsillo`, `escopeta` (recortada de dos cañones), `ak_corta` (cargador curvo, sin culata), `bate`, `navaja`, `botella`, `botella_rota`. Un arma nueva: añade su función a `WEAPONS` (con el id de `ItemCatalog`), respeta el punto de empuñar y la boca, y vuelve a ejecutar.

## Piezas (2026-12-06)
`PARTS`: `pieza_silenciador`, `pieza_laser`, `pieza_punto_rojo`, `pieza_culata`, `pieza_cargador_largo` y `cinta`. Van en la lista `parts` del JSON; el generador las deja como `Pieza_<id>` y `WeaponLook` las coloca en cada arma. Cada una se hace en su origen: el silenciador sale hacia delante (+z), el láser y la mira se apoyan en su base, la culata sale hacia atrás y el cargador cuelga hacia abajo.

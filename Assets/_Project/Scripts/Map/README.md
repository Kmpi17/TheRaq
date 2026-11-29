# Scripts/Map — mapa

## Piezas

| Archivo | Qué hace |
|---|---|
| `MapMath.cs` | Lógica pura. `MapFrame` (de mundo a textura y vuelta; V crece hacia el norte), `FitMap` y `ToScreen` (mapa grande sin deformar, norte arriba). |
| `MapBlip.cs` | Marca fija: `MapIcon` (casa, estudio, comida, licores 24 h, empeños, ropa, gorras y cadenas, encargos «!» y el objetivo de la misión en curso), con letra y color (`Style`) y texto de la leyenda (`Legend`). Lista estática `All`. |
| `Minimap.cs` | En el jugador. **Solo el mapa grande** con **M** (cruceta arriba en el mando): todo el mundo con el norte arriba, nombre de cada territorio, marcas, policía, círculo de la zona de búsqueda, el jugador y la leyenda; pone `GameUi.MenuOpen` y el tiempo a 0,2× como el inventario. `Configure(foto, MapMin, MapSize)` lo llama el generador; `SetFullMap(bool)` es público para los tests. **Sin radar en pantalla** (petición del usuario, 2026-11-28: «quita el minimapa, solo mapa»): se quitaron el radar, su shader `GTAChiraq/Radar` y `Materials/Radar.mat`. |

Colores de los territorios: `FactionCatalog.MapColor` (el de la ropa de cada grupo; el bloque del jugador en azul claro). Las zonas en disputa salen a rayas rojas. La capa de territorios se hace en el momento (un píxel cada 4 m) desde `FactionCatalog.TerritoryAt`.

## De dónde sale la foto

`PrototypeSceneBuilder.Minimap.cs` la hace al construir la escena (ver [`Editor/Docs/tiendas-y-mapa.md`](../../Editor/Docs/tiendas-y-mapa.md)): `Textures/Minimapa.png` (1263 × 2048, de x −310 a 310 y de z −495 a 510). Si cambia el mundo, se rehace sola al regenerar la escena; si se amplía el mapa, hay que cambiar `MapMin` y `MapSize` en el generador.

## Limitaciones

- Sin ruta marcada (GPS) ni puntos que ponga el jugador.
- Los NPC no salen en el mapa (solo la policía).
- La foto es de mediodía: de noche el mapa no se oscurece.
- Sin radar, lo que está cerca (policía, objetivo) solo se ve abriendo el mapa.

## Tests

EditMode `ShopAndMapTests` (marco del mapa, mapa grande sin deformar, colores de los grupos) y las capturas de `ShopMapCapturePlayTests` (ver `Scripts/Shops/README.md`).

## Esquinas (2026-11-29)

`MapIcon.Corner` («E»): el mapa grande dibuja cada esquina de venta de `TurfSystem` del color de su banda (verde si es tuya) y parpadea si la están atacando. `Icon` acepta un color. La leyenda de misiones ya dice «te llama al móvil, T».

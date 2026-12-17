# Scripts/Map — mapa

## Piezas

| Archivo | Qué hace |
|---|---|
| `MapMath.cs` | Lógica pura. `MapFrame` (de mundo a textura y vuelta; V crece hacia el norte), `FitMap` y `ToScreen` (mapa grande sin deformar, norte arriba). |
| `MapBlip.cs` | Marca fija: `MapIcon` (casa, estudio, comida, licores 24 h, empeños, ropa, gorras y cadenas, encargos «!» y el objetivo de la misión en curso), con letra y color (`Style`) y texto de la leyenda (`Legend`). Lista estática `All`. |
| | Iconos nuevos (2026-12-01): `TrapHouse` («T» rojo; el mapa dibuja las trap houses descubiertas con su nombre, sus estrellas y el color de su estado: rojo activa, ámbar rehaciéndose, gris saqueada), `Fence` («P» verde, el perista) y `Warehouse` («A» cian, tu trastero). |
| `Minimap.cs` | En el jugador. **Solo el mapa grande** con **M** (cruceta arriba en el mando): todo el mundo con el norte arriba, nombre de cada territorio, marcas, policía, círculo de la zona de búsqueda, el jugador y la leyenda; pone `GameUi.MenuOpen` y el tiempo a 0,2× como el inventario. `Configure(foto, MapMin, MapSize)` lo llama el generador; `SetFullMap(bool)` es público para los tests. **Sin radar en pantalla** (petición del usuario, 2026-11-28: «quita el minimapa, solo mapa»): se quitaron el radar, su shader `GTAChiraq/Radar` y `Materials/Radar.mat`. |

Colores de los territorios: `FactionCatalog.MapColor` (el de la ropa de cada grupo; el bloque del jugador en azul claro). Las zonas en disputa salen a rayas rojas. La capa de territorios se hace en el momento (un píxel cada 4 m) desde `FactionCatalog.TerritoryAt`.

## Mapa dibujado (2026-12-17)

Petición del usuario (2026-12-16): «que se vea mejor y no sea una captura cenital sin más». Ya no es una foto: el generador pinta cada objeto con el **color plano de su capa** y le pone sombras y bordes según su altura (`Editor/MapStyle.cs`, shader `Hidden/GTAChiraq/MapaPlano`; detalle en [`Editor/Docs/tiendas-y-mapa.md`](../../Editor/Docs/tiendas-y-mapa.md)). Colores de la interfaz «Bajo las vías»: fondo de túnel, calles gris claro, autopista más clara, aceras oscuras, parques verde apagado, agua azul, vías y patios de tren marrones, el elevado óxido y los tejados grises, más claros cuanto más altos. Sin coches, gente, farolas, rótulos ni manchas de nieve. Antes y después: `ingame/tiendas_mapa/v01_tiendas_y_mapa/` y `v02_mapa_dibujado/`.

*GTAChiraq > Rehacer solo el mapa* (`RebakeMapOnly`) lo rehace sobre la escena ya generada, sin regenerar el mundo (unos 50 s en batchmode).

## De dónde sale la imagen (antes, la foto)

`PrototypeSceneBuilder.Minimap.cs` la hace al construir la escena (ver [`Editor/Docs/tiendas-y-mapa.md`](../../Editor/Docs/tiendas-y-mapa.md)): `Textures/Minimapa.png` (3342 × 4096 desde el 2026-12-02, unos 4 px por metro, con MSAA 8× y filtro trilineal; cubre de x −310 a 510 y de z −495 a 510). Si cambia el mundo, se rehace sola al regenerar la escena; si se amplía el mapa, hay que cambiar `MapMin` y `MapSize` en el generador.

## Limitaciones

- **Ruta (GPS)**: con la marca puesta, el mapa dibuja la ruta más corta por las calles del tráfico (`TrafficNetwork`, sus tramos con curvas incluidas; `RouteMath.ShortestPath`, Dijkstra en los dos sentidos) desde el nodo más cercano al jugador hasta el más cercano a la marca, y la distancia que sale es la de la ruta. La autopista hundida solo cuenta si el jugador está abajo. Solo en el mapa grande: no hay flechas en pantalla. Desde el 2026-12-17 el jugador pone **su marca** con clic derecho en el mapa grande (sin arrastrar: arrastrar mueve el mapa); otro clic encima la quita (`MapMath.ToggleWaypoint`, `Minimap.Waypoint`, icono `MapIcon.Waypoint` con la distancia). Solo sale en el mapa (no hay radar).
- A 6× se nota el píxel de la foto (4 px por metro).
- Los NPC no salen en el mapa (solo la policía).
- ~~El mapa no se oscurece de noche.~~ Desde el 2026-12-17 se tiñe con la luz del día (`MapMath.DaylightTint`: de noche, azul oscuro).
- Un material nuevo que no diga lo que es (`MapStyle.LayerFor`, por palabras del nombre) sale como suelo, o como edificio si es alto y ancho; lo que deba verse distinto necesita su palabra.
- Sin radar, lo que está cerca (policía, objetivo) solo se ve abriendo el mapa.

## Tests

EditMode `MapStyleTests` (capa de cada cosa; sombra al sureste y borde de lo alto), `ShopAndMapTests` (marco del mapa, mapa grande sin deformar, colores de los grupos) y las capturas de `ShopMapCapturePlayTests` (ver `Scripts/Shops/README.md`).

## Esquinas (2026-11-29)

`MapIcon.Corner` («E»): el mapa grande dibuja cada esquina de venta de `TurfSystem` del color de su banda (verde si es tuya) y parpadea si la están atacando. `Icon` acepta un color. La leyenda de misiones ya dice «te llama al móvil, T».

## Zoom, calles y más resolución (2026-12-02)

Petición del usuario: «mejora el mapa, que se vea mejor, con más calidad».

- La foto se hace a 4096 px de alto (antes 2048) y la capa de territorios a un píxel cada 2 m (antes 4).
- **Zoom** de 1× (el mapa entero) a 6× con la rueda (hacia el ratón), +/− o los gatillos; se mueve arrastrando, con WASD, flechas o el stick; **Espacio** vuelve al jugador. Al abrirlo sale a 2.5×, centrado en ti. Lo de fuera de la vista se recorta (`GUI.BeginGroup`). Cuentas en `MapMath.Zoomed`, `FromScreen` y `CenterKeeping` (test `FullMap_ZoomKeepsPointUnderCursorAndNoGaps`).
- **Nombres de calles**: el generador pasa `NamedStreets()` (`Minimap.ConfigureStreets`). Las principales salen siempre, en ámbar; las de barrio, desde 1.6×. Van a lo largo de la calle y el mismo nombre no se repite a menos de 150 m.
- Iconos algo más grandes con zoom; el jugador lleva un halo que late.

- `MapIcon.Gunsmith` ("Ar", 2026-12-06): el armero del oeste lejano; lo pone `PrototypeSceneBuilder.Gunsmith.cs`.

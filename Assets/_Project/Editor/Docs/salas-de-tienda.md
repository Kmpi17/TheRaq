# Salas de tienda de Blender: `PrototypeSceneBuilder.ShopRooms.cs`

Monta dentro de un local la sala que exporta [`blender/tiendas/`](../../../../blender/tiendas/README.md) (issue #77). Blender pone la forma; el generador, el sitio, los límites y los componentes.

- **Qué local es cada uno:** `ShopLocals` tiene los 28 locales con interior y CITY FASHIONS, que aún no sale ([negocios.md](negocios.md)): id de su ficha (`docs/estructuras/fichas-tiendas/`), tipo, centro de la fachada y **lado de la puerta**, que es fijo. `Storefront` lo busca con `ShopLocalAt` por tipo y posición (a menos de 3 m). **Si mueves un local o añades uno, cambia su fila**; si no, avisa y la puerta vuelve al azar. `ShopRoomTests` comprueba que la tabla y las fichas dicen lo mismo.
- **Elegir la sala** (`ShopRoomFor`): lee `Models/Tiendas/<id>.json`. Si no está, o no encaja (`ShopRoomProblem`: ancho, puerta, puntos obligatorios), avisa en la consola y sale el interior de cajas de siempre (`BuildShopInterior`). Mientras no estén hechas todas las salas, es normal ver un aviso por cada una que falta (27 desde el piloto, `licores_franja`, #82).
- **Montarla** (`BuildShopRoom`), dentro de `Interior`:
  - Límites que no dependen del modelo: paredes (`ShopWalls`, las mismas que las del interior de cajas), suelo a 0,17 m y tejado, invisibles pero con `SolidVisual`; y la hoja de la puerta (`OpenShopDoor`).
  - `Sala_<id>`: las mallas `Fijo` y `Detalle` (separadas para apagar el detalle de lejos), con sus materiales en `Materials/Tienda_*.mat`.
  - `Colisiones`: una caja por mueble, con `NoClimb` si no se trepa y `NoCover` si se ve a través. `SealFurniture` las quita de la malla de navegación.
  - `PasoPuerta`: un `NavMeshLink` de la acera a la sala. La puerta mide 1,4 m y la malla (radio 0,5 m, vóxel de 0,2) se corta en el umbral; sin él ningún NPC entra andando. El de licores abre siempre; en una tienda que cierra habrá que apagarlo con la persiana (`ShopHours`) cuando lleve clientes (#83).
  - Luces puntuales, con sombra la que lo diga. La que trae `flicker` (un material) lleva `LightFlicker`, y ese tubo se apaga a la vez que ella.
  - `ShopFarSwitch` (también en el interior de cajas) le da a `ShopInterior` lo que apaga de lejos: las luces y todo lo que se dibuja en `Interior` menos lo de `ShopSeenFromAfar` (`Fijo`, la puerta y, en las de cajas, paredes, suelo, techo, tubos y mostrador). Una pieza nueva del interior de cajas que deba verse de lejos va en esa lista.
  - Puntos: `Punto_<nombre>`, o un `NpcSpot` `SitioDentro_<nombre>` si llevan actividad (`ShopLife` lo ata al horario). `PuestoDependiente` y `PuntoMostrador` salen de `dependiente` y `jugador`, con los nombres que ya usan `ShopInterior` y `ShopCounterAt`.
  - `IndoorVolume`: dentro no llueve.

El JSON va en metros, con el origen en el centro del ancho, el suelo y la cara interior del frente; `BuildShopRoom` lo desplaza 0,17 m hacia arriba y 0,22 hacia dentro. La malla la hace `BlenderMesh` (`Weapons.cs`), común con las armas.

Para ver una sala a medio hacer en el juego: expórtala con el id de su local y regenera la escena.

## Medición (2026-12-19, `ingame/rendimiento/v09_tienda_licores_hoy`)

La de licores de la franja, aún de cajas (2 luces sin sombra), con `PerformancePlayTests.MeasureShop` a 1920 × 1080 sin VSync en una RTX 5060 Ti, con el editor del usuario abierto a la vez. Tiempo de GPU por imagen:

| Tramo | Día | Noche |
|---|---|---|
| Acera de enfrente | 19,4 ms | 14,9 ms |
| Dentro, vacía | 16,8 ms | 12,7 ms |
| Dentro, con 3 clientes | 17,4 ms | 13,2 ms |
| Lo mismo sin dibujar la calle | 6,2 ms | 6,3 ms |

**El objetivo de 8 ms no se cumple hoy, y no es por la sala:** unos 11 ms de día y 7 de noche son la calle que se dibuja detrás de las paredes (~7.800 lotes contra ~250). Recortar la sala no lo arregla; habría que no dibujar lo que tapan las paredes. Para comparar una sala nueva con esta, mira la fila sin calle.

**Ya con la sala de Blender** (2026-12-20, #82, `ingame/rendimiento/v10_licores_franja_blender`; 7.018 triángulos, 12 materiales, 4 luces), en las mismas condiciones:

| Tramo | Día | Noche |
|---|---|---|
| Acera de enfrente | 18,8 ms | 15,3 ms |
| Dentro, vacía | 21,1 ms | 16,0 ms |
| Dentro, con 3 clientes | 18,7 ms | 15,3 ms |
| Lo mismo sin dibujar la calle | 6,8 ms | 6,9 ms |

La sala cumple por sí sola (unos 0,6 ms más que la de cajas); el total sigue por encima de 8 por la calle.

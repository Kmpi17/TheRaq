# Salas de tienda de Blender: `PrototypeSceneBuilder.ShopRooms.cs`

Monta dentro de un local la sala que exporta [`blender/tiendas/`](../../../../blender/tiendas/README.md) (issue #77). Blender pone la forma; el generador, el sitio, los límites y los componentes.

- **Qué local es cada uno:** `ShopLocals` tiene los 28 locales con interior: id de su ficha (`docs/estructuras/fichas-tiendas/`), tipo, centro de la fachada y **lado de la puerta**, que es fijo. `Storefront` lo busca con `ShopLocalAt` por tipo y posición (a menos de 3 m). **Si mueves un local o añades uno, cambia su fila**; si no, avisa y la puerta vuelve al azar. `ShopRoomTests` comprueba que la tabla y las fichas dicen lo mismo.
- **Elegir la sala** (`ShopRoomFor`): lee `Models/Tiendas/<id>.json`. Si no está, o no encaja (`ShopRoomProblem`: ancho, puerta, puntos obligatorios), avisa en la consola y sale el interior de cajas de siempre (`BuildShopInterior`). Mientras no estén hechas las salas, es normal ver 28 avisos al construir.
- **Montarla** (`BuildShopRoom`), dentro de `Interior`:
  - Límites que no dependen del modelo: paredes (`ShopWalls`, las mismas que las del interior de cajas), suelo a 0,17 m y tejado, invisibles pero con `SolidVisual`; y la hoja de la puerta (`OpenShopDoor`).
  - `Sala_<id>`: las mallas `Fijo` y `Detalle` (separadas para poder apagar el detalle de lejos, #79), con sus materiales en `Materials/Tienda_*.mat`.
  - `Colisiones`: una caja por mueble, con `NoClimb` si no se trepa y `NoCover` si se ve a través. `SealFurniture` las quita de la malla de navegación.
  - Luces puntuales, con sombra la que lo diga. De momento, siempre encendidas (#79 las apaga de lejos).
  - Puntos: `Punto_<nombre>`, o un `NpcSpot` `SitioDentro_<nombre>` si llevan actividad (`ShopLife` lo ata al horario). `PuestoDependiente` y `PuntoMostrador` salen de `dependiente` y `jugador`, con los nombres que ya usan `ShopInterior` y `ShopCounterAt`.
  - `IndoorVolume`: dentro no llueve.

El JSON va en metros, con el origen en el centro del ancho, el suelo y la cara interior del frente; `BuildShopRoom` lo desplaza 0,17 m hacia arriba y 0,22 hacia dentro. La malla la hace `BlenderMesh` (`Weapons.cs`), común con las armas.

Para ver una sala a medio hacer en el juego: expórtala con el id de su local y regenera la escena.

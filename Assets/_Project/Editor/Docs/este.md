# Zona este y autopista S KINCAID EXPWY: `PrototypeSceneBuilder.East.cs`, `.EastBuildings.cs` y `.Expressway.cs`
`BuildEastBand(world)` (objeto `Zona_Este`) y `BuildExpressway(world)` (objeto `Autopista_Este`) se llaman justo después de `BuildSouthBand`, porque usan los materiales de casas, negocios, norte, sur y la autopista del oeste. Coordenadas del mundo. Ficha de la zona: [este.md](../../../../docs/estructuras/zonas/este.md).

## Trazado (`East.cs`)
- **Constantes:** `WorldEastX` 500 (borde del mundo y del "Suelo"), `EastRoadEndX` 488 (donde acaban las calles este–oeste, en S RENFREW AVE), `EastWallX` 499.5, `QuinlanZ` 200, `OsgoodZ` −145; `CorlissX`, `VanceX`, `RenfrewX`; `EastAvenueSpans` y `EastVanceSpans` (tramos norte–sur entre las calles que cruzan).
- **Calles con nombre:** `EastBandStreets()` va a `NamedStreets()`. Las que ya existían se alargan cambiando sus tramos: `NorthSpans[2]` y `SouthSpans[2]` acaban en `EastRoadEndX`, y el rectángulo de W KESSLER CT de `NamedStreets` también. La calzada de Kessler entre x 250 y 488 la pinta `EastBandLife` (`Calle_Kessler`, material `CalleBarrio`).
- `EastTrafficConnectors()`: tramos solo para el tráfico, por donde Corliss y Renfrew cruzan el bulevar (cada calzada del bulevar es una calle).
- **Un `BuildHousesPatch`** ("Calles", semilla 5001): calles (`EastBandRoads`, más las entradas del centro y la nave), callejones, aceras (cortadas con `StripMinus` por las calzadas de otros parches y donde llegan las rampas: allí no hay bordillo), céspedes y filas (`EastBandRows`). Su callback (`EastBandLife`) pone la calzada de Kessler, farolas (`EastCrossBand` evita los cruces y la vía), postes con cables por los callejones, tres tiendas de esquina (`NorthShop`), la cancha, vallas publicitarias, la franja verde, coches aparcados y la valla del frigorífico hacia Corliss.
- Después: `BuildEastPark`, `BuildEastMall`, `BuildEastDepot`, `BuildEastWall`, `BuildEastSkyline` y `ExportHousesFootprints()`.

## Piezas (`EastBuildings.cs`)
- **`BuildEastPark`:** HALVERSON PARK en `EastParkRect` (sustituye a `SouthEastLot`, que se ha borrado). Lago elíptico (`EastLakeCenter`, `EastLakeRx`/`Rz`): orilla y hielo son cilindros aplastados sin collider (se pisa el césped de debajo), placas de nieve con `SnowPatch`. Camino de 20 tramos con `ParkPath` (`LakePoint(ángulo, crecer)`), entradas, caseta con `SignMat`, embarcadero, bancos mirando al lago (`YawOf`), `ParkLamp`, `Playground`, `Court`, árboles que evitan lago, caminos y construcciones, y valla de hierro abierta en las entradas.
- **`BuildEastMall`:** EASTGATE CENTER. `EastMallLot` (asfalto), tienda grande con `Shed` (tipo `centro`) y su letrero, fila de `NorthShop`/`VacantUnit` mirando al oeste en x 383, trastienda, acera cubierta, cinco filas de plazas (con topes, coches, nieve y manchas), isletas con farola, `ShopCart` y el poste alto. `EastMallDriveways`: entradas desde Corliss y Osgood.
- **`BuildEastDepot`:** nave con `Shed` (tipo `nave`), muelles con `Semi`, remolques, garita, oficina, `ChainFence` con puerta en Gantry (`EastDepotDriveway`) y `FloodTower`.
- **`BuildEastWall`:** pared antirruido (`NoClimb`) con un hueco para la vía cerrado por `LimiteMundo` (collider invisible).
- **`BuildEastSkyline`:** horizonte sin colisiones (x 512…820) y la vía que sigue.

## Autopista (`Expressway.cs`)
- **Sección:** la de la autopista del oeste (`HighwayDepth`, `HighwayWall`, `HighwayMedianWidth`, `HighwayCarriageway`, materiales `MuroContencion` y `Autopista`). Trinchera estrecha `ExpwyX0`…`ExpwyX1` (440…465), ancha `ExpwyWideX0`…`ExpwyWideX1` (430…475).
- **Tablas:** `ExpwyRamps` (calle, borde `zTop`, sentido de bajada `dir`, z del carril de la calle), `ExpwyWideZones` (con o sin estrechamiento a cada lado), `ExpwyBridges`. Regla de las rampas: al oeste va la calzada hacia el sur y al este la de hacia el norte, así que una rampa que baja hacia +Z es de salida al oeste y de entrada al este (`ExpwyRampIsOff`).
- **Suelo:** `ExpresswayGroundHoles()` son los huecos del "Suelo" de `BuildStreets` (la trinchera entera, también bajo los techos de los túneles, y las zonas anchas con sus estrechamientos).
- **Rampas** (`BuildExpresswayRamps`): cuña de hormigón girada con `Quaternion.LookRotation` (pendiente 7 / 82.35 = 8.5 %), asfalto encima, pretil del lado de la calzada y rayas. Después, `RampFlat` (20 m) de suelo llano y `RampTaper` (15 m) de estrechamiento: un `Prism` en diagonal que tapa la cuña.
- **Puentes** (`BuildExpresswayBridges`): tablero de `HighwayDeck`, vigas, pila en la mediana y pretiles con malla solo donde no llega una rampa. **Túneles** (`ExpresswayTunnel`): techo (sustituye al suelo), dintel, fluorescentes, luz y fondo negro. **Bordes** (`BuildExpresswayEdges`): pretil y malla en los muros al aire, también en diagonal.
- **Detalle** (`BuildExpresswayFurniture`): farolas en la mediana con `NightLight`, pórticos con `SignMat`/`SignQuad`, grafitis, basura, nieve y manchas.
- **Coches decorativos** (`BuildExpresswayTraffic`, fuera de `Mundo`): `HighwayCar` en los carriles 0 y 1 con `SetYields` (frenan con un `SphereCast` hacia delante) y con collider y Rigidbody cinemático en la capa `Vehiculo`.
- **Red del tráfico** (la llama `BuildCityTraffic`): `AddExpresswayStations` pone un nodo por calle y lado donde llegan las rampas; `AddExpresswayLinks` hace el carril derecho de cada sentido (`ExpwyLaneX(norte, 2)`, a y = −7) de túnel a túnel (salidas del mundo en los dos fondos) y las diez rampas, con puntos intermedios al pie y arriba de cada pendiente. Las de salida acaban en STOP en la calle; las de entrada se incorporan sin parar. `TrafficCar` ya no aplana la dirección: se inclina con la rampa.
- **Malla de navegación** (`BuildNavMesh`, Npc.cs): un `NavMeshModifierVolume` No Walkable por cada hueco de la autopista, por debajo de −1.25 m.

## Otros cambios para el este
- `BuildStreets`: el "Suelo" llega a `WorldEastX`. Fuera las barreras y la valla del borde este viejo del norte (`NorthEdgeX`), los ROAD CLOSED de Gantry y Dock, las pilonas y la nieve del final de Kessler.
- Bulevar (`BuildBoulevard`): mediana nueva x 316.5…428.5 y cruces en Corliss y de 428.5 a Renfrew. Terraplén norte, vía, grava y horizonte norte hasta x 510.
- Vía de mercancías: pasos a nivel en Corliss y Renfrew (`FreightCrossings`), lecho hasta `WorldEastX` + 12 y el tren hasta `WorldEastX` + 10. Canal, muro, barandilla y pared invisible hasta el borde.
- Mapa grande: `MapSize` (820, 1005). Capturas: elemento `este`.

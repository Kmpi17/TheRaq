# Trap houses, pisos trap, perista y trasteros (`PrototypeSceneBuilder.TrapHouses.cs`)

Petición del usuario (2026-12-01): casas con variedad, que se pueda subir arriba con enemigos, decoración de trap house, y pisos donde entras, te lleva a un pasillo, rompes la puerta y entras. Comportamiento en juego: `Scripts/TrapHouses/README.md`.

## Qué casas son trap houses
- `TrapHouseHere` (desde `House()` de `.Houses.cs`, solo para las **tapiadas**): fachada de al menos 6.4 m y fondo de 8.2 m, territorio de una banda **enemiga** de AshBlock, como mucho 3 por banda y 9 en total, y un hash de la posición < 0.7 (determinista). Nivel 1–3 por turno; variante 0–2 al azar con la semilla. Id `casa_<x>_<z>`.
- La casa usa `OpenHouseShell` (nombre `…_Trap`) con la puerta ancha (`TrapDoorW` 1.7), el rellano bajo (0.3 m), escalones de 2.2 m, sin pasamanos y el marco a la altura máxima: el agente de la malla mide 2 m de alto y 0.5 de radio.
- La puerta cae de **una patada** (`TrapHouseMath.DoorKicks`, petición del usuario 2026-12-01). El portal del bloque se usa desde 2.6 m.
- `OfferTrapFlat` (desde `Apartment()`) apunta los bloques de 3 pisos de las bandas enemigas; `BuildTrapFlats` (desde `BuildUnderworld`, con todos los barrios hechos) reparte los 4 pisos: uno por banda (primero los de hash ≤ 0.6) y, si a una le falta bloque, otra tiene dos. Id `piso_<x>_<z>`.

## Interior de la casa (`TrapHouseInterior`)
- Paredes con collider hasta 6 m (más arriba, `PlantaAltaCollider`), techo con collider. Color de pared al azar entre 4 y suelo de baldosa, moqueta o madera; la variante 2 lleva paredes sucias.
- **Escalera** contra la pared del fondo (la de enfrente de la puerta): rellano de 1.8 m arriba (`zt = fondo − 1.8`), tramo de `TrapStairRun` 3.6 m y 1.8 m de ancho. El forjado va en tres piezas alrededor del hueco; los peldaños se ven sin collider y se sube por una rampa invisible (`RampaEscalera`). Baranda fuera del hueco y otra cruzada al pie.
- **Planta baja**: salón (sofá, mesa baja pegada a él, tele) y cocina al fondo (mesa a 2.6 m de la pared: con menos no se llegaba al cajón). Variante 0: mesa de contar en el salón; 1: el jefe cuenta en la cocina; 2: colchones en la cocina.
- **Arriba**: tabique a media casa con un paso de 1.8 m en `X(0.25)` y dintel a `TrapLintel` 2.4 m; mesa de contar en `X(0.62)`, colchones, cómoda o caja fuerte, cajas (o caja de armas en nivel 3), agujero en la pared con escondite, grafitis y basura.
- **Puerta** (2026-12-03: con bisagras): nivel ≥ 2, `BreachDoor` con ventanilla, cerrojo, tranca y cámara; nivel 1, `HingedDoor` de contrachapado (`PuertaCasa`, en el vano), con pomos y un parche, sin llave. Las dos salen de `HingedLeaf`: un pivote `Bisagras` en el canto con tres pernios y la hoja `Hoja` (con `NavMeshObstacle` con carving solo la que se patea); el pivote lleva `NavMeshModifier.ignoreFromBuild`, para que la malla atraviese el vano. **Las bisagras van del lado de la pared cercana** (`hingeSide`, contrario a la escalera): abierta, la hoja queda contra la fachada y no barre al vendedor. Abren hacia dentro (`InwardSwing`: 95° la patada, 92° la de nivel 1). `MarkStatic` no marca nada bajo una `BreachDoor` ni una `HingedDoor`.
- **Puestos** (`PostAt`, `NpcSpot` sin civiles ni bandas) por orden: guardia en la puerta, vendedor, el del sofá, jefe (cocina o arriba), guardia arriba de la escalera, el que duerme, el de la cocina y guardia al pie. `TrapHouseMath.Occupants` dice cuántos se usan (en los pisos, según el tipo).
- Sitios que registrar (`LootAt` → `LootContainer`): bajo la escalera, sofá, mesa, nevera, cajón, caja fuerte o cómoda, cajas, colchón y escondite. Cada uno con su punto de las manos.
- Luces: bombillas desnudas a 1 m del techo (más altas se quemaba el techo en las capturas).
- Fuera: sitio de clientes (`SitioTrap_Clientes`, civiles) y la entrada. `IndoorVolume` del interior.

## Pisos trap (`TrapApartmentEntrance`, `BuildTrapFlat`)
- En el portal del bloque: `PortalPisoTrap` (un `Elevator`, «F: entrar en el bloque») que lleva con fundido al pasillo. Telefonillo roto.
- Los interiores van bajo `InterioresLejos` en (0, 0, −1100) (en −800 los cortaban las siluetas lejanas), en la capa `InteriorSinSol` (el sol no los ilumina), fuera de `Mundo` (se marcan estáticos a mano), uno cada 40 m en x.
- **Pasillo** (x −13…13, z −1.8…1.8: 3.6 m de ancho y 3 m de alto; antes 16 × 2 m, sin sitio para un tiroteo, 2026-12-01): puertas de vecinos (decorado), bici, cajas de mudanza, un carro y bolsas (cobertura), grafitis, fluorescentes y el `Elevator` de vuelta a la calle. La puerta del piso, en el centro de la pared norte: `BreachDoor` de 1.66 m con luz morada por debajo y cámara; abre 118° hacia dentro (`FlatDoorSwing`) y la hoja acaba contra la pared del pasillo del piso, antes del primer vano.
- **Piso**: la planta común de abajo.

## Planta de los pisos (`PrototypeSceneBuilder.TrapFlats.cs`, 2026-12-07)
22 × 18 m por dentro (x ±11, z 2…20) y 3 m de alto: pasillo central de 3.5 m de la puerta a la fachada y 3 cuartos a cada lado (~9.1 × 5.9 m), con vanos de 1.8 × 2.4 m. Sustituye a los estilos (`TrapFlatStyle`) y a las dos distribuciones de 13.6 × 12 m.

```
          fachada, z = 20
+----------+-----+----------+
| cuarto 3 ]     [ cuarto 6 |
+----------+  P  +----------+
| cuarto 2 ]     [ cuarto 5 |
+----------+     +----------+
| cuarto 1 ]     [ cuarto 4 |
+----------+--O--+----------+
        puerta, z = 2
```

| Piso | Tipo (`TrapFlatKind`) | Nivel | Archivo | Cuartos unidos | Pasos entre cuartos | Espejo |
|---|---|---|---|---|---|---|
| 3B | Vivienda (`Home`) | 1 | `.TrapFlatHome.cs` | 2+3 | 1–2 y 5–6 | no |
| 2A | Plantación (`Grow`) | 2 | `.TrapFlatGrow.cs` | 2+3 y 5+6 | 1–2 y 4–5 | no |
| 3D | Actividad (`Activity`) | 2 | `.TrapFlatActivity.cs` | 2+3 | 4–5 y 5–6 | sí |
| 2C | Almacén (`Warehouse`) | 3 | `.TrapFlatWarehouse.cs` | 2+3 | 1–2, 4–5 y 5–6 | sí |

- **Cada tipo** tiene en su archivo `<Tipo>FlatLayout` (un `FlatLayout`: espejo, cuartos unidos, pasos, vanos corridos, pintura, suelo y con qué se tapan las ventanas) y `Furnish<Tipo>Flat(FlatBuild f)`, que pone lo suyo. Ningún mueble se repite entre tipos:
  - **plantación**: dos naves de cultivo, secado y cuarto de los que cuidan;
  - **almacén** (2026-12-14): estanterías de paquetes (2+3), empaquetado (5), carga con palets y bolsas (4), descanso (1) y jefe (6). Los muebles no dejan rincones de menos de 1.4 m: la malla no entra y la prueba falla;
  - **vivienda** (2026-12-14): salón (2+3), cocina (1), baño (4), dormitorio con la caja en la cómoda (5) y cuarto de los niños (6, siempre vacío). Deteriorada: bombillas desnudas, la del baño fundida (queda el aplique), la de los niños parpadea (`LightFlicker`), colchones en el suelo, ladrillo visto y humedad;
  - **actividad** (2026-12-14): puesto de venta detrás de la puerta, en el lado al que no se abre la hoja, preparar (1), sala de estar con LED, tele y billar (2+3), vigilancia (4), colchones (5) y jefe (6). La hoja lleva ventanilla (`ActivityHatch`) y el piso, `TrapCustomers` con la escalera, la ventanilla y los sitios de la cola.
- **`FlatBuild`**: se escribe siempre en las coordenadas del plano (cuartos 1–3 en x negativa, 4–6 en x positiva) y `f.P`, `f.Yaw` y `f.Dir` las llevan al espejo. `FlatRoom(n)` da el rectángulo de un cuarto. Todo cuelga de `f.Content`; puestos con `f.Post` (con recorrido de trabajo, `f.WorkPost` y sus paradas `(x, z, yaw)`; el orden importa, ver `Scripts/TrapHouses/README.md`) y sitios que registrar con `f.Search`.
- **Vivienda limpia o deteriorada** (`f.Worn`): mitad y mitad al azar cada vez que se genera la escena. `-vivienda limpia` o `-vivienda deteriorada` en la línea de órdenes la fuerza.
- **Luz** (regla de `docs/estructuras/reglas.md`):
  - principal: `FlatRoomLight(f, cuarto, FlatLamp.Bulb | Tube | Shade, color)`, `FlatHallLights` o `FlatCeilingLight` en cualquier punto. Es puntual, con sombras, a 1.95 m del suelo (más arriba quema el techo) y con su bombilla, tubo o pantalla colgado encima (`FlatLampBody`, la lámpara sola, sin luz);
  - pequeña: `FlatSmallLight(f, punto, color, intensidad, alcance)`, sin sombras. Recorta el alcance para que no salga de su cuarto. Va a menos de 0.6 m de una pieza que brille;
  - lo que brilla se hace con `GlowMat` (base negra y brillo por debajo de 1): con `EmissiveMat`, la luz de al lado lo dejaba blanco;
  - dentro de un piso o de su pasillo `WeatherSystem` apaga el sol (`TrapFlat.AnyAround`): Forward+ no hace caso de la máscara de capas de las luces y el sol teñía las paredes;
  - las sombras de estas luces las activa `EnableLampShadows` en el URP asset (atlas de 4096). `TrapFlat` apaga las luces de los pisos donde no estás, para que las sombras del tuyo quepan con detalle. Una luz que parpadee cambia `intensity`, no `enabled`.
- **Ventanas**: `FlatWindow` (cinco en la fachada: dos en el cuarto 3, dos en el 6 y una al fondo del pasillo). Con `FlatLayout.WindowCover` van tapadas; sin él, `WindowGlow` (`Scripts/World/`) les da gris frío de día y naranja de farola de noche.
- **Muebles y malla**: `SealFurniture` marca como no transitable todo collider de `f.Content`. El agente sube escalones de 0.75 m (`agentClimb`), así que una mesa o una caja fuerte eran un escalón y el camino pasaba por encima (el atasco de `MesaCocina`).
- **Suelo** con `TexturedBox`: en una caja normal la baldosa se estiraba a todo el piso y salían bandas borrosas.
- **`TrapFlat`** (componente junto a la `TrapHouse`): tipo, acabado, cuartos, espacios y pasos en coordenadas locales; lo usan las pruebas y las capturas.
- **Rendimiento** (2026-12-14, 23:00, con su gente, batchmode): 4.3–4.5 ms por fotograma en los cuatro pisos, igual que la calle (4.4–4.5). No hace falta recortar luces (`ingame/rendimiento/v08_pisos_por_tipos/`).

## Perista y trasteros
- `BuildUnderworld` (después de `BuildExpressway`): el perista en la entrada del desguace (−181, 0, −334.6) con `BuyerCounter` (Fence) y `MapBlip`.
- `LobbyStorage` (desde `BuildLobby`): puerta de trasteros en la pared oeste del vestíbulo de T2 con el `Warehouse` y su `MapBlip`.

## Reglas para la malla de navegación
Agente de radio 0.5 y vóxel de 0.2: la malla se queda a unos 0.6 m de cada pared. Por eso, en interiores donde tienen que moverse NPC:
- vanos, escaleras y pasos de **1.7–1.8 m** de ancho y **2.4 m** de alto como mínimo;
- 1.8 m libres entre muebles por donde haya que pasar;
- una puerta exterior sin pasamanos estrechos ni escalones de 1.4 m.

`TrapHousePlayTests` comprueba en todas las casas y pisos que se llega por la malla a todos los sitios que se registran (a distancia de uso), que el jugador sube y baja la escalera y que la puerta se rompe.

`TrapFlatPlayTests` es la prueba de los pisos: uno por tipo con sus medidas, cada luz con su lámpara y sin salir de su cuarto, y el recorrido de cada piso (malla hasta todo el suelo libre, puestos y sitios; el jugador, movido con el mando, llega a cada uno y cruza la puerta reventada y cada vano por el centro y desviado ±0.25 y ±0.5 m). Todo puesto, parada, sitio, luz o mueble nuevo entra solo en ella.

# Trap houses, pisos trap, perista y trasteros (`PrototypeSceneBuilder.TrapHouses.cs`)

Petición del usuario (2026-12-01): casas con variedad, que se pueda subir arriba con enemigos, decoración de trap house, y pisos donde entras, te lleva a un pasillo, rompes la puerta y entras. Comportamiento en juego: `Scripts/TrapHouses/README.md`.

## Qué casas son trap houses
- `TrapHouseHere` (desde `House()` de `.Houses.cs`, solo para las **tapiadas**): fachada de al menos 6.4 m y fondo de 8.2 m, territorio de una banda **enemiga** de AshBlock, como mucho 3 por banda y 9 en total, y un hash de la posición < 0.7 (determinista). Nivel 1–3 por turno; variante 0–2 al azar con la semilla. Id `casa_<x>_<z>`.
- La casa usa `OpenHouseShell` (nombre `…_Trap`) con la puerta ancha (`TrapDoorW` 1.7), el rellano bajo (0.3 m), escalones de 2.2 m, sin pasamanos y el marco a la altura máxima: el agente de la malla mide 2 m de alto y 0.5 de radio.
- La puerta cae de **una patada** (`TrapHouseMath.DoorKicks`, petición del usuario 2026-12-01). El portal del bloque se usa desde 2.6 m.
- `TrapApartmentHere` (desde `Apartment()`): un bloque de pisos por banda enemiga (hash < 0.6), hasta 3. Id `piso_<x>_<z>`.

## Interior de la casa (`TrapHouseInterior`)
- Paredes con collider hasta 6 m (más arriba, `PlantaAltaCollider`), techo con collider. Color de pared al azar entre 4 y suelo de baldosa, moqueta o madera; la variante 2 lleva paredes sucias.
- **Escalera** contra la pared del fondo (la de enfrente de la puerta): rellano de 1.8 m arriba (`zt = fondo − 1.8`), tramo de `TrapStairRun` 3.6 m y 1.8 m de ancho. El forjado va en tres piezas alrededor del hueco; los peldaños se ven sin collider y se sube por una rampa invisible (`RampaEscalera`). Baranda fuera del hueco y otra cruzada al pie.
- **Planta baja**: salón (sofá, mesa baja pegada a él, tele) y cocina al fondo (mesa a 2.6 m de la pared: con menos no se llegaba al cajón). Variante 0: mesa de contar en el salón; 1: el jefe cuenta en la cocina; 2: colchones en la cocina.
- **Arriba**: tabique a media casa con un paso de 1.8 m en `X(0.25)` y dintel a `TrapLintel` 2.4 m; mesa de contar en `X(0.62)`, colchones, cómoda o caja fuerte, cajas (o caja de armas en nivel 3), agujero en la pared con escondite, grafitis y basura.
- **Puerta** (2026-12-03: con bisagras): nivel ≥ 2, `BreachDoor` con ventanilla, cerrojo, tranca y cámara; nivel 1, `HingedDoor` de contrachapado (`PuertaCasa`, en el vano), con pomos y un parche, sin llave. Las dos salen de `HingedLeaf`: un pivote `Bisagras` en el canto con tres pernios y la hoja `Hoja` (con `NavMeshObstacle` con carving solo la que se patea); el pivote lleva `NavMeshModifier.ignoreFromBuild`, para que la malla atraviese el vano. **Las bisagras van del lado de la pared cercana** (`hingeSide`, contrario a la escalera): abierta, la hoja queda contra la fachada y no barre al vendedor. Abren hacia dentro (`InwardSwing`: 95° la patada, 92° la de nivel 1). `MarkStatic` no marca nada bajo una `BreachDoor` ni una `HingedDoor`.
- **Puestos** (`PostAt`, `NpcSpot` sin civiles ni bandas) por orden: guardia en la puerta, vendedor, el del sofá, jefe (cocina o arriba), guardia arriba de la escalera, el que duerme, el de la cocina y guardia al pie. `TrapHouseMath.Occupants` dice cuántos se usan.
- Sitios que registrar (`LootAt` → `LootContainer`): bajo la escalera, sofá, mesa, nevera, cajón, caja fuerte o cómoda, cajas, colchón y escondite. Cada uno con su punto de las manos.
- Luces: bombillas desnudas a 1 m del techo (más altas se quemaba el techo en las capturas).
- Fuera: sitio de clientes (`SitioTrap_Clientes`, civiles) y la entrada. `IndoorVolume` del interior.

## Pisos trap (`TrapApartmentEntrance`, `BuildTrapFlat`)
- En el portal del bloque: `PortalPisoTrap` (un `Elevator`, «F: entrar en el bloque») que lleva con fundido al pasillo. Telefonillo roto.
- Los interiores van bajo `InterioresLejos` en (0, 0, −1100) (en −800 los cortaban las siluetas lejanas), en la capa `InteriorSinSol` (el sol no los ilumina), fuera de `Mundo` (se marcan estáticos a mano), uno cada 40 m en x.
- **Pasillo** (x −13…13, z −1.8…1.8: 3.6 m de ancho y 3 m de alto; antes 16 × 2 m, sin sitio para un tiroteo, 2026-12-01): puertas de vecinos (decorado), bici, cajas de mudanza, un carro y bolsas (cobertura), grafitis, fluorescentes y el `Elevator` de vuelta a la calle. La puerta del piso, en el centro de la pared norte: `BreachDoor` de 1.66 m con luz morada por debajo y cámara; abre 90° hacia dentro con las bisagras contra la pared oeste del pasillo en la distribución de pasillo (el primer vano empieza más lejos) y del lado de la cocina en la otra (no barre al guardia).
- **Piso** (x ±6.8, z 1.8…13.8, 3 m de alto; antes 9 × 8 m; la variante 1 sale en espejo). La distribución está escrita en las medidas viejas y `P` la lleva a las nuevas: lo que está a menos de 1 m de una pared se queda a esa distancia y lo de en medio se reparte. El suelo del piso empieza donde acaba el del pasillo (si se solapan, parpadean): salón con sofá, tele y mesa de contar; cocina con barra corta (z 2…3) y nevera; dormitorio con colchón, armario y caja fuerte; baño. Cobertura en el salón (cajas de género, sillón volcado) y mesa en la cocina. Ventanas falsas, 8 puestos y sitios que registrar.

## Estilos y distribuciones de los pisos (`PrototypeSceneBuilder.TrapFlats.cs`, 2026-12-02)
- **Estilo** según quién lo usa (`TrapFlatStyle`, `FlatStyleFor`: los tres pisos salen distintos): *almacén* (paredes sucias, pilas de cajas con collider, bolsas de deporte, calendario), *habitado* (pintura limpia, tarima, zapatero, planta, lámpara de pie, fotos, alfombra, ropa), *laboratorio* (pared blanca, mesas con cubetas, ventilador, plástico y papel de plata en las paredes, luz fría) y *okupa* (suelo levantado, ladrillo a la vista, humedad, saco de dormir, velas, escombros). Cambia pintura y suelo (`FlatStyleMats`), lo de las paredes y los muebles de los **sitios libres** que deja cada distribución (siempre contra la pared, para no cerrar pasos de la malla).
- **Distribución de pasillo** (`RailroadFlat`, el segundo piso, `FlatIsRailroad`): pasillo central de 2 m desde la puerta hasta la fachada y seis cuartos con vanos de 1.8 m: salón (sofá, mesa de contar, tele), cocina, trastero con estanterías, baño con bañera, dormitorio y el cuarto del jefe con la caja fuerte. 8 puestos (uno al fondo del pasillo y otro en el trastero) y los mismos tipos de sitios que registrar. El nodo del piso se llama `Piso_<estilo>[_Pasillo]` (las capturas lo leen).

## Perista y trasteros
- `BuildUnderworld` (después de `BuildExpressway`): el perista en la entrada del desguace (−181, 0, −334.6) con `BuyerCounter` (Fence) y `MapBlip`.
- `LobbyStorage` (desde `BuildLobby`): puerta de trasteros en la pared oeste del vestíbulo de T2 con el `Warehouse` y su `MapBlip`.

## Reglas para la malla de navegación
Agente de radio 0.5 y vóxel de 0.2: la malla se queda a unos 0.6 m de cada pared. Por eso, en interiores donde tienen que moverse NPC:
- vanos, escaleras y pasos de **1.7–1.8 m** de ancho y **2.4 m** de alto como mínimo;
- 1.8 m libres entre muebles por donde haya que pasar;
- una puerta exterior sin pasamanos estrechos ni escalones de 1.4 m.

`TrapHousePlayTests` comprueba en todas las casas y pisos que se llega por la malla a todos los sitios que se registran (a distancia de uso), que el jugador sube y baja la escalera y que la puerta se rompe.

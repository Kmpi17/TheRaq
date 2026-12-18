# GTAChiraq

Juego de mundo abierto 3D en tercera persona (género tipo GTA San Andreas), ambientado en el Southside de Chicago en los años 2010 y en la escena drill. Hecho con **Unity 6 LTS + URP**.

> Personajes y lugares **ficticios**, inspirados en la época. No se usan nombres ni parecidos de personas reales.

## Puesta en marcha

1. Instala Unity Hub y Unity 6 LTS.
2. En Hub, ve a **Add > Add project from disk** y elige esta carpeta.
3. Cuando el editor pregunte si quieres activar el nuevo sistema de input, di **Yes** (el editor se reinicia).
4. En el menú, pulsa **GTAChiraq > Construir escena prototipo** y luego **Play**. La escena (`Assets/_Project/Scenes/Prototype.unity`) **no está en el repositorio**: pesa más de 100 MB y se genera siempre desde el código, así que hay que construirla después de clonar y cada vez que cambie el generador.

| Acción | Teclado / ratón | Mando |
|---|---|---|
| Moverse / acelerar y girar | WASD o flechas | Stick izquierdo |
| Cámara | Ratón | Stick derecho |
| Esprintar (gasta energía) | Shift izquierdo | B / Círculo |
| Escalar, saltar una valla o cruzar un coche / freno de mano | Espacio | A / Cruz · RB |
| Cubrirse / salir de la cobertura | Q | RB |
| Agacharse / levantarse | C | Pulsar stick izquierdo |
| Apuntar (también desde el coche, por la ventanilla) | Clic derecho | LT |
| Pegar / disparar (en el coche: drive-by, a los lados y atrás) | Clic izquierdo | RT |
| Disparar a ciegas desde la cobertura (sin asomarse, mucha dispersión) | Clic izquierdo sin apuntar, cubierto | RT |
| Empujar o desarmar (sin arma, de cerca; quita la pistola a veces) | Clic derecho + clic izquierdo | LT + RT |
| Tirar la botella (con la botella en la mano) | Apuntar + clic izquierdo | LT + RT |
| Asesinato por la espalda (agachado, detrás de alguien que no te ha visto) | F | Y / Triángulo |
| Recargar | R | X / Cuadrado |
| Cambiar la cámara de hombro (a pie; en cobertura cambia sola hacia el borde) | X | Cruceta ↓ |
| Cambiar de emisora en el coche (tus temas, radio del barrio, apagada) | N | Cruceta ↓ |
| Cambiar de arma | Rueda del ratón | Cruceta ← → |
| Inventario (cámara lenta) | Tab | Select |
| Mapa grande (cámara lenta) | M | Cruceta ↑ |
| Subir o bajar del coche · grabar en el estudio · ascensor, armario y caja fuerte de casa · dormir y guardar en la cama · comprar en una tienda · reclutar a uno de tu bloque para tu crew · venderle al cliente que viene a tu esquina | F | Y / Triángulo |
| Registrar un cajón, colchón, armario o caja fuerte | Mantener F | Mantener Y / Triángulo |
| Patear una puerta atrancada (trap houses y pisos) | F (una patada por pulsación) | Y / Triángulo |
| Atracar a alguien (de frente y cerca; con la pistola, a punta de pistola) · coger lo que te da | F | Y / Triángulo |
| Móvil: encargos de Teddy, proveedor, crew, tus esquinas y mensajes | T | Start |
| Robar un coche aparcado (forzar la puerta) | Mantener F | Mantener Y / Triángulo |
| Atracar la tienda de licores (dentro) | Apuntar al dependiente con la pistola y no dejar de apuntarle | LT |
| Entregarse a la policía (cuando te dan el alto) | Quedarse quieto, sin el arma levantada | — |
| Soltar o recuperar el ratón | Esc / clic | — |
| Truco para probar: dinero infinito (sí / no; no se guarda) | F9 | — |

## Mundo

[`ESTRUCTURAS.md`](ESTRUCTURAS.md) es el índice del cuaderno del mundo: estilo, zonas, estructuras y todo lo que se ha pedido sobre cómo debe sentirse cada sitio. El contenido está separado por tema en [`docs/estructuras/`](docs/estructuras/), con una ficha por zona.

La documentación va **separada por tema**: los documentos grandes (`ESTRUCTURAS.md`, `NPCS.md`, `Editor/README.md`, `Scripts/Player/README.md`) son índices cortos que enlazan a un archivo por tema (`docs/…` o `Docs/` junto al README).

## NPC y facciones
Diseño, investigación y facciones en **[NPCS.md](NPCS.md)**; el código, en [`Scripts/NPC/`](Assets/_Project/Scripts/NPC/README.md). En resumen:
- **De día** hay civiles de todo tipo y pandilleros vendiendo o pasando el rato, y pocas incursiones de bloques rivales.
- **De noche** apenas hay civiles, las tiendas cierran salvo las de licores, y los pandilleros están más activos (venden más y hay más incursiones).
- **Con lluvia o nieve** pasa algo parecido: la gente se refugia, pero se mantienen las reglas del día o de la noche.
- **Esquinas y lugares habituales** para cada grupo, aunque se les puede encontrar por otras partes.

- **Facciones** (ficticias): el bloque del jugador es Ash Block, con Kessler Courts y Crestline como aliados; Dunmore y Larkin Street son enemigos (y aliados entre sí), y en el barrio norte Holloway y Merrin Court van por libre: enemigos de todos y entre ellos, con KINGSLEY PLAZA en disputa. El HUD dice en qué barrio estás.
- **Enemigos:** en su barrio, si te reconocen, primero te miran, luego te encaran y al final sacan el arma. Fuera de su barrio solo atacan en incursiones o si les provocas.
- **Aliados:** no te atacan (salvo que les dispares) y defienden su zona de los enemigos.
- **Incursiones:** de noche, a veces, 3 o 4 armados del barrio enemigo más cercano entran en el tuyo.
- **Policía** ([docs/npcs/policia.md](docs/npcs/policia.md), [`Scripts/Police/`](Assets/_Project/Scripts/Police/README.md)): búsqueda de 4 niveles (rombos en el HUD). Se entera por testigos (que llaman según el barrio: en tu bloque casi nadie) o por el detector de disparos; la primera patrulla tarda 20–40 s. Te dan el alto apuntándote: quieto, te detienen (pierdes armas y el 30 % del dinero); si corres, te persiguen a pie y en coche; si les disparas, disparan. Nivel 3 con unidad táctica, nivel 4 con helicóptero. Se escapa saliendo de la zona sin que te vean. Hay cacheos en las esquinas y las bandas se van cuando llega la policía.

Está hecho por fases: ya funcionan la vida del barrio (población por hora y tiempo, sitios habituales, tiendas que cierran), los territorios, el combate de los NPC (cobertura, moral, heridos que se arrastran o se rinden; [docs/npcs/combate.md](docs/npcs/combate.md)) y las incursiones. Capturas en `ingame/npc/`.

## Mapa del código

Todo lo propio está en `Assets/_Project/`. Cada carpeta tiene su propio README con los detalles. Fuera de Unity, `blender/personajes/` tiene los personajes 3D hechos en Blender (script que genera el `.blend` y exportador al juego, estilo `img/gang.png`; en el juego viste toda la ropa del catálogo, con peinado y cara por NPC y versión ligera de lejos: `PlayerOutfit.Skinned.cs`, `SkinnedLooks.cs`, `PrototypeSceneBuilder.SkinnedBody.cs`) → [README](blender/personajes/README.md). `blender/animaciones/` pasa animaciones entre Blender y el juego sobre el mismo esqueleto de 19 huesos (`clips_unity.py`; en Unity, `BlenderClipImport.cs` al hornear) → [README](blender/animaciones/README.md).

| Carpeta | Qué hay | README |
|---|---|---|
| `Scripts/Input/` | `GameInput`: todas las acciones de input, definidas en código | [→](Assets/_Project/Scripts/Input/README.md) |
| `Scripts/Player/` | `PlayerMovement` (con inercia, esprint con energía, agacharse con C y daño por caída), `PlayerVitals` (energía, regeneración, muerte y reaparición), `PlayerClimb` (escalar, sin salto), `PlayerCover` (cobertura), `PlayerHud`, `PlayerOutfit` y `Clothing` (ropa con textura, con gafas y cadena; pinta según `img/gang.png`), `PlayerAnimator` (clips de Mixamo horneados —`JointClip`, `ClipLocomotion`— sobre animación procedural: andar, correr, cojear, saltar, morir, agachado, cobertura, escalar, pistola, puñetazos; `HitReaction`, el respingo al recibir), `HandPoser` (dedos con blend shapes) y `ArmRig` (IK con la mano orientada al agarre, compartido con los NPC), `FootIk` (pies en el suelo) y `Footsteps` (pasos con sonido según la superficie); lógica pura en `MovementMath` y `ClimbMath` | [→](Assets/_Project/Scripts/Player/README.md) |
| `Scripts/Camera/` | `ThirdPersonCamera`: cámara orbital con colisión | [→](Assets/_Project/Scripts/Camera/README.md) |
| `Scripts/Vehicles/` | `VehicleController`: coche con WheelColliders, ayudas al giro tipo arcade (`VehicleMath`), sonido (motor, derrape, golpes, puertas, claxon con H), rompe lo rompible y atropella (el NPC sale volando según la velocidad; el coche no se para). `CarDamage`: bollos en la chapa y cristales rotos por choques y tiros (`CarDamageMath`). `CarRadio`: la radio con tus temas (N). `VehicleLock`: cerradura de los coches ajenos, que se fuerza para robarlos. `CarDoor`: la puerta del conductor (gira sobre la bisagra) y dónde están el tirador, la cerradura, el asiento y el volante |
| `Scripts/Destruction/` | Lo que un coche rompe: `BreakableFence` (vallas: abre un hueco y vuelan los trozos), `BreakableProp` (señales, farolas, semáforos, bocas de incendio con chorro, bancos), `Debris`, `BreakMath` (lógica pura) y `ProceduralMeshes` | [→](Assets/_Project/Scripts/Destruction/README.md) | [→](Assets/_Project/Scripts/Vehicles/README.md) |
| `Scripts/Interaction/` | `VehicleEntry`: subir y bajar del coche por etapas (andar a la puerta rodeando el coche, forzar la cerradura de los ajenos, abrir, sentarse, cerrar; bajar al revés). `HingedDoor` y `DoorMath`: puertas que giran sobre sus bisagras (trap houses de nivel 1). `Interactable` y `PlayerInteractor`: lo que se usa con F a pie y los viajes en ascensor con fundido | [→](Assets/_Project/Scripts/Interaction/README.md) |
| `Scripts/Home/` | Casa del jugador: `Elevator` (ascensor del portal de T2 al piso y vuelta), `Wardrobe` (armario: cambiarse de ropa), `SafeBox` y `Stash` (caja fuerte para dinero, armas y objetos), `Bed` y `SaveGame` (dormir en la cama guarda dinero, inventario, hora y día) | [→](Assets/_Project/Scripts/Home/README.md) |
| `Scripts/World/` | `WeatherSystem`, `DayCycleMath`, `WeatherMath` y `NightLight`: día de 20 min, noche con farolas, lluvia y nieve al azar y cielo gris. `ElevatedTrain` y `TrainMotion`: tren elevado decorativo que circula por la avenida. `HighwayCar` y `HighwayLoop`: tráfico decorativo de las autopistas hundidas (en la del este, con colisión y frenando si hay algo delante). `TrafficLight` y `TrafficSignalMath`: semáforos de los cruces de las calles grandes. `FreightTrain` y `FreightRun`: tren de mercancías que cruza el polígono del sur. `LevelCrossing`: pasos a nivel que se cierran (luces, campana y barreras). `GameLayers`, `SolidVisual`, `NoClimb`, `NoCover`: capas y marcas de obstáculos para escalar y cubrirse | [→](Assets/_Project/Scripts/World/README.md) |
| `Scripts/Traffic/` | Tráfico de la ciudad: `TrafficNetwork` (red de calles con semáforos, STOP y callejones), `TrafficCar` (coches que paran en rojo y en los STOP, giran, frenan ante lo que tienen delante, pitan, huyen de los tiros y se quedan con los intermitentes si los embistes; parados se pueden asaltar sacando al conductor; también el autobús de la línea 52), `TrafficPopulation` (saca y quita coches según la hora). Lógica pura: `TrafficMath` | [→](Assets/_Project/Scripts/Traffic/README.md) |
| `Scripts/Combat/` | `Health` (vida, chaleco y heridas de cualquier cosa herible: sangrado, cojera, brazo), `BloodFx` (sangre), `ArmorVisual` (chaleco visible), `WeaponModels` (qué modelo de arma se ve; los modelos salen de Blender), `WeaponHold` (cómo se coge y se apunta cada arma), `PlayerCombat` (puños con combo y armas: apuntar, dispersión, retroceso, recarga, automáticas y perdigones), `TrainingDummy` (dianas), `ProceduralSfx` (sonidos provisionales). Lógica pura: `HealthPool`, `StaminaPool`, `CombatMath`, `WeaponParts` (piezas de las armas y sus efectos) y `DamageModel` (daño por zonas: cabeza, tronco, brazos y piernas) | [→](Assets/_Project/Scripts/Combat/README.md) |
| `Scripts/Inventory/` | `Inventory` (casillas, lógica pura), `ItemCatalog` (objetos en código), `PlayerInventory` (dinero, arma equipada por casilla y panel con Tab), `WeaponState` (datos de cada arma: piezas, acabado, suciedad, balas), `ItemPickup` (objetos en el suelo) | [→](Assets/_Project/Scripts/Inventory/README.md) |
| `Scripts/Police/` | `WantedSystem` (búsqueda de 4 niveles con fases investigar → persecución → búsqueda, avisos de testigos y del detector de disparos, patrullas, helicóptero, detención y cárcel, cacheos), `PoliceCar` (patrulla que conduce sola, aparca y baja a los agentes), `PolicePath` (camino por la red de calles), `PoliceHelicopter`. Lógica pura: `PoliceMath`. Los agentes son NPC (`NpcBrain.Police.cs`) | [→](Assets/_Project/Scripts/Police/README.md) |
| `Scripts/NPC/` | `NpcPopulation` (aparece y quita gente alrededor del jugador según la hora y el tiempo, y lanza las incursiones), `NpcBrain` (cabeza de cada NPC: sitios, huir, sospechar, encarar; pelear en `NpcBrain.Fight.cs`: cobertura, supresión, moral, rendirse, derribado), `NpcAnimator` (animación procedural con el cuerpo del jugador), `NpcSpot` (sitios inteligentes), `ShopHours` (horario de los locales), `NpcAlerts` (disparos y golpes que se oyen; con silenciador, poco), personalidad y reacción a que le apunten (`NpcPersonality`, `NpcBrain.Threat.cs`, 2026-12-02). Lógica pura: `FactionCatalog` (facciones, relaciones, territorios y ropa), `NpcMath` y `PersonalityMath` | [→](Assets/_Project/Scripts/NPC/README.md) |
| `Scripts/Gunsmith/` | Armero y mesa de trabajo (2026-12-06): `GunsmithBench` (panel para montar piezas y acabados y limpiar), lógica pura en `GunsmithMath`; el armero está en el sótano de una casa del oeste lejano (`PrototypeSceneBuilder.Gunsmith.cs`, abre de 14:00 a 4:00, se defiende con `NpcBrain.Gunsmith.cs`) | [→](Assets/_Project/Scripts/Gunsmith/README.md) |
| `Scripts/Shops/` | `ShopCatalog` (qué vende cada local, precios, lo que paga la casa de empeños; lógica pura), `ShopCounter` (mostrador dentro de la tienda: comprar con F, vender en la de empeños; cierra de noche y no atiende si te busca la policía), `ShopInterior` (interior y dependiente) y `ShopRobbery` (atraco a la tienda de licores, con `RobberyMath`) | [→](Assets/_Project/Scripts/Shops/README.md) |
| `Scripts/Missions/` | Encargos de Teddy (se piden en el móvil del jugador, T): `MissionCatalog` (misiones y pasos), `MissionRunner` (paso actual, objetivo en el mapa, pago y fama) | [→](Assets/_Project/Scripts/Missions/README.md) |
| `Scripts/Street/` | La calle: `TurfSystem` (esquinas de venta: tomarlas echando a la banda y aguantando 45 s, ataques a las tuyas), `CornerDealing` y `DealOffer` (vender hierba y pastillas en tus esquinas, con riesgo de policía y rivales), `PlayerCrew` y `CrewRecruit` (hasta 3 de tu bloque que te siguen y pelean). Lógica pura: `StreetMath` | [→](Assets/_Project/Scripts/Street/README.md) |
| `Scripts/Phone/` | `PlayerPhone`: el móvil del jugador (T): Teddy (misiones), el proveedor, la crew, las esquinas y los mensajes | [→](Assets/_Project/Scripts/Phone/README.md) |
| `Scripts/Map/` | `Minimap` (solo el mapa grande con M, con zoom y arrastre, nombres de calles, territorios, tiendas, casa, misión, policía y la marca del jugador con su ruta por las calles; sin radar en pantalla desde 2026-11-28), `MapBlip` (marcas fijas), `MapMath` y `RouteMath` (lógica pura; ruta más corta) | [→](Assets/_Project/Scripts/Map/README.md) |
| `Scripts/Music/` | `RecordingStudio`: micro del estudio casero (se graba pulsando F a tiempo sobre un beat drill generado en código). `StudioSession` y `MusicCareer`: sesión de grabación y progresión musical (temas, fama, rangos y regalías diarias), en lógica pura. `StreetFame`: la gente te reconoce por la calle según el rango | [→](Assets/_Project/Scripts/Music/README.md) |
| `Scripts/TrapHouses/` | Trap houses y pisos trap (2026-12-01): `TrapHouse` (estados, gente dentro, vigilancia gradual sin salir a la puerta, saqueo y recuperación), `BreachDoor` (puerta atrancada que a patadas acaba girando de golpe sobre sus bisagras), `TrapFlat` (tipo y planta de cada piso), `WorkRound` (recorrido de los que trabajan en un piso). Lógica pura: `TrapHouseMath` | [→](Assets/_Project/Scripts/TrapHouses/README.md) |
| `Scripts/Loot/` | Registrar (2026-12-01): `LootContainer` (mantener F en cajones, colchones, cajas fuertes…), `LootBox` (panel de botín, también de cuerpos y atracos), `PlayerSearch`. Lógica pura: `LootTables` (también piezas de armas en las trap houses y el botín de cada tipo de piso trap) | [→](Assets/_Project/Scripts/Loot/README.md) |
| `Scripts/Economy/` | Economía (2026-12-01): `BuyerCounter` (el perista, con regateo), `Warehouse` (almacén del jugador por categorías, con venta por mensajero). Lógica pura: `MarketMath` (un arma vale con sus piezas y su metal) | [→](Assets/_Project/Scripts/Economy/README.md) |
| `Scripts/Robbery/` | Atracos por la calle (2026-12-01): `MugTarget` y `MugLoot`. Lógica pura: `MuggingMath`. El NPC en `NpcBrain.Mugging.cs`; la reputación en `Street/StreetRep` | [→](Assets/_Project/Scripts/Robbery/README.md) |
| `Scripts/UI/` | Interfaz: `UiKit` y sus piezas (uGUI + TextMeshPro en código), menú principal, pausa, HUD, inventario y tiendas; `UiTheme` para los paneles OnGUI; `GameSettings` | [→](Assets/_Project/Scripts/UI/README.md) |
| `Editor/` | `PrototypeSceneBuilder` (clase `partial`, un archivo por zona; ver *Zonas del mundo*): genera la escena prototipo, el URP y los materiales. `PrototypeSceneBuilder.Body.cs`: cuerpo del jugador (piezas de anillos facetados con ropa y cara pintadas). `ProceduralTextures`: texturas generadas en código. `IngameScreenshots`: capturas de cada zona en `ingame/` | [→](Assets/_Project/Editor/README.md) |
| `mapa/` (raíz) | `mapa.png`: plano cenital del mundo con coordenadas, que sirve de referencia para modificarlo. `generar_mapa.py` lo regenera (Python + Pillow) y copia las medidas del generador. Las casas las lee de `edificios_casas.json`, que Unity escribe al construir la escena | [→](ESTRUCTURAS.md) |
| `Tests/` | Tests EditMode y PlayMode | [→](Assets/_Project/Tests/README.md) |
| `ingame/` (raíz) | Capturas de cada zona, versionadas: `ingame/<elemento>/vNN_<cambio>/` con un `cambio.txt`. `ingame/personaje/`: el modelo; `ingame/animaciones/`: hojas de fotogramas del grabador de animaciones (`AnimationCapturePlayTests`) | [→](Assets/_Project/Editor/README.md) |
| `img/` (raíz) | Imágenes de referencia (`estructures/`) y capturas de bugs (`estrcuturebugs/`) | [→](ESTRUCTURAS.md) |
| `Scenes/`, `Materials/`, `Textures/`, `Settings/` | Los crea el generador; no se editan a mano | — |

## Zonas del mundo

La escena se construye desde el menú **GTAChiraq > Construir escena prototipo**. Cada zona está en su archivo de `Assets/_Project/Editor/` (el plano completo, en [`mapa/mapa.png`](mapa/mapa.png)):

| Zona | Archivo | Qué hay |
|---|---|---|
| Calles grandes | `PrototypeSceneBuilder.cs`, `.MainRoads.cs` | Calles de 14 m en z = ±80 y x = ±110, con textura gastada, cruces con stop y paso de cebra, alcantarillas, sumideros y nieve |
| Tráfico, tren de mercancías y ambiente | `.Traffic.cs`, `.Freight.cs`, `.Ambient.cs` | Coches que circulan por todas las calles rectas y la curva, autobús 52 con cuatro paradas, tren de mercancías con pasos a nivel que se cierran, vapor de alcantarillas y humo de chimeneas |
| Manzana central | `.Towers.cs` | 3 torres, casas adosadas, patios y 3 aparcamientos |
| Interiores con gente | `.ShopInteriors.cs`, `.ShopRooms.cs` (salas de Blender, `blender/tiendas/`), `.Interiors.cs` | Tiendas con dependiente, barbería (sillones, espejo, espera), bar «LOUNGE» del oeste lejano (barra, billar, gramola) y unas pocas casas de vecinos abiertas (salón y cocina) |
| Casa del jugador | `.Apartment.cs` | Vestíbulo dentro de T2 con ascensor al piso de la planta 14 (ventanas reales a la ciudad): salón, cocina, cama, armario y caja fuerte |
| Barrio de viviendas | `PrototypeSceneBuilder.cs`, `.StreetProps.cs`, `.Vegetation.cs` | Bloques y torres de ladrillo, cancha, plaza, parada de bus y detalle callejero |
| Barrio de casas (este y copia oeste) | `.Houses.cs` | Casas bajas, greystones y apartamentos de 3 pisos con callejones, garajes, porches traseros y solares |
| Ampliación oeste y norte | `.HousesWestExt.cs`, `.HousesNorth.cs` | Más barrio de casas hasta la calle x = −110 y hasta el borde norte |
| Oeste lejano | `.FarWest.cs` | Barrio de casas con gasolinera, negocios, cancha y descampado |
| Polígono industrial del sur | `.South.cs`, `.SouthBuildings.cs` | Fábrica abandonada con chimenea de 45 m y apartadero, desguace, cocheras de autobuses escolares, taller, almacén con muelles, parque de tubos, frigorífico y montón de sal, vía de mercancías con pasos a nivel, calle curva, estación sur del elevado, canal con puente levadizo y la otra orilla |
| Zona este y autopista | `.East.cs`, `.EastBuildings.cs`, `.Expressway.cs`, `.Skyway.cs` | Cinco calles nuevas, autopista hundida S KINCAID EXPWY con dos enlaces (Kessler y medio en Gantry), talud de césped con valla, viaducto elevado HARBOR SKYWAY cortado por obras, puentes y túneles (con tráfico de la ciudad en el carril derecho y las rampas), casas y bloques, centro comercial EASTGATE, nave logística, parque con lago helado y pared antirruido en el borde |
| Barrio norte | `.North.cs`, `.NorthBuildings.cs` | Bulevar con mediana, calle en diagonal, calle sin salida con rotonda, mini centro comercial, tiendas sueltas, edificio en cuña, parque, bloque con patio, torre suelta, iglesia y terraplén del tren de mercancías con pasos inferiores y horizonte |
| Autopista hundida | `.Highway.cs` | Trinchera de 7 m en el borde oeste (x −300…−275) con puentes en z = ±80, túnel al norte y tráfico |
| Instituto | `.School.cs` | Edificio de 3 plantas, ala, gimnasio, campo de fútbol americano con pista y gradas, aparcamiento y autobuses |
| Negocios | `.Shops.cs` | Locales sueltos con letreros genéricos frente a la calle norte |
| Tren elevado | `.Train.cs` | Vía elevada sobre la avenida, estación y trenes que circulan |
| Cocheras | `.RailYard.cs` | Playa de vías girada 15° al sur del inicio: rampa recta desde el elevado, bucle, escalera de agujas, 12 vías y nave, trenes aparcados, contenedores, valla con lona y concertina |
| Coches | `.Cars.cs` | Modelos low-poly para los aparcados, el que se conduce y el abandonado |

## Capturas y plano

Con el editor **cerrado** (Unity no deja abrir el proyecto dos veces):

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
# Regenera la escena y captura los elementos indicados (sin -capturar, todos) en una versión nueva
& $unity -batchmode -projectPath . -executeMethod GTAChiraq.Editor.IngameScreenshots.BuildAndCapture -capturar oeste_lejano,calles_grandes -cambio "lo que cambió" -quit -logFile capturas.log
```

Con el editor abierto: **GTAChiraq > Capturas in-game (todas)**. El plano se regenera con `python mapa/generar_mapa.py` (necesita Pillow) después de construir la escena, porque las casas salen de `mapa/edificios_casas.json`.

## Flujo en tiempo de juego

```
GameInput.Actions (singleton)
   ├─► PlayerMovement ──► CharacterController      (a pie; Locked = otra habilidad manda; C agacha: más bajo y lento)
   │      ├─ PlayerClimb (Espacio): toma el control y recorre el obstáculo
   │      ├─ PlayerCover (Q): toma el control y se mueve pegado a la pared
   │      └─ PlayerVitals: energía; al morir bloquea y reaparece
   ├─► PlayerCombat ──► Health de lo que golpea    (puños / pistola de PlayerInventory)
   │      └─ NpcAlerts.Gunshot / Hit: los NPC lo oyen (civiles huyen, grupos responden)
   │      └─ ThirdPersonCamera.SetAiming / AddRecoil / AimRay
   ├─► PlayerInventory (Tab, rueda) ──► GameUi.MenuOpen bloquea el resto
   ├─► ThirdPersonCamera ──► sigue a su target     (jugador o coche)
   ├─► VehicleController ──► WheelColliders        (solo si HasDriver)
   ├─► PlayerInteractor (F a pie): ascensor (fundido y teletransporte), armario, caja fuerte
   └─► VehicleEntry (F, si no hay nada de lo anterior a mano)
          ├─ anda a la puerta del conductor (CarDoor), rodeando el coche si hace falta
          ├─ coche ajeno (VehicleLock): mantener F para forzar la cerradura
          ├─ entrar: abre, se mete, se sienta (emparentado, sin cápsula), cierra;
          │          SetDriver(true), cámara en modo Vehicle
          └─ salir:  abre, sale, se levanta, cierra de un empujón;
                     control a pie y cámara en modo OnFoot

NpcPopulation (cada 1 s, según WeatherSystem: hora, lluvia, nieve)
   ├─ saca civiles y grupos fuera de la vista en NpcSpot y quita los lejanos
   ├─ cada minuto tira la incursión (si estás en un barrio de tu bando)
   └─► NpcBrain (cada 0.2 s) ──► NavMeshAgent       (sitio → quedarse → otro sitio)
          ├─ oye NpcAlerts: civil huye; grupo responde o ayuda a su bando
          ├─ enemigo que te ve en su barrio: mirar → encarar → disparar
          └─► NpcAnimator (pose según lo que hace) y Health
```

## Assemblies

| asmdef | Ruta | Depende de |
|---|---|---|
| `GTAChiraq.Runtime` | `Scripts/` | Unity.InputSystem |
| `GTAChiraq.Editor` | `Editor/` (solo editor) | Runtime, URP Runtime, SRP Core, AI Navigation |
| `GTAChiraq.Tests.EditMode` | `Tests/EditMode/` | Runtime, NUnit |
| `GTAChiraq.Tests.PlayMode` | `Tests/PlayMode/` | Runtime, InputSystem (+TestFramework), AI Navigation, NUnit |

## Tests

Desde el editor: **Window > General > Test Runner**. Para lanzarlos desde la terminal, mira `CLAUDE.md` o [Tests/README](Assets/_Project/Tests/README.md).

## Estado

Hecho (prototipo, hito 1):
- Movimiento a pie, cámara, conducción y subir y bajar del coche.
- Mundo de unos 600 × 400 m con las zonas de *Zonas del mundo*: manzana central, barrio de viviendas, barrios de casas con sus ampliaciones, oeste lejano con gasolinera, negocios, autopista hundida, instituto, tren elevado con estación y calles grandes texturizadas.
- Texturas generadas en código (ladrillo con ventanas, asfalto, aceras, césped seco, letreros) y detalle callejero (vallas, canchas, basura, grafitis, nieve, coches aparcados).

Pendiente:
- NPCs con modelo y animación (el jugador ya tiene cuerpo articulado, ropa con textura y animación procedural básica).
- Armas y combate.
- Misiones.
- HUD.
- Ajustar la estética con las referencias visuales.

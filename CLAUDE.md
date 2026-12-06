Mandatory rules, owned and refreshed by orion (never edit the copy): @.claude/orion/BASE_CLAUDE.md

# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Proyecto

Juego de mundo abierto 3D en tercera persona (género tipo GTA San Andreas), ambientado en el Southside de Chicago en los años 2010 y en la escena drill. Motor: **Unity 6 (LTS) + URP**. El usuario habla español: código y comentarios en español donde ya lo estén, identificadores en inglés.

Contenido: personajes y lugares **ficticios** inspirados en la época. No se usan nombres, caras ni parecidos de raperos o personas reales (sobre todo fallecidos o víctimas reales), ni nombres reales de calles o bloques si identifican hechos reales. Tampoco se recrean assets, personajes ni mapas de GTA.

Estética por defecto: low-poly con aire de PS2, invierno de Chicago (cielo gris, niebla, nieve sucia, farolas de sodio naranjas). La paleta y los colores están en `Assets/_Project/Editor/PrototypeSceneBuilder.cs`.

## Mundo: `ESTRUCTURAS.md`

`ESTRUCTURAS.md` (en la raíz) es el índice del cuaderno del mundo: estilo, zonas, edificios, props y lo que el usuario pide sobre cómo debe sentirse cada sitio. El contenido está en `docs/estructuras/` (`reglas.md`, `mapa.md`, `referencias.md`, `catalogo.md`, `peticiones.md`, `pendiente.md` y una ficha por zona en `zonas/`). Cada vez que el usuario diga algo del mundo (una petición, una queja, una preferencia de estilo) o se añada o cambie una zona o estructura, **anótalo ahí**: actualiza la ficha o el archivo que toque y añade una línea con fecha en el último archivo de `docs/estructuras/peticiones/` (el índice es `peticiones.md`).

**Regla obligatoria (petición del usuario):** siempre que se hable de estructuras (edificios, zonas, calles, props, el mapa), aunque sea solo una pregunta, **lee antes** los `.md` relacionados para tener el contexto: como mínimo el índice `ESTRUCTURAS.md`, `docs/estructuras/reglas.md`, la ficha de la zona en `docs/estructuras/zonas/` y su archivo en `Assets/_Project/Editor/Docs/` (cómo se genera en código; índice en `Assets/_Project/Editor/README.md`), y el README de cualquier otra carpeta que toque. **Mira el plano actual `mapa/mapa.png`** (vista cenital con coordenadas; es la referencia para decidir dónde va cada cambio) y **las imágenes de referencia de `img/estructures/`** (y `img/`). Las `.jfif` hay que copiarlas como `.jpg` al scratchpad, y las `.webp` convertirlas a `.png` con Pillow, para poder verlas; si hay alguna que no esté en `docs/estructuras/referencias.md`, añádela con lo que se toma de ella. Si de la conversación sale una **regla nueva** (de estilo, de diseño o de forma de trabajar), escríbela en `docs/estructuras/reglas.md` (o aquí, en `CLAUDE.md`, si es una regla de forma de trabajar) y en el README afectado si cambia cómo está hecho algo.

**Capturas de fallos:** el usuario deja capturas de bugs de estructuras en `img/estrcuturebugs/`. Al arreglarlos, busca el mismo fallo en el resto de edificios y apunta la regla que salga en `docs/estructuras/reglas.md`.

**Plano del mapa:** cada vez que cambie la disposición del mundo (edificios, calles, zonas o props fijos), actualiza las constantes de `mapa/generar_mapa.py` para que coincidan con `PrototypeSceneBuilder*.cs`, regenera la imagen con `python mapa/generar_mapa.py` y mírala antes de dar el trabajo por terminado. Las casas del barrio de casas salen de `mapa/edificios_casas.json`, que se escribe al construir la escena en Unity: después de regenerar la escena, vuelve a ejecutar el script.

## Planes por fases (regla del usuario, 2026-12-03)

Cuando el usuario da un plan en fases (el de 2026-12-03 está en `docs/estructuras/pendiente.md`), se hace **una fase cada vez**: al terminarla, se comprueba que funciona y que no se ha roto nada (tests, capturas, grabaciones), se arregla lo que se haya roto y se da un informe corto (qué se ha hecho, qué archivos, problemas encontrados, qué queda y cómo probarlo en Unity). Luego **se para y se espera su OK explícito** para empezar la siguiente, aunque quede trabajo pendiente. Dentro de la fase se decide solo lo técnico.

## Documentación separada por tema (regla del usuario, 2026-11-16)

Ningún `.md` crece sin límite, para que el contexto se recupere rápido leyendo solo lo que hace falta. Cada documento grande es un **índice corto** (qué hay y cuándo leer cada parte) más **un archivo por tema** en una carpeta al lado:
- `ESTRUCTURAS.md` → `docs/estructuras/` (y `zonas/`, una ficha por zona).
- `NPCS.md` → `docs/npcs/` (`peticiones`, `investigacion`, `diseno`, `facciones`).
- `Assets/_Project/Editor/README.md` → `Assets/_Project/Editor/Docs/` (uno por `PrototypeSceneBuilder.*.cs`).
- `Scripts/Player/README.md` → `Scripts/Player/Docs/`.

Lee el índice y luego solo los archivos del tema. Lo nuevo va al archivo del tema (o a uno nuevo, enlazado desde su índice), nunca al índice. Cuando un `.md` pase de unas 200 líneas o 20 KB, o mezcle temas que se consultan por separado, pártelo igual (en otra carpeta de `Scripts/`, con `Docs/` al lado de su README). Los `.md` dentro de `Assets/` llevan su `.meta` (lo crea Unity); se versionan los dos.

## Estructura y arquitectura

**Para ubicarte rápido, lee primero los README.** `README.md` en la raíz tiene el mapa del código y el flujo en tiempo de juego. Cada carpeta de `Assets/_Project/` (Scripts/<Sistema>/, Editor/, Tests/) tiene su `README.md` con la API, los parámetros y las limitaciones. **Si cambias o añades una implementación, actualiza el README de esa carpeta y la tabla del README raíz.**

Todo el código propio está en `Assets/_Project/`, en el namespace `GTAChiraq`, con assembly definitions:
- `Scripts/` → `GTAChiraq.Runtime` (depende de `Unity.InputSystem`). Hay una subcarpeta por sistema (`Player/`, `Camera/`, `Vehicles/`, `Interaction/`, `Input/`, `World/`).
- `Editor/` → `GTAChiraq.Editor`, herramientas de editor.
- `Tests/EditMode/`, `Tests/PlayMode/` → asmdefs de test.

Piezas clave y cómo encajan:
- **Input**: `GameInput` define todas las acciones en código (no hay `.inputactions`). Se accede siempre con `GameInput.Actions`, un singleton perezoso. `GameInput.Reset()` lo destruye; los tests PlayMode con `InputTestFixture` deben llamarlo en Setup y en TearDown.
- **A pie**: `PlayerMovement` (CharacterController, movimiento relativo al yaw de la cámara, con inercia y esprint que gasta energía). No hay salto: Espacio es `Climb` (`PlayerClimb`). Alt mantenido anda despacio (`GameInput.WalkHeld`). C agacha (`PlayerMovement.Crouching`: CharacterController más bajo, más lento, mejor puntería; escalar, morir y el coche lo ponen de pie con `ForceStand`). Las habilidades que toman el control (escalar, cobertura `PlayerCover`, muerte en `PlayerVitals`) ponen `PlayerMovement.Locked`. La matemática pura está en `MovementMath`/`ClimbMath`, para testearla en EditMode. El modelo del jugador es de piezas con articulaciones (`BuildPlayerBody`) y lo anima `PlayerAnimator` en código (sin Animator): clips de Mixamo de `Assets/animations/` horneados a `JointClip` (`Resources/Animaciones`, *GTAChiraq > Hornear animaciones*, `AnimationBaker`) y mezclados con `ClipLocomotion` sobre la animación procedural (ciclo de paso e IK de brazo en `AnimationMath`). Los NPC usan lo mismo en `NpcAnimator`. Si cambian las posiciones de las articulaciones, cambia también el esqueleto de `AnimationBaker` y vuelve a hornear. Si cambias los nombres de las piezas o articulaciones, cambia también `PlayerAnimator` y `PlayerOutfit`, que las buscan por nombre. Las manos tienen dedos con blend shapes (`HandPoser`) y el IK de brazo es `ArmRig` (la palma al mango, mano orientada); toda arma nueva necesita su agarre en `WeaponModels.GripPose`/`SupportPose` (ver `Scripts/Player/Docs/manos.md`). Los pies se apoyan en el suelo con `FootIk` y suenan con `Footsteps`, según el material de lo pisado (`Scripts/Player/Docs/pies-y-pasos.md`): un material de suelo nuevo que no sea de acera necesita su palabra en `Footsteps.SurfaceFor`.
- **Combate e inventario**: `Health` en todo lo que se puede herir (el daño busca `GetComponentInParent<Health>()`). El daño es **por zonas** para todos los personajes (`DamageModel`, regla del usuario): la zona la saca `Health.ZoneAt` del punto de impacto y los huesos del modelo; una bala en la cabeza mata, dos en el pecho matan y en brazos y piernas hacen falta seis con la 9 mm. El daño de un arma es el de una bala en el pecho; el chaleco solo protege el tronco. Ningún disparo nuevo debe multiplicar por su cuenta según el collider. El arma del jugador no atraviesa paredes: si no hay sitio delante (`PlayerCombat.WeaponObstruction`), se recoge y no dispara. Las balas dejan heridas (`Health.Wounds`: sangrado, cojera, brazo; se curan con venda o botiquín) y sangre (`BloodFx`); todo disparo nuevo debe pasar por `Health.TakeDamage` con `DamageKind.Bullet` y el punto de impacto, y avisar a `NpcAlerts.Bullet` (supresión de los NPC). Las armas automáticas (`ItemDef.Automatic`) y de perdigones (`Pellets`) van en `ItemCatalog`; los NPC pelean en `NpcBrain.Fight.cs` (diseño en `docs/npcs/combate.md`). `PlayerCombat` pega o dispara según el arma equipada en `PlayerInventory` (también desde el coche: drive-by por la ventanilla, nunca hacia delante); los objetos y armas se definen en código en `ItemCatalog`. `GameUi.MenuOpen` (inventario abierto) bloquea movimiento, cámara y combate. Esc abre el menú de pausa con las opciones (`PauseMenu`, `GameSettings`, `Scripts/UI/`) si no hay otro menú abierto; la cámara lee de ahí la sensibilidad, la inversión y el campo de visión. Solo se escala o se cubre tras lo que se ve (`SolidVisual.IsVisible`: Renderer o `SolidVisual`; los colliders invisibles son límites) y no lleva `NoClimb`. No se cubre tras lo que se ve a través (material con recorte por alfa o `NoCover`). Los coches se cruzan por encima (`ClimbKind.SlideOver`).
- **Coches**: `VehicleController` (Rigidbody + WheelColliders, tracción trasera). Solo lee input si `HasDriver`; sin conductor queda frenado y, quieto 1.5 s, se aparca (`Parked`: cinemático, sin WheelColliders ni trabajo por fotograma; rendimiento). Lo que mueva un coche por la física sin conducirlo llama antes a `Wake()`. Usa `Rigidbody.linearVelocity` (API de Unity 6). Todos los aparcados son conducibles (`MakeDrivable`) y llevan `VehicleLock`: se roban manteniendo F para forzar la puerta. Van en la capa 6 (`Vehiculo`, `GameLayers`), con `SolidVisual` en la raíz para que sus colliders cuenten como visibles al escalar y cubrirse.
- **Conducción y destrucción**: `VehicleController` lleva ayudas tipo arcade (volante suavizado, agarre, ayuda al giro limitada a 1.4 g, barras estabilizadoras; números en `VehicleMath`) y sonido. Al chocar rompe lo que lleve `Breakable` (`Scripts/Destruction/`): `BreakableFence` en cada panel de `FenceSegment` (salvo en el borde del mundo) y `BreakableProp` en la raíz del mobiliario (farolas, semáforos, señales, bocas de incendio, bancos, paradas). Lo que lleve `BreakableProp` queda fuera del static batching (`MarkStatic`); todo mobiliario nuevo que se pueda tumbar debe llevarlo.
- **Subir y bajar del coche**: `VehicleEntry` va en el jugador. Al entrar, emparenta el jugador al coche y desactiva su CharacterController, PlayerMovement y renderers (el GameObject sigue activo para poder leer F y salir). Además cambia la cámara a modo vehículo.
- **Lo que se usa con F a pie**: `Interactable` + `PlayerInteractor` (en el jugador). Con uno a mano, F es para él y no para el coche. La casa del jugador (`Scripts/Home/`): vestíbulo dentro de T2 (portal abierto) con un ascensor que sube con fundido al piso de la última planta, con ventanas reales a la ciudad (`PrototypeSceneBuilder.Apartment.cs`; la torre se construye hueca con `TowerOpenings`), con armario (`Wardrobe`, ropa de `Clothing.cs`/`PlayerOutfit`) y caja fuerte (`SafeBox`). Los paneles derivan de `MenuInteractable` y usan `GameUi.MenuOpen`. La cama (`Bed`) guarda la partida (`SaveGame`, PlayerPrefs `partida`: dinero, inventario, cargadores, hora, día); los tests la apagan con `SaveGame.Disabled` (`PlayModeSetup`) y `-runTests`, y ningún test nuevo debe saltárselo. Lo mismo las opciones (`GameSettings.Disabled`).
- **Cámara**: `ThirdPersonCamera` es una órbita propia (no Cinemachine) con perfiles a pie y en vehículo, y colisión por SphereCast. Abre el campo de visión con la velocidad, se mece al esprintar y se sacude con `ThirdPersonCamera.Shake` (disparos, balazos recibidos, choques). La mira (`AimRay`) va sin la sacudida. Ignora la capa 2 (`Ignore Raycast`, el jugador) y la 6 (`Vehiculo`, los coches).
- **Hora y tiempo**: `WeatherSystem` (objeto `Tiempo`, `Scripts/World/`) lleva un día de 20 min, lluvia y nieve al azar y el cielo gris (shader `GTAChiraq/CieloGris`); la lógica pura está en `DayCycleMath`/`WeatherMath`. A mediodía en seco reproduce la luz original. Las luces de calle llevan `NightLight` (apagadas de día); toda luz de calle nueva debe llevarlo. El renderer es Forward+ para que las farolas iluminen las aceras largas. Las capturas salen a mediodía, salvo el elemento `tiempo`.
- **NPC y facciones** (`Scripts/NPC/`): `NpcPopulation` saca y quita gente alrededor del jugador según la hora y el tiempo y lanza incursiones; cada NPC es un clon de `PlantillaNPC` (cuerpo del jugador, capa 7 `Personaje`) con `NpcBrain` (NavMeshAgent), `NpcAnimator` y `PlayerOutfit.Wear`. Los sitios (`NpcSpot`) y el horario de los locales (`ShopHours`) los pone el generador (`PrototypeSceneBuilder.Npc.cs`), que también hace la malla de navegación. Facciones y territorios en `FactionCatalog`; la lógica pura en `NpcMath`. El diseño, las reglas del usuario y las facciones están en `NPCS.md`: léelo antes de tocar NPC y apunta ahí lo que pida el usuario sobre ellos. Todo disparo o golpe nuevo debe avisar a `NpcAlerts`. Los muertos dejan el cuerpo con lo que llevaban (`CorpseLoot`, se registra con F; nada al suelo). Cada NPC tiene personalidad (`NpcPersonality`, `PersonalityMath`) y reacciona a que le apunten (`NpcBrain.Threat.cs`): **un desarmado nunca ataca porque le apunten** (regla del usuario, 2026-12-02). Los de las trap houses **no salen de la casa** a por ti: vigilan, investigan de uno en uno o dos y pelean dentro (`NpcBrain.TrapHouse.cs`, correa de 3 m). Diseño en `docs/npcs/reacciones.md`.
- **Tiendas y mapa** (`Scripts/Shops/`, `Scripts/Map/`; generado en `ShopCounterAt` de `PrototypeSceneBuilder.Npc.cs` y en `PrototypeSceneBuilder.Minimap.cs`): los locales que venden tienen **interior** (`PrototypeSceneBuilder.ShopInteriors.cs`: cáscara con puerta de verdad, mostrador y `ShopInterior`, que saca al dependiente, un NPC fijo con `NpcBrain.Clerk.cs`), un `ShopCounter` dentro (F, panel OnGUI; precios en `ShopCatalog`) y un `MapBlip`; la de licores se atraca (`ShopRobbery`, `Crime.Robbery`). El `Minimap` del jugador dibuja solo el mapa grande con M sobre la foto cenital `Textures/Minimapa.png` (que se hace al construir la escena); no hay radar en pantalla (petición del usuario, 2026-11-28). Si se amplía el mundo, cambia `MapMin`/`MapSize` del generador. Un local nuevo que venda va en el `switch` de `ShopCounterAt`. Las capturas del HUD (OnGUI) solo salen lanzando Unity **sin** `-batchmode` sobre la copia; los tests no deben guardar ropa ni nada en PlayerPrefs (es el registro de Windows, compartido con el editor del usuario).
- **Música y misiones** (`Scripts/Music/`, `Scripts/Missions/`): la carrera (`MusicCareer.Shared`: temas, fama, rango, regalías al dormir) la comparten el estudio, la cama, `StreetFame` y las misiones. Las misiones (`MissionCatalog`, en orden) se piden en el móvil del jugador (`PlayerPhone`, T; desde 2026-11-29 ya no hay móvil fijo en el estudio) y las lleva `MissionRunner` en el jugador; sus sitios son iconos del mapa o territorios (nada de coordenadas a mano). Los enemigos de misión llevan `NpcBrain.Pinned` (la población no los quita).
- **Calle y móvil** (`Scripts/Street/`, `Scripts/Phone/`, en el jugador): `TurfSystem` lleva las esquinas de venta (los `NpcSpot` `Sell` habituales con banda; se toman echando a la banda y aguantando, y las tuyas sufren ataques), `CornerDealing` la venta (hierba y pastillas, `ItemKind.Goods`, `Crime.Dealing`) y `PlayerCrew` la crew (NPC con `NpcBrain.JoinCrew`, `NpcBrain.Street.cs`). `PlayerPhone` (T) es el móvil: Teddy, proveedor, crew, esquinas y `PlayerPhone.Send` para los mensajes. Lógica pura en `StreetMath`. Los dueños de las esquinas se guardan en la partida (`esquinas=`).
- **Policía** (`Scripts/Police/`, generado por `PrototypeSceneBuilder.Police.cs`; diseño en `docs/npcs/policia.md`): `WantedSystem` lleva la búsqueda (niveles 0–4 en `PoliceMath`), recibe los delitos con `Report` (testigos civiles que llaman según el barrio, agentes que lo ven u oyen, detector de disparos) y despacha `PoliceCar` (conducen solas con `SetAutoInput` por `PolicePath`; fases investigar → persecución → búsqueda en `WantedSystem.Phase`: no saben dónde estás hasta que un agente te ve), que bajan agentes: NPC con `NpcRole.Police` (`NpcBrain.Police.cs`: alto, persecución a pie, detención, disparo si `PoliceMath.Lethal`). Todo delito nuevo del jugador debe llegar a `WantedSystem.Report` (o a un aviso de `NpcAlerts`, que los agentes y testigos ya oyen).
- **Tráfico** (`Scripts/Traffic/`, generado por `PrototypeSceneBuilder.Traffic.cs`): la red (`TrafficNetwork`) sale sola de `NamedStreets()` (una calle nueva entra sola; una curva hay que unirla a mano con puntos intermedios); `TrafficCar` es cinemático, en la capa 6, y ve lo que tiene delante con un `SphereCast` (coches, jugador, NPC y tren); `TrafficPopulation` lo saca alrededor del jugador según la hora. El tren de mercancías (`FreightTrain`) cierra los pasos a nivel (`LevelCrossing`), y los tramos que cruzan la vía llevan su paso (`TrafficLinkData.Rail`). Lo que se mueve va fuera de `Mundo`.
- **Detalle vial** (`PrototypeSceneBuilder.StreetDetail.cs`): nombres de calle (`NamedStreets()`, toda calle nueva va ahí con su nombre inventado), semáforos con `TrafficLight` (`Scripts/World/`, lógica en `TrafficSignalMath`), STOP, pasos de cebra, flechas, postes con cables y alcantarillado. Va después de todas las zonas y comprueba con la física (`SpotFree`) que cada poste cabe. Diseño en `docs/estructuras/calles.md`.
- **Carga por zonas** (`WorldStreaming`, `Scripts/World/`; generado al final por `PrototypeSceneBuilder.Streaming.cs`): lo de `Mundo` va en celdas de 40 m; la cámara corta donde acaba la niebla y las luces de detrás se apagan; apagar también los objetos lejanos (`hideFarObjects`) es opcional y está desactivado porque medido no ahorraba CPU. Quien apague un renderer de `Mundo` a propósito en juego llama a `WorldStreaming.Forget`; las luces de calle se apagan con `NightLight.SetInRange`. Rendimiento: `PerformancePlayTests` → `ingame/rendimiento/`.
- **Tren elevado**: `ElevatedTrain` (`Scripts/World/`) mueve los trenes decorativos de la avenida. La lógica pura está en `TrainMotion` (testeada en EditMode). Los trenes se generan fuera de `Mundo` porque `Mundo` se marca como estático.
- **Barrios de casas y negocios**: `PrototypeSceneBuilder.Houses.cs` construye el barrio de casas dos veces (`BuildHousesVariant`): en su sitio y girado 180° al oeste de la avenida (`HousesWestOrigin`). Sus tablas de rectángulos están en coordenadas locales del barrio. Delante de la copia oeste va la franja de negocios (`PrototypeSceneBuilder.Shops.cs`).
- **Zona este y autopista** (`PrototypeSceneBuilder.East.cs`, `.EastBuildings.cs`, `.Expressway.cs`; se construyen después del polígono sur): el mundo llega a `WorldEastX` (500). La autopista hundida S KINCAID EXPWY tiene rampas: su carril derecho y las rampas son de la red del tráfico (`AddExpresswayStations`/`AddExpresswayLinks`, a y = −7; `TrafficCar` se inclina con la pendiente) y los otros carriles llevan `HighwayCar` con `SetYields` (frenan y tienen collider). Su trinchera es un hueco del "Suelo" (`ExpresswayGroundHoles`) y queda fuera de la malla de navegación. El talud verde y el viaducto HARBOR SKYWAY van en `.Skyway.cs`; la anchura de la trinchera se mira por lado (`ExpwyWideAll`, `ExpwyIsWide(west, …)`).
- **Manzana central**: `PrototypeSceneBuilder.Towers.cs` (torres, adosadas, aparcamientos). Se construye después del barrio de viviendas y del de casas porque reutiliza sus materiales (`LoadMat` y los estáticos de `PrepareHouses`/`PrepareVegetation`).
- **Escena**: `Prototype.unity` **se genera** desde el menú *GTAChiraq > Construir escena prototipo* (`PrototypeSceneBuilder`). Para cambiar el mundo de prueba, edita el generador y regenera la escena; no edites la escena a mano, porque se sobrescribe. No se versiona (está en `.gitignore`: pesa más de 100 MB, el límite de GitHub); se versiona su `.meta`. El generador también crea el URP asset si no hay ninguno y los materiales en `Assets/_Project/Materials/`.

## Comandos

| Comando | Orden |
|---|---|
| Build | `dotnet build gtachiraq.sln` (Roslyn; el `.sln` lo regenera Unity) |
| The full suite | `& $unity -batchmode -projectPath <copia> -runTests -testPlatform EditMode -testResults results-editmode.xml` y luego lo mismo con `PlayMode` |
| One file (una clase de test) | `& $unity -batchmode -projectPath <copia> -runTests -testPlatform <EditMode o PlayMode> -testFilter "GTAChiraq.Tests.<Clase>" -testResults results.xml` |
| One test | lo mismo con `-testFilter "GTAChiraq.Tests.<Clase>.<Metodo>"` |
| Typecheck / static analysis | `dotnet build gtachiraq.sln` (el compilador de C# es la comprobación de tipos) |
| Lint | TBD (no hay linter) |
| Dev server | `& $unity -projectPath E:\gtachiraq` y Play en `Prototype.unity` |

No hay CLI de build propio: se trabaja en el editor de Unity. Para ejecutar tests desde la terminal (con el editor de este proyecto **cerrado**):

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform EditMode -testResults results-editmode.xml
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform PlayMode -testResults results-playmode.xml
# Un solo test o clase:
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform EditMode -testFilter "GTAChiraq.Tests.VehicleEntryTests" -testResults results.xml
```

En el editor: *Window > General > Test Runner*.

Capturas de las zonas del juego, con el editor cerrado (regenera la escena antes de capturar). Van **versionadas por elemento**: `ingame/<elemento>/vNN_<cambio>/`. Cada vez que se cambia un elemento, se capturan solo los elementos afectados en una versión nueva, con una descripción corta del cambio:

```powershell
& $unity -batchmode -projectPath E:\gtachiraq -executeMethod GTAChiraq.Editor.IngameScreenshots.BuildAndCapture -capturar estacion -cambio "escaleras transitables" -quit -logFile capturas.log
```

En el editor: *GTAChiraq > Capturas in-game (todas)*. Si cambia el mundo, añade o ajusta las vistas en `IngameScreenshots.Views`.

**Unity abierto:** no pidas al usuario que cierre Unity para lanzar batchmode (build, tests o capturas). Copia el proyecto (con `Library`, sin `.git`) al scratchpad y lanza Unity en batchmode **sobre la copia** (ver `Assets/_Project/Tests/README.md`, *Con el editor abierto*): así se puede regenerar la escena, capturar, pasar tests y grabar animaciones sin tocar el editor del usuario. Trae a `ingame/` lo que valga. La comprobación rápida de compilación sigue siendo con Roslyn (`dotnet build` del `.csproj`; un archivo nuevo hay que añadirlo a mano al `.csproj`, que Unity regenera).

**Unity MCP (editor abierto, desde 2026-11-21):** el paquete `com.coplaydev.unity-mcp` conecta Claude Code con el editor abierto del usuario (servidor `UnityMCP`, HTTP en `127.0.0.1:8080/mcp`, configurado en local para este proyecto). Úsalo para **leer** sin coste: consola (`read_console`, sobre todo tras cambiar código, para ver errores de compilación reales en vez de Roslyn), jerarquía y componentes de la escena, estado del editor y reflexión de la API de Unity antes de escribir C#. Lo que **modifica** el editor del usuario (crear o mover objetos, guardar la escena, play mode, menús como *Construir escena prototipo*, `execute_code`, tests) solo con su permiso en la conversación: la escena se genera y sus cambios a mano se pierden, así que los cambios de mundo siguen yendo al generador. Para regenerar, capturar o pasar tests largos sigue valiendo la copia en batchmode.

**Probar el personaje:** para ver animaciones (andar, correr, apuntar, cubrirse, escalar…) se usa el grabador `AnimationCapturePlayTests` sobre la copia y se miran las hojas de fotogramas; cada vez que se cambie una animación, se graba antes y después y se guardan las hojas en `ingame/animaciones/vNN_<cambio>/`.

`Packages/manifest.json` marca `com.unity.inputsystem` como `testable`. Hace falta para `InputTestFixture` en los tests PlayMode.

## Worktrees

- Raíz: `E:\wt\gtachiraq` (fuera del proyecto); `in-flight.json` va al lado.
- Sin regla de puertos: el juego no tiene servidor.
- Un worktree nuevo necesita una copia de `Library/` antes de abrirlo en Unity o en batchmode (como la copia del scratchpad).

## Límites

- Despliegue: ninguno (se juega desde el editor; no hay build publicado).
- Rama de desarrollo y de release: `main` (una sola rama).
- Repos externos de solo lectura: ninguno.
- Datos sensibles que nunca entran al repo: nombres, caras o parecidos de personas reales (raperos, víctimas), assets de GTA, y la partida del usuario (PlayerPrefs).
- Límites que un agente no mueve: las reglas de contenido de 'Proyecto'.
- Idioma: español en comentarios, docs, commits e issues; identificadores en inglés.

## Modo solo (decisión del usuario, 2026-12-06)

Proyecto de una sola persona. **Esta sección prevalece sobre `.claude/orion/BASE_CLAUDE.md`** donde choquen (la copia local de orion lo dice; si una actualización de orion la sobrescribe, vuelve a poner esa excepción).

- **Sin pull requests.** Los commits van directos a la rama en la que se trabaja (`main` o la que diga el usuario). Push solo cuando el usuario lo pida.
- **Sin worktrees obligatorios:** se trabaja en el checkout principal (y en la copia del scratchpad para batchmode, como dice *Comandos*).
- **Antes de commitear:** compila (`dotnet build`) y pasa los tests que toque el cambio. No hay revisión por otro agente ni tabla de evidencias; una fila `TBD` de la tabla de comandos (Lint) no bloquea.
- **Planes en issues de GitHub (petición del usuario, 2026-12-06, para ser más preciso):** cuando el usuario quiere hacer algo nuevo ("quiero que las armas se puedan personalizar"), se planifica con `/wayfinder` con destino TICKETS: preguntas y decisiones hasta tener la épica y sus historias, y el mapa se ve con `/issue-map`. Las historias las hace Claude directamente en la rama de trabajo, sin `/dev-next` ni PR, y el commit lleva `closes #N`. Lo que `/wayfinder` subiría por PR (decisiones, docs) se commitea directo. No se usan `/dev-next`, `/dev-quick`, `/harvest`, `/harvest-qa`, `/reconcile` ni `/prd-to-tickets`, y no se ofrece `/dev-quick`. Lo que sigue en `docs/estructuras/pendiente.md` es lo de antes, hasta pasarlo a issues.
- No hace falta un archivo de changelog por cambio.
- **Se mantiene de orion:** nunca force-push ni saltarse hooks (`--no-verify`), nunca `git add -A`, nunca borrar, saltar o debilitar un test, nunca secretos ni datos personales en el repo, y no se borra trabajo que no hayas creado tú.

## Pendiente hasta el PRD v1

No hay PRD todavía (`docs/PRDs/`). El plan en curso está en `docs/estructuras/pendiente.md`; no hay preguntas abiertas para el PRD.

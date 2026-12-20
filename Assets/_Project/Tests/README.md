# Tests

| Carpeta | asmdef | Plataforma |
|---|---|---|
| `EditMode/` | `GTAChiraq.Tests.EditMode` | Solo editor, sin Play |
| `PlayMode/` | `GTAChiraq.Tests.PlayMode` | Play, con input simulado |

## Qué se prueba

**EditMode**
- `NpcPersonalityTests` y `PedestrianEvadeTests` (2026-12-02): los desarmados nunca sacan arma ni se cubren al apuntarles; las personalidades reaccionan distinto; solo y de cerca se rinde más; el cono de la mira; la casa trap te nota poco a poco (menos desde fuera y agachado) y solo 1–2 van a investigar; un coche rápido lejos no hace tirarse a nadie, solo a menos de 0.75 s, y el tiempo de reacción cambia la respuesta.
- `MovementMathTests`
  - La dirección sigue el yaw de la cámara.
  - La diagonal se limita a longitud 1.
  - El salto alcanza la altura pedida.
- `VehicleEntryTests`
  - Al entrar se desactiva el control a pie y se toma el volante.
  - Al salir se restaura el control y el jugador aparece en el `ExitPoint`.
  - No se puede entrar a un coche ocupado.
  - `FindNearest` respeta el rango y la ocupación.
  - En EditMode no se ejecutan `Awake`/`Update`, así que se llama directamente a los métodos públicos.
- `DoorTests` (2026-12-03): curvas de abrir, cerrar y reventar (`DoorMath`), sentido de giro de las hojas (`SignedOpenAngle`), el ritmo de forzar (`ForceRhythm`: nunca prueba el tirador mientras hurga) y que los puntos de `CarDoor` estimados quedan fuera de la chapa y del barrido de la puerta.
- `TrainMotionTests`
  - El tren se para exactamente en la estación.
  - Nunca supera la velocidad máxima.
  - Después de la estación llega al final, espera y vuelve a empezar.
  - Si empieza pasada la estación, no vuelve atrás.
- `DrivingAndBreakingTests`: conducción (`VehicleMath`: ángulo de las ruedas según la velocidad, volante suavizado, giro del modelo de bicicleta limitado por el agarre, régimen del motor por marchas), vallas rotas (`BreakMath.SplitFence` cubre la valla entera, los restos cortos vuelan, una valla corta se va entera) y lo que llevan los NPC (`NpcLoot`: el armado lleva su pistola y balas, los civiles menos dinero y sin armas, el chaleco solo si le queda la mitad).
- `TrafficMathTests`: frenada (`StoppingSpeed`, `FollowSpeed`), el ámbar solo para si da tiempo, `Approach`, la curva del giro (`TurnControl`, `Bezier`), el carril a la derecha (`OffsetRight`), `ChooseNext` (nunca media vuelta ni callejones; recto el doble que girar) y la densidad por hora.
- `FreightRunTests`: el tren de mercancías espera, cruza entero, vuelve en sentido contrario, y el paso a nivel se cierra antes de la cabeza y se abre tras la cola.
- `TrafficSignalTests`
  - Nunca hay verde o ámbar en las dos direcciones a la vez, y entre una y otra hay un momento todo en rojo.
  - Verde, ámbar y rojo en orden; el ciclo se repite.
  - Los peatones solo pueden cruzar con el verde de los coches que van en paralelo, y la mano parpadea antes de que acabe.
- `WeatherTests`
  - A mediodía y en seco, `DayCycleMath.Look` da la luz original del mundo (sol, ambiente, niebla 25–260 m) y las farolas están apagadas.
  - 20 minutos reales son un día (una hora de juego, 50 s).
  - De noche el ambiente y la niebla son oscuros, la luz es la luna, las farolas se encienden y la lluvia no brilla.
  - La luz no da saltos en ningún momento del día (amanecer y atardecer suaves).
  - La lluvia oscurece y cierra la niebla; la nieve la blanquea y la cierra más.
  - El tiempo nunca repite lluvia ni nieve seguidas, las duraciones están en su rango y a la larga casi siempre está seco (60–80 %).
  - Lluvia y nieve entran en 40 s.
- `HighwayLoopTests`
  - Los coches de la autopista avanzan y, al pasar el final, vuelven al principio.
  - Una distancia inicial mayor que el recorrido se ajusta, y nunca se sale de [0, largo).
  - Un recorrido de largo 0 se queda en 0.
- `DamageModelTests`
  - Con la 9 mm: 1 tiro en la cabeza, 2 en el pecho y 6 en brazos o piernas.
  - El chaleco solo alarga el pecho (4–5 tiros con 100, 3 con 50); no protege cabeza ni miembros.
  - Más daño, menos tiros (y al revés); el puño en la cabeza y las caídas no matan por la zona.
  - `Health.ZoneAt` reconoce cabeza, pecho, brazo y pierna con un esqueleto con los nombres del modelo; sin huesos cuenta como tronco.
- `CharacterSystemsTests`
  - El chaleco absorbe el 70 % hasta gastarse; las caídas no las para, la cura no pasa del máximo y muerto no se cura.
  - La energía deja agotado a 0 hasta el 30 %, se recupera solo tras el retraso y más rápido con la bebida.
  - `Accelerate` llega a la velocidad pedida y frena más fuerte de lo que acelera. Se gira más despacio a más velocidad, y las caídas de 4 m no hacen daño.
  - Clasificación de la escalada por altura y grosor.
  - La dispersión es mayor desde la cadera y moviéndose, y `Scatter` no se sale del cono.
- `InventoryTests`
  - Los montones se llenan antes de usar casillas nuevas.
  - Con el inventario lleno solo entra lo que cabe, y los ids desconocidos no entran.
  - `Remove` quita de varias casillas y vacía las que se quedan a 0.
  - Las armas se listan una vez, en el orden de las casillas.
  - `Changed` solo salta si algo cambia.
- `MusicCareerTests`
  - Una pulsación en el golpe, dentro del margen, cuenta como acierto. Durante la cuenta de entrada o fuera del margen, es un fallo.
  - El mismo golpe no se puede acertar dos veces.
  - Una sesión perfecta saca 1, y cada fallo resta medio acierto.
  - La fama va de 5 a 125 según la nota; los rangos suben con la fama, y en el último el progreso es 1.
- `WoundsAndWeaponsTests`: heridas (sangrado, cojera, brazo), armas automáticas y de perdigones, puntería de los NPC según los tiroteos reales, moral, botín, tiendas y los clips de Mixamo horneados (2026-11-22).
- `DriveByTests`: desde el coche solo se dispara por las ventanillas (nunca hacia delante) y la dispersión crece con la velocidad, con tope.
- `PoliceTests` (`PoliceMath`): nivel de cada delito (nunca baja), llegada de 20–40 s (más lenta dentro de los bloques), testigos según el barrio, zona de búsqueda, cuándo disparan, velocidad a pie, el 30 % del dinero en la cárcel, detector de disparos y que el uniforme no está en el armario.
- `SaveGameTests`: la partida va y vuelve en texto, ignora el texto roto y dormir 8 h puede empezar un día nuevo.
- `ShopAndMapTests`: lo que vende cada tienda y sus precios, la de empeños paga menos de lo que cobra, ropa sin uniformes, `CanBuy`, cierre de noche (salvo la de licores), atraco (paga más de noche, hay que apuntar al dependiente) y el mapa.
- `ClothingStoreTests` (EditMode, 2026-12-19): construye solo la franja de negocios. Con CITY FASHIONS apagada la calle sigue igual; encendida, cabe, la malla de navegación pasa por el pasillo con sitio para los 4 de Dunmore, el escaparate solo enseña lo que se vende y de noche la persiana cierra la puerta.
- `ShopRoomTests` (2026-12-18): la tabla `ShopLocals` coincide con las fichas, la sala de prueba de Blender se monta con sus colisiones, luces, puntos y caras del derecho, una sala que no encaja no vale, y toda sala exportada tiene sus puntos obligatorios y sus texturas.
- `MissionTests`: cada misión tiene pasos, pago y sitios; los sitios ignoran la altura, los enemigos salen repartidos y las misiones hechas se guardan.
- `StreamingTests` (`WorldStreaming`): radios según la niebla, niveles por distancia y el anillo donde aparece la gente va por delante del coche.
- `StreetMechanicsTests`: atropellos y esquivar coches, armas callejeras y blancas, asesinato por la espalda, tácticas de grupo de los NPC, daños del coche y radio (2026-11-28).
- `StreetEconomyTests` (`StreetMath`, `TurfSystem`): tomar una esquina (estar y sin defensores), los ataques llegan antes cuantas más tienes, nombres legibles, la venta deja beneficio y paga más de noche, plazas de la crew por rango, dueños de las esquinas en la partida, un sonido distinto por arma, armas de mano de los NPC y la dirección al cruzar (2026-11-29).
- `SoundTests` (EditMode) y `SoundPlayTests` (2026-12-20): la caída con la distancia llega a cero (`SpatialSound`), los disparos pegan fuerte y dejan eco, el bucle del motor empalma, el choque fuerte pesa más que el toque, la fuente de golpes del coche se oye y la bocina del tren sale de la locomotora de cabeza en los dos sentidos.

**PlayMode**
- `PlayerMovementPlayTests` (`InputTestFixture`): se crea un teclado virtual, se mantiene W 0.5 s y se comprueba que el jugador avanza más de 1 m. Agacharse: C lo agacha (CharacterController más bajo), andando va a ~1.7 m/s y C otra vez lo levanta; con un techo a 1.4 m no puede levantarse (`SetCrouching(false)` devuelve `false`) y sin él, sí. Las teclas de estos tests van **a la cola** (`Press(key, queueEventOnly: true)`, avanzando antes `currentTime`) y se esperan dos fotogramas: así las procesa el bucle de Unity antes de los `Update`, como en juego, y `WasPressedThisFrame` se ve; con `Press` directo, el primer toque a veces se perdía.
- `NpcPlayTests`: un suelo plano con malla de navegación hecha en el momento (`NavMeshSurface.BuildNavMesh`), un jugador en la capa 2 y NPC sin cuerpo. El de Dunmore en su barrio primero mira o encara y luego dispara; el de Kessler no ataca; uno de Larkin fuera de su barrio (cocheras) no ataca; un civil huye de un disparo; disparar a uno de Ash Block le da rencor y pasa a pelear. Van a `Time.timeScale` 4.
- `NpcCapturePlayTests` (**explícito**): capturas de los NPC en la escena real (de día en la zona de reunión y por la calle, la cancha de Kessler, de noche en la tienda de licores y los locales cerrados, el de Dunmore encarándote y una incursión) en `ingame/npc/<GTACHIRAQ_CAPTURA>/`, en PPM, con un `.txt` por vista con la posición y el estado de cada NPC. Apaga la aparición automática y pone a mano los NPC, con el jugador cerca (a más de 140 m la población los quita).
- `NpcReactionPlayTests` (escena real, 2026-12-02): delante de la puerta de tres trap houses 12 s, nadie de dentro sale ni pelea y la casa no entra en alerta; apuntando con la pistola a civiles y pandilleros desarmados, ninguno se pone a pelear y reaccionan; la policía pasa de investigar el aviso a persecución al verte y a búsqueda (zona que crece) al perderte.
- `PlayModeSetup`: para todos los PlayMode, apaga la partida guardada (`SaveGame.Disabled`): ningún test lee ni escribe PlayerPrefs.
- `PolicePlayTests`: en un suelo plano con malla: te dan el alto y, quieto, te detienen (armas y el 30 % del dinero); si huyes, nivel 2 y persecución a pie; si disparas, disparan; los testigos de un tiroteo llaman.
- `WoundsPlayTests`: un tiro en el pecho sangra y baja la vida con el tiempo, deja sangre en el suelo y la ropa; el chaleco se ve mientras quede; al revivir se quitan las manchas.
- **Explícitos, en la escena real** (se lanzan a mano filtrando por nombre): `DriveByPlayTests` (la bala sale por la ventanilla y no da al propio coche), `SaveGamePlayTests` (dormir, curarse, guardar y cargar), `MissionPlayTests` (carteles y la respuesta a Dunmore, pedidas por el móvil del jugador), `PerformancePlayTests` (`MeasureRoute`: tiempos por tramo a pie y en coche, de día y de noche → `ingame/rendimiento/`; `ProfileHotspots`: graba con el Profiler 5 s en la plaza norte, en coche y de noche → `perfil_*.raw`, que `-executeMethod GTAChiraq.Editor.ProfileDump.Dump -perfiles <carpeta>` vuelca a `perfil_*.txt` con el percentil 99, el peor fotograma, los 5 peores con lo que más tardó en cada uno, y el tiempo propio, el total y la basura de cada función del hilo principal: así se ve qué se lleva el fotograma y qué da los tirones), `HudCapturePlayTests` (**sin** `-batchmode`: HUD a pie, con aviso de coche, herido y buscado, de noche, el mapa de cerca, entero y a zoom máximo, y cada pestaña del menú de pausa → `ingame/hud/`), `PoliceCapturePlayTests` (→ `ingame/policia/`), `ShopMapCapturePlayTests` (compras, empeños, ropa y capturas del panel y el mapa → `ingame/tiendas_mapa/`) y `WorldHealthPlayTests` (revisa la escena en varios sitios y horas y apunta gente atascada, fuera de la malla, metida en paredes o flotando).
- `TestScenes.Fresh()`: los tests que montan su propio mundo (movimiento, escalar, NPC) empiezan en una escena vacía (`[UnitySetUp]`), porque `BackPorchPlayTests` y `StationStairsPlayTests` dejan cargada la escena prototipo, con su jugador y sus NPC.
- `WeatherSystemPlayTests`: un `WeatherSystem` con sol y una farola (`NightLight`) empieza a mediodía con la luz original y la farola apagada; a las 23:00 la farola se enciende más fuerte y la luz baja; con nieve forzada la niebla se cierra y `Describe()` dice «Nieve».
- `BackPorchPlayTests`: en la escena `Prototype`, lleva al jugador por la escalera en zigzag del primer `PorcheTrasero` (con su CharacterController, sin input) hasta la puerta del tercer piso y comprueba que llega a 7.07 m. Usa las medidas de `BackPorch` (`PrototypeSceneBuilder.Houses.cs`).
- `TrafficPlayTests`: en la escena generada, con el tiempo a ×4. (1) Durante 90 s los coches circulan, ninguno entra en un cruce con el rojo puesto desde hace más de 1.5 s, no se meten unos en otros y el autobús da la vuelta. (2) El paso a nivel de S CALDER AVE se cierra con el tren, bajan las barreras, ningún coche se queda en la vía con el tren encima y luego se abre.
- `TrafficCapturePlayTests` (**explícito**): capturas del tráfico, el autobús, el tren en el paso a nivel y el vapor de noche en `ingame/trafico/<GTACHIRAQ_CAPTURA>/` (PPM).
- `VehicleHandlingPlayTests`: un sedán como los del generador (`TestCars.Sedan`) en un suelo plano: en recta no se desvía, gira lo bastante a poca velocidad y a 20 m/s (con el control de antes, 57° en 2 s; ahora unos 110°) y no vuelca.
- `BreakablePlayTests`: el coche atraviesa una valla de hierro a 16 m/s (se esconde el panel, quedan dos trozos en pie, vuelan trozos y no frena en seco), despacio solo choca, y tumba un STOP.
- `StationStairsPlayTests`: carga la escena generada `Prototype` (hay que haberla regenerado), lleva al jugador al pie de cada escalera de la estación y lo mueve con su CharacterController (sin input) hasta el andén; comprueba que llega a 9.6 m. Si cambian las medidas de la estación en `PrototypeSceneBuilder.Train.cs`, actualiza sus constantes.
- `VehicleBoardingPlayTests` (PlayMode, 2026-12-03): con un aparcado de la escena en una plataforma, el jugador sube desde el lado del copiloto (rodea el coche, abre, se sienta, cierra) y baja; en ningún fotograma sube más de 12 cm ni salta de sitio, la puerta se abre del todo y acaba cerrada, y al final está de pie fuera, del lado del conductor.
- `AnimationCapturePlayTests` (PlayMode, **explícito**: no corre con el resto, hay que filtrarlo por nombre): no comprueba nada, es el **grabador de animaciones**. Carga `Prototype`, monta un plató en el aire (suelo, muro alto de 2.3 m, muro bajo de 1 m y valla de 1.2 m), maneja al jugador con teclado y ratón simulados (quieto, correr, esprintar, frenar, quieto un buen rato (cambio de peso y mirar alrededor), correr en curva (la cámara gira sola: se ve la inclinación), agachado quieto, andando, de lado y apuntando, tres puñetazos, pistola en reposo, apuntar, apuntar andando hacia delante, de lado y hacia atrás, disparar, correr con la pistola, cobertura alta y baja moviéndose de lado y asomándose, saltar la valla y escalar el muro) y guarda fotogramas desde un lado, desde 3/4 por delante y con la cámara del juego en `ingame/animaciones/<carpeta>/` (carpeta en la variable de entorno `GTACHIRAQ_CAPTURA`). Los guarda en PPM, porque el proyecto no tiene el módulo de conversión de imágenes en tiempo de juego; se juntan en hojas PNG por acción fuera de Unity. Escribe en el registro una línea `[Grabador]` por acción (posición, velocidad, entrada, si apunta, si está bloqueado) para ver si la acción se hizo de verdad. Con `InputTestFixture`, las pulsaciones avanzan antes `currentTime` y van de una en una por fotograma: si no, el sistema de entrada descarta eventos y las teclas se quedan pulsadas.
  - Desde 2026-12-14, `RecordGaits` (andar, trotar, esprintar) y `RecordLimp` (cojear de cada pierna y con prisa) escriben además cuánto resbala cada pie.
- `HandmadeClipTests` (EditMode): los clips hechos en Blender están horneados y son lo que deben (ciclo o acción), y la cojera carga el tronco sobre la pierna herida, despacio y con prisa.
  - `RecordTurns` (2026-12-13): girar en el sitio apuntando (derecha e izquierda) y media vuelta corriendo, con los pies de cerca. Mide en el juego cuánto resbala cada pie mientras pisa (`FootSlideProbe`, después del animador) y lo escribe en el log (`[Grabador] resbalón …`). La media vuelta se pide girando la cámara con W pulsada: soltar W y pulsar S deja un fotograma sin dirección y salta *Run To Stop*.
  - Requiere que `com.unity.inputsystem` esté en `testables` de `Packages/manifest.json`.
  - Hay que llamar a `GameInput.Reset()` en Setup y en TearDown. Y poner `currentTime = TestScenes.InputClockStart` tras `base.Setup()`: si el reloj simulado cae entre la salida de edición y la entrada en Play, el Input System tira la tecla y el test falla al azar (2026-12-14).

## Ejecutar
En el editor: **Window > General > Test Runner**.

Desde la terminal, con el editor de este proyecto **cerrado**:
```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform EditMode -testResults results-editmode.xml
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform PlayMode -testResults results-playmode.xml
# Un solo test o clase:
& $unity -batchmode -projectPath E:\gtachiraq -runTests -testPlatform EditMode -testFilter "GTAChiraq.Tests.VehicleEntryTests" -testResults results.xml
```
Los resultados se guardan en formato NUnit XML. Los `results*.xml` están en `.gitignore`.

`TestScenes.Fresh()` crea una escena vacía y descarga las demás, salvo la del propio Test Runner (`InitTestScene…`): si se descargaba, un test que empezaba por `Fresh` y se lanzaba solo no acababa nunca (2026-11-17).

**Con el editor abierto**: se copia el proyecto (sin `.git`, `Temp`, `Logs` ni `ingame`; con `Library`, para no reimportar) a otra carpeta y se lanza Unity en batchmode sobre la copia; el editor abierto no se toca. Así se regenera la escena, se capturan zonas, se pasan los tests y se graban las animaciones:
```powershell
robocopy E:\gtachiraq <copia> /MIR /XD .git Temp Logs obj ingame img mapa UserSettings
& $unity -batchmode -projectPath <copia> -executeMethod GTAChiraq.Editor.IngameScreenshots.BuildAndCapture -capturar personaje -cambio "..." -quit -logFile build.log
$env:GTACHIRAQ_CAPTURA = "v02_algo"
& $unity -batchmode -projectPath <copia> -runTests -testPlatform PlayMode -testFilter "GTAChiraq.Tests.AnimationCapturePlayTests" -testResults anim.xml -logFile anim.log
```
Luego se traen a `ingame/` las capturas que valgan. Después de tocar código, basta con volver a copiar `Assets/_Project`, **sin `Scenes`, `Materials` ni `Textures`** (`robocopy E:\gtachiraq\Assets\_Project <copia>\Assets\_Project /MIR /XD Scenes Materials Textures`): con `/MIR`, la escena del editor (la que no se ha regenerado) pisaría la que se acaba de generar en la copia y los tests de la escena no encontrarían lo nuevo; y los materiales y texturas que genera la copia se borrarían. Los `.meta`, materiales y texturas nuevos se traen luego de la copia.

**Fallos conocidos (2026-11-15)**: `CharacterSystemsTests.StaminaExhaustsAtZeroAndRecoversAtThirty` (la energía no deja de estar agotada al 30 %), los tres de `ClimbPlayTests` (`Available` sale `None` delante del muro, la valla y el coche, también lanzados solos; en la escena real sí se salta y se escala) y `PlayerMovementPlayTests.HoldingW_MovesPlayerForward` cuando corre detrás de los tests que cargan `Prototype` (solo, pasa: la escena cargada se queda y le estorba). **2026-11-17:** en la pasada completa también falla `PlayerMovementPlayTests.C_CrouchesSlowerAndStandsBackUp` («C debería agacharlo», el personaje no está en el suelo), probablemente por lo mismo: corre detrás de los tests que cargan `Prototype`. Falta comprobarlo lanzándolo solo. **2026-11-30:** comprobado que es del arnés de entrada y no del juego. Con `ClimbPlayTests` y `PlayerMovementPlayTests` juntos falla uno de vez en cuando (con el código del último commit, 1 de cada 2 tandas):
- el jugador está en el suelo y la acción activa, pero la pulsación no llega al teclado: `isPressed` sigue en falso y `lastUpdateTime` en 0;
- solo, pasa.

`Tap`/`TapSpace` ya esperan a que la tecla esté pulsada antes de soltarla. Aun así falla a veces, así que no cuenta como regresión.

- `ClimbPlayTests` (PlayMode): delante de un muro de 1 m y 0.3 m de grueso, Espacio salta por encima y el personaje acaba al otro lado, en el suelo. Lo mismo con una valla de 1.1 m y 3 cm de grueso (como las del generador) y con un coche de 2 m de ancho (`SlideOver`, colliders en la raíz con `SolidVisual`).
- `FootLockTests` (EditMode, 2026-12-13): quieto, el pie que pisa no se mueve si la pose cambia poco; si la pose se va lejos, da un paso levantando el pie y acaba donde ella; espera si el otro pie está dando el suyo; en el aire o tras un teletransporte sigue a la animación.
- `TurnInPlacePlayTests` (PlayMode, escena real, **explícito**, 2026-12-13): apuntando quieto mientras la cámara gira a ±120°/s, el cuerpo la sigue y ningún tobillo resbala más de 6 cm mientras pisa (`FootSlideProbe`). Antes del bloqueo de pies daba 14–29 cm.
- `BlenderClipImportTests` (EditMode, 2026-12-13; el asmdef de EditMode referencia ya `GTAChiraq.Editor`): un ciclo que llega de Blender (JSON de `blender/animaciones/clips_unity.py`) conserva la pose, la zancada, la fase y los ciclos; un JSON con otro esqueleto se rechaza.
- `AnimationMathTests` (EditMode): quieto, la pose es neutra; las piernas van en oposición (la derecha repite a la izquierda medio ciclo después) y cada brazo contra su pierna; las curvas siguen la marcha real (andando, la cadera se flexiona 22–32° y se extiende 6–14°, la rodilla amortigua 12–24° al cargar y se dobla 55–70° en el vuelo) y el tobillo da la inclinación del pie pedida; `Cyclic` pasa por las claves y da la vuelta; `WeightShift` lleva la pelvis a la pierna cargada; trotar y esprintar tienen más amplitud, codos más doblados (~90° trotando) y más inclinación; una vuelta de fase por zancada y cadencias reales (150–180 pasos/min trotando, 180–230 esprintando); el IK de dos huesos llega al objetivo (la pistola al apuntar) con el codo hacia el polo y se estira hacia uno lejano.
- `HomeTests` (EditMode): ropa de inicio, ponerse y quitarse prendas (solo cabeza, cara y cuello pueden ir sin nada; se empieza sin gafas ni cadena), guardar y leer la ropa (y arreglar un texto roto; una partida vieja también tiene las prendas nuevas), pasar montones a la caja fuerte (lo que quepa), dinero y contenido de la caja tras guardarlos, y `Interactable.FindNearest`.
- `WorldHealthPlayTests` (PlayMode, **explícito**): revisión automática de la escena real. Deja el mundo funcionando 50 s en cinco sitios y horas (calle central de día y de noche, negocios, Kessler, Dunmore) y apunta lo raro: NPC atascados (quieren ir a un sitio y en 6 s no se mueven), fuera de la malla, bajo el suelo, metidos en algo, uno encima de otro o con los pies flotando o hundidos; coches de tráfico parados más de 25 s, encajados entre sí o atravesando un aparcado; aparcados volcados, caídos del mundo o que se han movido solos; y una prueba de conducción (acelera, frena, curva, volantazo, freno de mano) con balanceo, cabeceo y altura. Escribe `ingame/salud/<GTACHIRAQ_CAPTURA>/informe.txt` (problemas agrupados por tipo y sitio, los más repetidos primero), `conduccion.txt` y una foto de cada uno de los diez primeros. Tarda ~5 min.
- **Esperar en los tests por tiempo, no por fotogramas:** en batchmode van a miles de fotogramas por segundo, así que «10 fotogramas» son 5 ms. Tras crear objetos y moverlos, `Physics.SyncTransforms()` (los primitivos nacen en el origen y la física no ve dónde han quedado hasta el siguiente paso).
- `PoliceTests` (EditMode) y `PolicePlayTests` (PlayMode, malla hecha en el momento): reglas de la policía y comportamiento de los agentes (alto y detención, persecución a pie, disparan si les disparas, testigos que llaman). `PoliceCapturePlayTests` (`[Explicit]`): capturas en la escena real a `ingame/policia/`. Detalle en [`Scripts/Police/README`](../Scripts/Police/README.md).
- `VehicleLockTests` (EditMode): forzar la cerradura abre solo tras el tiempo entero, soltar pierde lo forzado; `SolidVisual` y `NoCover`.

## Zonas de F y opciones (2026-12-02)

- PlayMode `InteractionReachPlayTests` (escena real, vale en batchmode): todo lo que se usa con F y está fijo en el mundo tiene suelo libre a su alcance donde cabe el jugador, y desde ahí, mirándolo, el aviso que sale es el suyo; apunta las parejas cuyos alcances se pisan. Informe en `ingame/interaccion/<GTACHIRAQ_CAPTURA>/informe.txt`.
- EditMode `GameSettingsTests`: las opciones se guardan y se leen igual, y lo que venga mal se acota. `PlayModeSetup` apaga también `GameSettings` (los tests no leen ni escriben las opciones del usuario).

## Pisos trap (2026-12-07)

- PlayMode `TrapFlatPlayTests` (escena real, vale en batchmode): un piso de cada tipo con la planta de 22 × 18 m y sus medidas; cada luz con una lámpara a menos de 0.6 m, la principal de cada cuarto con sombras y las pequeñas sin salir de su cuarto; y `EverythingIsWalkable(<tipo>)`, el recorrido de cada piso con el `PlayerMovement` de verdad y un mando simulado. Un solo piso: `-testFilter "GTAChiraq.Tests.TrapFlatPlayTests.EverythingIsWalkable(Home)"`. El acabado de la vivienda se elige al generar la escena (`-vivienda limpia` o `-vivienda deteriorada`).
- EditMode `EconomyTests`: lo que vale cada tipo de piso con sus sitios (`FlatLootIsWorthWhatItsKindPays` escribe la media a nivel 1, 2 y 3), más objetos de valor en la vivienda limpia y paquetes solo en el almacén. `InventoryTests`: el paquete prensado no se apila y solo se abre si cabe la hierba.
- PlayMode `TrapFlatPeoplePlayTests` (escena real, vale en batchmode, con puestos de prueba): cuánta gente sale por tipo de piso y al rehacerse (sin jefe); los que trabajan hacen su recorrido, reaccionan a la alarma y vuelven a su puesto; con la puerta reventada, los armados pelean y los desarmados se esconden sin salir del piso. Las cantidades y las armas por papel, en EditMode (`EconomyTests`).
- `UiKitTests` (EditMode): cada objeto tiene icono y cada letra horneada lleva los signos del español. `UiPlayTests` (PlayMode): la pausa para el tiempo en todas las páginas y lo devuelve; el menú principal no sale en los tests.
- `TrapFlatPeoplePlayTests.HatchCustomers…`: los clientes de la ventanilla hacen cola, compran y se van; con un tiro huyen o se agachan y no llega nadie; con el piso saqueado, tampoco.
- `TrapFlatCapturePlayTests` (**explícito**): cada ocupante de los pisos en su puesto y la cola de la ventanilla → `ingame/trap_gente/<GTACHIRAQ_CAPTURA>/` (PPM). `PerformancePlayTests.MeasureTrapFlats` (**explícito**): los cuatro pisos de noche con su gente contra la calle → `informe_pisos.txt`.

## Salas de tienda de lejos (2026-12-19)

- EditMode `ShopRoomTests.DeLejos_…`: al alejarse se apagan detalle y luces y al acercarse vuelven, la sombra solo dentro o en la puerta, y los colliders siempre encendidos.
- PlayMode `ShopInteriorPlayTests` (escena real, vale en batchmode): `WorldStreaming` no enciende ni apaga lo de las tiendas. `CaptureFromAcrossTheStreet` (**explícito**): la puerta de la de licores desde la acera de enfrente, encendida y como de lejos → `ingame/tiendas_lejos/` (PPM).
- PlayMode `PerformancePlayTests.MeasureShop` (**explícito**): tiempo de GPU dentro de la tienda de licores, vacía, llena y sin la calle → `informe_tiendas.txt`. Se lanza **sin** `-batchmode` y con `enableFrameTimingStats: 1` en el `ProjectSettings.asset` **de la copia**; sin eso, la GPU sale 0 y el test falla.

## Panel de la ropa (2026-12-19)

- EditMode `ClothingSectionTests` y PlayMode `ClothesViewPlayTests` (escena vacía, vale en batchmode): ver `Scripts/Shops/README.md`.
- PlayMode `HudCapturePlayTests.CaptureClothesPanel` (**explícito**, **sin** `-batchmode`): el panel en las tiendas de ropa y de belleza → `ingame/hud/`.

## Salas de tienda de Blender (2026-12-20)

- PlayMode `ShopRoomPlayTests.TodaSala_SeEntraSeLlegaYSeCompra` (escena real, vale en batchmode): en **todas** las salas de Blender que haya en la escena se entra andando, sale el dependiente, un NPC cruza la puerta y llega a donde se paga, se llega a todos los puntos de clientes por la malla y se compra. Una sala nueva entra sola.
- `ShopRoomPlayTests.CaptureRoom` (**explícito**, vale en batchmode): las 4 capturas de un local → `ingame/tiendas_interiores/<GTACHIRAQ_CAPTURA>/` (PPM). `GTACHIRAQ_LOCAL="id x z"` elige el local, también uno que aún sea de cajas (para el «antes»).
- **Copia del proyecto con el editor abierto:** si en la copia salen miles de `The referenced script … is missing!` y `NullReferenceException` en los `Update` del jugador, su `Library` se copió a medias: borra `Library` **de la copia** y deja que Unity la rehaga (2026-12-20).

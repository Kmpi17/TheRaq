# World: hora, tiempo y elementos decorativos que se mueven

## `ElevatedTrain`
Tren elevado decorativo, sin colisiones y sin poderse usar. Mueve su `GameObject` en línea recta de `start` a `end`, mirando en esa dirección. Lo crea y configura `PrototypeSceneBuilder.Train.cs` con `Configure(from, to, station, initialDistance, params moreStations)`.

| Campo | Por defecto | Qué hace |
|---|---|---|
| `start`, `end` | — | Extremos del recorrido, en coordenadas del mundo. Tienen que quedar más allá de la niebla. |
| `stationDistance` | 100 | Distancia desde `start` a la que se para el centro del tren. |
| `extraStations` | vacío | Otras estaciones del recorrido (distancias desde `start`); para en todas, en orden. |
| `maxSpeed` | 16 m/s | Velocidad de crucero. |
| `acceleration` | 1.1 m/s² | Se usa para arrancar y para frenar. |
| `dwellSeconds` | 10 s | Tiempo parado en la estación. |
| `layoverSeconds` | 20 s | Espera al final, fuera de la vista, antes de volver a empezar. |
| `startDistance` | 0 | Dónde empieza. Sirve para que los dos trenes no vayan sincronizados. |

El tren **no puede ser estático**. El generador lo crea fuera de `Mundo`, que se marca como estático.

## `HighwayCar` y `HighwayLoop`
Coche decorativo de las autopistas hundidas. En la del oeste no tiene colisiones. Recorre en línea recta su carril de `start` a `end` a velocidad constante y, al llegar al final, vuelve a empezar. Lo crea y configura `PrototypeSceneBuilder.Highway.cs` (`BuildHighwayTraffic`) con `Configure(from, to, metersPerSecond, initialDistance)`. Los coches van fuera de `Mundo`, como los trenes.

| Campo | Por defecto | Qué hace |
|---|---|---|
| `start`, `end` | — | Extremos del carril. Tienen que quedar fuera de la vista: el sur, dentro del túnel sur (z −474); el norte, dentro del túnel (z 124). |
| `speed` | 22 m/s | Velocidad constante. |
| `startDistance` | 0 | Dónde empieza, para que los coches de un carril vayan separados. |

`HighwayLoop.Advance(distance, delta, length)` es la lógica pura: vuelve al principio con `Mathf.Repeat` y siempre devuelve un valor en [0, largo). Se testea en `Tests/EditMode/HighwayLoopTests.cs`.

**Con `SetYields(largo)`** (autopista este, `PrototypeSceneBuilder.Expressway.cs`, donde el jugador sí puede bajar): cada 0.15 s mira hacia delante con un `SphereCast` (radio 0.9 m, 30 m; coches, jugador y NPC) y va a la fracción de su velocidad que da `HighwayLoop.Yield(distancia)` (parado a 6 m, entera a 28 m), frenando deprisa y acelerando despacio. Estos coches llevan collider y Rigidbody cinemático en la capa `Vehiculo`.

**Limitaciones:** no cambian de carril. Sin `SetYields` no frenan ni se ven entre sí (pueden solaparse si sus velocidades son distintas). El salto del final al principio se hace fuera de la vista.

## `TrafficLight` y `TrafficSignalMath`
Semáforos de un cruce de las calles grandes. El tráfico (`Scripts/Traffic/`) les pregunta el color con `VehicleColor(alongX, secondsAgo)`. Los crea `PrototypeSceneBuilder.StreetDetail.cs` (uno por cruce, fuera de `Mundo`, que es estático) y los configura con `Configure(segundosDeDesfase)`. En `Awake` busca entre sus hijos las luces por nombre (`Luz_Roja_X`, `Luz_Ambar_X`, `Luz_Verde_X`, `Peaton_Anda_X`, `Peaton_Mano_X` y lo mismo con `_Z`) y en `Update` activa solo las que tocan (y solo cuando cambian).

`TrafficSignalMath` es la lógica pura: con `SignalTiming` (verde 18 s, ámbar 3 s, todo rojo 2 s y 6 s de mano parpadeando, por defecto), `Vehicle(t, alongX)` da el color de cada dirección y `Pedestrian(t, alongX)` el semáforo de los peatones que cruzan en paralelo a ella. Primero va X y luego Z; el ciclo dura 46 s. `FlashOn` da el parpadeo (medio segundo de cada segundo).

**Limitaciones:** los coches del tráfico paran en rojo, pero los NPC no esperan a cruzar; el ciclo va con `Time.time` (no con la hora del juego).

## `FreightTrain` y `FreightRun`
Tren de mercancías del polígono del sur (lo crea `PrototypeSceneBuilder.Freight.cs`). Cruza de un borde del mundo al otro por la vía norte (`Configure(from, to, z, y, largo, velocidad, xDeLosPasos)`), espera fuera del mundo 45–120 s y vuelve en sentido contrario (lleva una locomotora en cada punta). Pita (largo, largo, corto, largo: `ProceduralSfx.TrainHorn`) a 90 m de cada paso a nivel, desde la locomotora de cabeza; se oye hasta 180 m (`HornRange`). Es cinemático, con una caja de colisión en la capa `Vehiculo`, así que el tráfico frena ante él.

`FreightRun` es la lógica pura: `Waiting`, `Step` (espera, sale desde el extremo contrario, avanza y se para al salir entero) y `Blocks(run, largo, x, aviso, margen)`: si el paso de `x` tiene que estar cerrado (la cabeza a menos de `aviso` m o el tren encima, hasta que la cola lo deja `margen` m atrás). Se testea en `Tests/EditMode/FreightRunTests.cs`.

## `SpatialSound` (hasta dónde se oye algo)
`SpatialSound.Apply(fuente, min, max)` pone una `AudioSource` en 3D con una caída natural que **llega a cero** en `max`. Todo sonido nuevo del mundo lo usa: la caída por defecto de Unity se queda sonando flojo en todo el mapa pasado `maxDistance` (así se colaban la campana del paso a nivel, los cláxones, las alarmas y los tiros lejanos, 2026-12-20). Tests en `Tests/EditMode/SoundTests.cs`.

## `LevelCrossing`
Paso a nivel que funciona. Pregunta a los trenes (`FreightTrain.Approaching`, 85 m de aviso): cerrado, las luces parpadean alternas, suena la campana (`ProceduralSfx.CrossingBell`) y a los 2.5 s las barreras bajan en 5 s. Cuando la cola pasa 6 m, suben. El tráfico mira `Closed` en los tramos que cruzan la vía; `ArmLowered` sirve para los tests.

## `TrainMotion` (lógica pura)
`TrainMotion.Step(state, dt, route)` avanza un `TrainState` y devuelve el nuevo estado. Las fases son:
- `Running`: el tren arranca a velocidad de crucero y frena con `v = √(2·a·d)` (mínimo 0.6 m/s) hasta pararse justo en la siguiente estación (`StationDistance` y `ExtraStations`; `TrainState.LastStop` guarda la última hecha y las que quedan detrás del punto de salida cuentan como hechas).
- `Dwelling`: espera en la estación.
- `Waiting`: espera al final del recorrido y vuelve a empezar en la distancia 0.

No depende de la escena; se testea en `Tests/EditMode/TrainMotionTests.cs`.

**Limitaciones:**
- El recorrido es una línea recta, sin curvas.
- No hay sonido.

## `WeatherSystem`: hora del día y tiempo
Va en el objeto `Tiempo` (lo crea `PrototypeSceneBuilder.Weather.cs`). Cada fotograma avanza la hora, lleva los episodios de tiempo y aplica el aspecto de `DayCycleMath.Look`: sol o luna (intensidad, color, giro), ambiente, niebla, colores del cielo (instancia del material `CieloGris`), farolas (`NightLight.SetLevel`) y partículas.

| Campo | Por defecto | Qué hace |
|---|---|---|
| `sun` | — | La luz direccional "Sol nublado". De día es el sol (40° a mediodía, gira con la hora); de noche, la luna. La intensidad pasa por 0 en el cambio, así que las sombras no saltan. |
| `skyMaterial`, `rainMaterial`, `snowMaterial` | — | Se copian en instancias al empezar: el asset no se toca. |
| `startHour` | 12 | Hora al empezar. |
| `cycleSeconds` | 1200 | Segundos reales por día de juego (20 min). |
| `seed` | 0 | Semilla del tiempo; 0 es al azar cada partida. La partida empieza siempre seca. |
| `rainRate`, `snowRate` | 3500, 1300 | Gotas y copos por segundo a tope. |

- **API:** `Instance`, `Hour`, `Current` (`Weather`), `Rain`/`Snow` (0–1, con la transición), `SetHour(h)`, `ForceWeather(w, fuerza, instant)`, `Describe()` ("14:30  ·  Nieve", lo muestra el HUD bajo el dinero) y `Preview(h, lluvia, nieve, cámara)` para las capturas en el editor.
- **Para probar en el editor:** el menú del componente (los tres puntos del inspector) tiene *Adelantar 3 horas*, *Poner de noche (23:00)*, *Poner de día (12:00)*, *Forzar lluvia*, *Forzar nieve* y *Despejar*.
- **Partículas:** dos emisores en caja (lluvia de 44 m, a 16 m sobre la cámara; nieve de 56 m, a 12 m) que siguen a la cámara, 8 m por delante. Simulan en mundo y mueren al chocar con cualquier collider salvo el jugador, así que no llueve dentro de los edificios ni bajo los tejados. La lluvia son billboards estirados por la velocidad (~20 m/s, algo de viento) y la nieve copos que bajan a ~1.5 m/s con ruido. No les da la luz: su brillo baja de noche (`ParticleTint`) y los copos se tiñen algo de naranja por las farolas.

## `DayCycleMath` y `WeatherMath` (lógica pura)
- `DayCycleMath.Look(hora, lluvia, nieve)` devuelve un `WorldLook`. A mediodía y en seco da exactamente la luz original del mundo. `Daylight(h)` vale 0 de noche y 1 de día (amanece de 5:30 a 7:30, anochece de 18:30 a 20:30). Las farolas (`LampFactor`, 0–1) se encienden con el día aún a 0.9 de claridad y están del todo a 0.45. La lluvia oscurece y cierra la niebla (hasta ~160 m); la nieve la blanquea y la cierra más (~130 m). También `HourAt(s, inicio)` y `Clock(h)` ("HH:MM").
- `WeatherMath`: cadena de Markov de episodios `Nublado`/`Lluvia`/`Nieve`. `Next(actual, azar)`: tras nublado, 30 % lluvia, 40 % nieve y 30 % sigue seco; la lluvia pasa a nieve un 20 % de las veces y la nieve a lluvia un 10 %. Nunca repite lluvia ni nieve. `Duration`: nublado 5–12 min, lluvia 2–6 min, nieve 3–7 min. `Strength`: de 0.45 (chispea) a 1. `Approach`: entra y sale en 40 s. A la larga: ~70 % seco, ~20 % nieve, ~10 % lluvia.
- Se testean en `Tests/EditMode/WeatherTests.cs`; el componente, en `Tests/PlayMode/WeatherSystemPlayTests.cs`.

## `NightLight`
Va en las luces de calle. Su intensidad va de `dayLevel` (0: apagada y desactivada) a `nightLevel` (7) veces la de la escena, según cuánto es de noche. Hace falta tanto porque URP atenúa con la distancia al cuadrado. `NightLight.SetLevel(noche)` actualiza todas las activas y solo recorre la lista cuando el nivel cambia. La intensidad normal (`baseIntensity`) **se guarda con la escena**: el generador las deja apagadas, y hasta el 2026-12-14 al jugar se leía ese 0 y no se encendían nunca (en las capturas del editor sí).

## `LightFlicker`
Bombilla con mal contacto (la vivienda trap deteriorada, la tienda de licores de la franja): a ratos baja a `Lowest` (0.3) de su intensidad. No toca `Light.enabled`, que es de `TrapFlat` y `ShopInterior`. Con `Configure(renderer, material)`, el brillo del tubo baja a la vez que la luz (bloque de propiedades: el material compartido no cambia). `Level(segundo)` es puro y se testea en EditMode.

## `WindowGlow`
Va en el cristal de las ventanas falsas de los pisos trap (2026-12-07). El brillo del cristal y su luz siguen la hora con el mismo nivel que las farolas (`WindowGlow.SetLevel`, lo llama `WeatherSystem`): gris frío de día (`Day`) y naranja de farola de noche (`Night`), siempre por debajo de 0.8 para que no salga quemado.

Dentro de un piso trap `WeatherSystem` apaga el sol (`TrapFlat.AnyAround`).

**Limitaciones del tiempo:**
- No hay charcos que se formen ni nieve que cuaje.
- No hay sonido, rayos ni viento que mueva cosas.
- Las ventanas de los edificios no se encienden de noche.
- La lluvia no se ve iluminada por las farolas.

## Capas y marcas de obstáculos
- `GameLayers`: capa 2 (`Ignore Raycast`, el jugador), capa 6 (`Vehiculo`, todos los coches conducibles) y capa 7 (`Npc`, "Personaje": los NPC). La cámara ignora las tres; la escalada, la cobertura y las balas solo la 2.
- `SolidVisual`: en un objeto cuyos colliders no tienen `Renderer` al lado porque el modelo está en los hijos (los coches). `SolidVisual.IsVisible(collider)` es la regla común de escalada y cobertura (Renderer o `SolidVisual`; ni triggers ni WheelCollider). `SolidVisual.IsSeeThrough(collider)` dice si se ve a través: `NoCover`, o material con `_AlphaClip` (verjas, mallas, barandillas caladas).
- `NoClimb`: no se escala aunque se vea (un pretil).
- `NoCover`: no sirve de cobertura aunque se vea y sea opaco.

## `WorldStreaming` y `StreamingMath`: carga por zonas
Lo coloca el generador (`CargaPorZonas`; ver [Editor/Docs/carga-por-zonas.md](../../Editor/Docs/carga-por-zonas.md)). Cada 0.2 s pone cada celda de 40 m según su distancia a la cámara: hasta `detail` todo, hasta `far` solo lo grande y más allá nada (ni luces). Los radios salen del final de la niebla del momento (`StreamingMath.Radii`): de día, unos 143 y 285 m; de noche, unos 105 y 215 m. La cámara dibuja hasta el final de la niebla más 30 m (`FarClip`). Los cambios se reparten a `budgetPerFrame` (4000) renderers por fotograma. **Apagar objetos (`hideFarObjects`) está desactivado por defecto**: medido, no ahorraba CPU (ver la medición en el doc del editor); lo que queda activo es el recorte de la cámara y las luces.
- `Forget(renderer)`: lo llama quien apague un renderer a propósito (`BreakableFence`), para que la carga no lo vuelva a encender.
- Las luces con `NightLight` se apagan con `NightLight.SetInRange`, que se combina con el día y la noche; las demás, con `Light.enabled`.
- Tests: EditMode `StreamingTests` (radios, niveles, distancia a la celda). Medición: PlayMode `PerformancePlayTests`.

## Semáforos para peatones (2026-11-29)

`TrafficLight.All` (los activos), `TrafficLight.Nearest(p, range)` y `PedestrianSignal(alongX)`: si el muñeco está en verde para quien cruza en esa dirección. Lo usan los NPC para esperar en el bordillo (`NpcBrain.Crossing.cs`).

## Interiores cerrados (`IndoorVolume.cs`, 2026-12-01)

Caja de un interior (las trap houses, los pisos trap y su pasillo, lejos del mapa). Con la cámara dentro de una, `WeatherSystem` apaga la lluvia y la nieve (sus partículas siguen a la cámara y se veían caer dentro). `IndoorVolume.Inside(punto)`.

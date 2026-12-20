# Vehicles: `VehicleController.cs`, `VehicleLock.cs`, `CarDoor.cs`, `CarDamage.cs` y `CarRadio.cs`

Coche físico: `Rigidbody` (`[RequireComponent]`) con `WheelCollider` por rueda.

## Estado
- `HasDriver`: solo con conductor se lee el input. Sin conductor las ruedas quedan frenadas con `brakeTorque`.
- **Aparcado (`Parked`, rendimiento, 2026-12-01)**: sin conductor ni IA y quieto 1.5 s, el coche pasa a cinemático, apaga sus WheelColliders y no hace nada por fotograma (ni física, ni ruedas visuales, ni sonido). Se despierta (`Wake`) con `SetDriver(true)`, con `SetAutoInput`, con un golpe (`OnCollisionEnter`) o cuando un coche conducido pasa a menos de `WakeRadius` (14 m) más lo que recorre en un segundo (lo mira cada 0.2 s el coche conducido); no se aparca si hay uno conducido a 1.5 veces esa distancia. Con ~340 coches conducibles en la escena, simularlos todos costaba ~8 ms por fotograma y ~65 KB de basura (`WheelCollider.GetGroundHit` asigna memoria: ahora se llama una vez por rueda y paso, y las barras estabilizadoras reutilizan el resultado). Las balas no empujan a los aparcados (solo empujan cuerpos no cinemáticos). Todo lo que mueva un coche por la física sin conducirlo tiene que llamar antes a `Wake()`.
- `SetDriver(bool)`: lo llama `VehicleEntry`.
- `ExitPoint`: dónde aparece el jugador al bajar. Si no está asignado, es el propio transform.
- `All`: lista estática de los coches activos (se apuntan en `OnEnable`), para que `VehicleEntry` busque el más cercano.
- `ForwardSpeed`: velocidad con signo en m/s a lo largo de `forward` (usa `Rigidbody.linearVelocity`, la API de Unity 6).

## Conducción (`FixedUpdate`)
Petición del usuario (2026-11-17): «cuesta mucho girar». El coche lleva ayudas tipo arcade (como un GTA), con los números en `VehicleMath` (lógica pura):
- `Move.y` es el acelerador y `Move.x` la dirección. Si el acelerador va en contra del sentido de la marcha (|v| > 1 m/s), **frena** en vez de acelerar; casi parado, ese mismo input pone marcha atrás.
- **Volante suavizado** (`VehicleMath.SmoothSteer`): con el teclado va al tope en ~0.3 s (`steerRate` 3.5/s) y vuelve al centro o cambia de lado más deprisa (`steerReturnRate` 6/s). `Steer` lo expone.
- **Ángulo de las ruedas** (`SteerLimit`): 36° parado, bajando hasta 15° a 32 m/s (antes, 32° → 10° a 30 m/s).
- **Agarre**: rigidez de los neumáticos más alta (`forwardGrip` 1.6, delanteras 2.1, traseras 1.9) y, con el freno de mano, las traseras bajan a 0.7 para derrapar.
- **Ayuda al giro** (`yawAssist`): empuja la rotación del coche hacia la que pide el volante según el modelo de bicicleta (`TargetYawRate`: v·tan(δ)/batalla, como mucho 2.3 rad/s). Sin ella el coche se iba de morro. No actúa con el freno de mano (para poder cruzarlo) ni casi parado.
- **Agarre lateral** (`lateralGrip` 2.2/s): frena el deslizamiento de lado; con el freno de mano, muy poco.
- **Apoyo aerodinámico** (`downforce`, ∝ v²) y **barras estabilizadoras** (`antiRoll` 7000) en cada eje: menos balanceo y menos vuelcos.
- `Handbrake` aplica `handbrakeTorque` solo a las ruedas marcadas con `handbrake`.
- `SetAutoInput(move, handbrake)` / `ClearAutoInput()`: conducir sin teclado (los tests y, más adelante, conductores NPC).
- En `Update`, los visuales de las ruedas copian `GetWorldPose` de su collider.

## Sonido
Todo con `ProceduralSfx` (generado en código), en `AudioSource` 3D del coche:
- **Motor** (`EngineLoop`): arranca al subir el conductor y se apaga al bajar; el tono sigue el régimen de una caja automática de 4 marchas (`VehicleMath.EngineRpm`, cambia cada 9 m/s) y el volumen, el acelerador; los dos cambian poco a poco, sin saltos de tono al cambiar de marcha (2026-12-20).
- **Derrape** (`SkidLoop`): según lo que patinan las ruedas (`Slip`, de `WheelHit`).
- **Golpes** (`Crash(fuerte, variante)`): al chocar a más de 2.5 m/s, más fuerte cuanto más rápido; desde 7 m/s suena a choque (chapa y cristales) y por debajo, a toque. Hasta el 2026-12-20 ni los golpes ni el portazo se oían: su fuente se creaba con volumen 0.
- **Puertas** (`CarDoor`) al subir y bajar, y **claxon** (`HornLoop`) mientras se mantiene **H** (`GameInput.Horn`).
- Los coches del tráfico llevan su propio motor, más bajo y solo de cerca (`TrafficCar`).

## Romper cosas
Al chocar, si lo que toca es un `Breakable` (vallas, señales, farolas…) y va lo bastante rápido, lo rompe y recupera casi toda la velocidad que llevaba antes del golpe. Ver `Scripts/Destruction/README.md`.

## Ruedas (`Wheel`)

| Campo | Significado |
|---|---|
| `collider` | El `WheelCollider` |
| `visual` | Pivote visual; su eje X tiene que ser el eje de giro (el cilindro va rotado 90° en Z dentro del pivote) |
| `steer` / `drive` / `handbrake` | Si gira, si recibe tracción y si le afecta el freno de mano |

El coche del prototipo tiene **tracción trasera**: dirección en las delanteras, tracción y freno de mano en las traseras.

## Valores del prototipo
Masa según el modelo (sedán 1400 kg, coupé 1350, todoterreno 1900, furgoneta 2000) y centro de masas en (0, 0.4, 0). Ruedas de radio 0.38 m, suspensión de 0.25 m, muelle 35000 y amortiguador 4500.

## Modelo
Todos los coches que se conducen salen de `PrototypeSceneBuilder.MakeDrivable` (en `Editor/PrototypeSceneBuilder.Cars.cs`): el del jugador y **todos los aparcados**. El modelo visual del coche del jugador es el sedán de `Editor/PrototypeSceneBuilder.Cars.cs` (`CarModel` y `CarWheel`), y la física es la de este script. Las ruedas visuales son pivotes con el eje X como eje de giro; sus radios dejan ver que giran.

## Crear un coche
- **Desde código de editor**: añade el componente y llama a `Configure(Wheel[], Transform exitPoint)`. Es lo que hace `PrototypeSceneBuilder.MakeDrivable`.
- **A mano**: rellena `wheels` y `exitPoint` en el inspector.

En los dos casos, pon el coche en la **capa 6 (`Vehiculo`, `GameLayers.Vehicle`)**: la cámara no choca con él, pero se escala, se cubre y recibe balas. Si sus colliders no están en objetos con `Renderer`, añade `SolidVisual` en la raíz para que cuenten como visibles.

## `VehicleLock.cs`
Cerradura de los coches que no son del jugador (los aparcados la llevan; el del jugador, no). Cerrado, no se sube sin más: `VehicleEntry` llama a `Force(dt)` mientras se mantiene F, y devuelve true al abrirse tras `forceSeconds` (2.5 s). `ResetForce()` pierde lo forzado. `Progress` (0–1) para la barra del HUD. Al abrirse queda abierto y, con `alarmChance` (35 %), suena la alarma (`ProceduralSfx.CarAlarm`) `alarmSeconds` (10 s). `Configure(locked, seconds, alarmChance)` lo usan el generador y los tests.

## Atropellos (2026-11-28)
En `OnCollisionEnter`, antes que nada, si lo que toca es un NPC (`NpcBrain`): `npc.RunOver(coche, velocidad, punto)`. Si pasa de 2 m/s, el NPC sale volando y el coche **no se para** (vuelve a la velocidad de antes por 0,93). Más despacio, el NPC es un obstáculo normal. Ver `Scripts/NPC/README.md`.

## `CarDamage.cs` (daños que se ven)
Lo añade `VehicleController` en Awake. Los choques de más de 3.5 m/s **abollan** la carrocería, el habitáculo, el capó y los faldones: se hunden los vértices cerca del punto del golpe (`CarDamageMath.DentDepth`: 1 cm por m/s de más, hasta 18 cm; radio de 35 a 90 cm; caída suave). La primera vez el coche se hace una copia propia de la malla (las demás copias no se abollan). A partir de 11 m/s (~40 km/h) o con un tiro por encima de 1 m (`BulletHit`), **se rompen los cristales**: el hueco del cristal del habitáculo pasa a `CristalRoto` (claro y mate) y saltan unos trozos. Las mallas de los coches tienen que ser legibles (`isReadable`), si no, no se abollan.

## `CarRadio.cs` (la radio, 2026-11-28)
Va en el jugador (la añade `VehicleEntry`). Solo suena conduciendo. **N** (cruceta abajo) cambia de emisora: **Tus temas** (los grabados en el estudio, `MusicCareer.Tracks`, cada uno con su tempo `RadioMath.TrackBpm` de 128 a 158 bpm; sin temas, avisa), **Radio del barrio** (beats de otros) y apagada. Cada tema dura 45 s y es un `ProceduralSfx.DrillBeat` en bucle; el nombre sale arriba 3 s.

## Modelos (`PrototypeSceneBuilder.Cars.cs`)
Sedán, coupé, todoterreno, furgoneta y, desde 2026-11-28, **pickup** de cabina sencilla con caja abierta (fondo oscuro y portón marcado). Salen al azar en los aparcados (12 %), en el tráfico y en la autopista.

### Daño progresivo (2026-12-02)
- `CarDamage.Damage` (0–1) acumula cada golpe (`CarDamageMath.DamageFrom`: (v − 3.5) / 55). Persiste mientras exista el coche.
- Las abolladuras se suman pero cada vértice se hunde como mucho 30 cm (`MaxVertexDent`, guarda los vértices originales; mallas con `MarkDynamic`).
- **Paragolpes**: se mete (hasta 16 cm) y se tuerce; con golpes de 16 m/s o más, cuelga. **Faros y pilotos** a menos de 70 cm del golpe se rompen desde 7 m/s (`BrokenLamps`, material `FaroRoto`).
- **Humo** del capó (`Smoking`, un solo ParticleSystem por coche, se crea al hacer falta): gris desde 0.4, negro desde 0.75.
- Al chocar con un coche del tráfico o de la autopista, también se abolla el otro (`VehicleController.DentOther`).

## `CarDoor.cs` (puerta del conductor, 2026-12-03)
La puerta del conductor de cada coche que se conduce (la pone `MakeDrivable`): la hoja `PuertaConductor` del modelo, que gira sobre la bisagra de delante (`Open01` de 0 a 1, `OpenAngle` 68°; suena el clac al abrirse), y las medidas de ese lado en el espacio del coche (chapa, juntas, cintura, suelo, asiento). Da en el mundo: `HandleWorld` (tirador), `LockWorld` (cerradura), `InnerPullWorld` y `OuterPushWorld` (de dónde se tira o se empuja para cerrar), `StandToOpen`, `StandAside`, `StandInOpening`, `StandToClose`, `SeatRoot`, `SeatHip`, `SeatHeight`, `WheelCenter`, `Corner(delante, lado)`, `Outward` y `Forward`. `OnLeaf(punto)` lleva un punto de la hoja cerrada a donde esté ahora. La mueve `VehicleEntry` fotograma a fotograma; `Pulse()` la abre y la cierra sola (los agentes de `PoliceCar` y la banda de `GangCar` al bajar o subir). Solo tiene `Update` mientras hace `Pulse` (hay cientos de coches). Sin generador (coches de prueba), `CarDoor.For(coche)` la crea y estima las medidas con las cajas de colisión y las ruedas, sin hoja. `VehicleController.SetDriver(con, doorSound)` y `PlayDoorSound()`: el portazo suena al cerrar la puerta, no al empezar a bajar.


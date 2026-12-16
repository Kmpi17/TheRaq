# Interaction: `VehicleEntry.cs`, puertas (`HingedDoor.cs`, `DoorMath.cs`) y F a pie

## Subir y bajar del coche (`VehicleEntry.cs`, rehecho el 2026-12-03)

Va en el **jugador**. Sube y baja de los coches con `Interact` (F) por la **puerta del conductor de verdad** (`Scripts/Vehicles/CarDoor.cs`). Petición del usuario: antes se teletransportaba a la puerta, el clip «Entering Car» lo elevaba, flotaba y aparecía sentado; y al forzar salía mirando hacia atrás o metido en el coche. Ahora todas las posiciones salen del coche en cada fotograma y no se usan esos clips. Detalle de las poses en [`Scripts/Player/Docs/coche-y-puertas.md`](../Player/Docs/coche-y-puertas.md).

### Etapas (`Stage`, `Current`, `StageT`, `StageTime`)
| Etapa | Qué hace | Duración |
|---|---|---|
| `Approach` | Anda (2.3 m/s, con el `CharacterController`: choca) hasta `CarDoor.StandToOpen`, junto al canto de la puerta. Si está al otro lado o delante/detrás, rodea el coche por las esquinas (`CarDoor.Corner`, a 0.75 m de la chapa). Si no avanza en 0.7 s (algo tapa el lado del conductor), lo deja y el HUD dice «No hay sitio junto a la puerta del conductor» (`BlockedAt`) | lo que ande |
| `Force` | Solo si el coche es ajeno (`VehicleLock` cerrado) y con F mantenido: fuerza la cerradura (`VehicleLock.Force`). Soltar F (o el menú, morir) lo corta y se pierde lo forzado | `forceSeconds` (2.5 s) |
| `Open` | La izquierda al tirador; da un paso atrás rápido a `StandAside` (fuera del barrido) y la puerta se abre detrás de la mano (smoothstep, 68°) | 0.7 s |
| `StepIn` | Se mete en el hueco (`StandInOpening`), de cara al coche | 0.35 s |
| `Sit` | Sin cápsula y emparentado al coche: baja la cadera (`SitBlend`) girándose hacia delante, se desliza al asiento (`SeatRoot`) agarrado al marco del techo | 0.7 s |
| `Close` | Tira del marco de la ventanilla (`InnerPullWorld`) y la puerta se cierra con rebote (`DoorMath.Close`); entonces `EnterVehicle`: portazo, volante y cámara de coche | 0.45 s |
| `Seated` | Conduciendo. El cuerpo no se ve, pero el animador sigue con la pose de sentado (manos al volante, que giran con él) para que al bajar no haya saltos | — |
| `ExitOpen` | Renderers encendidos, sentado; la izquierda empuja la puerta | 0.45 s |
| `ExitOut` | Gira hacia fuera, se desliza al hueco y se levanta; al final, cápsula y sin padre | 0.7 s |
| `ExitStep` | Sale del barrido de la puerta a `StandToClose`, de cara a ella | 0.35 s |
| `ExitClose` | La empuja con la derecha (`OuterPushWorld`); portazo | 0.45 s |

- **F** a pie con un coche cerca: `BeginBoarding` (abierto: la secuencia entera con un toque; cerrado: con F mantenido, `Approach` + `Force`). **F** conduciendo: `ExitAnimated`. Si el coche va a más de 3 m/s, está volcado o no cabe el jugador junto a la puerta (`Physics.CheckCapsule`), sale de golpe por `ExitPoint` como antes.
- Se corta (`Abort`) al morir, si el coche se lo lleva otro o soltando F mientras va a forzar: queda de pie fuera, con la cápsula y la puerta cerrada.
- `HandGoal(mano, out muñeca)`: dónde va cada mano en cada etapa (tirador, cerradura, marco, volante). `ForceRhythm` (puro): rachas de hurgar y pausas en las que prueba el tirador. `GlanceYaw`: forzando, mira por encima del hombro de vez en cuando.
- Compatibles con lo de antes: `Forcing` (etapa `Force`), `Aligning` (`Approach` para forzar), `ForceProgress`, `ForceHandle` (la cerradura), `ForceNormal`, `Entering`, `Nearby`, `Boarding` (subiendo o bajando).
- `BoardAnimated(coche)` y `ExitAnimated()`: la secuencia sin teclado (tests). `EnterVehicle`/`ExitVehicle`: instantáneos (tests, misiones): `EnterVehicle` sienta al jugador en `SeatRoot` si el coche tiene `CarDoor`.
- Mientras sube o baja, `PlayerCombat` no apunta ni pega (`CanAct`) y el HUD no da avisos (salvo la barra de forzar, también de camino).

### `EnterVehicle(vehicle)` / `ExitVehicle()`
`EnterVehicle`: `SetDriver(true)`, apaga `CharacterController`, `PlayerMovement` y los `Renderer`, emparenta al coche (en el asiento) y pone la cámara de coche. `ExitVehicle`: `SetDriver(false)`, desemparenta, lo pone en `vehicle.ExitPoint` (solo con el yaw), enciende el control a pie y devuelve la cámara.

`static FindNearest(from, candidates, range)`: el coche libre más cercano (pura). `followCamera` se busca con `FindAnyObjectByType<ThirdPersonCamera>()` si no está asignada.

### Asaltar un coche del tráfico (2026-12-16)
- `NearbyTraffic`: el coche del tráfico que se puede asaltar más cercano (`TrafficCar.CanBeJacked`, `FindJackable`), si está más cerca que cualquier coche libre. El HUD avisa: «F: sacar al conductor y robar el coche».
- F o `Carjack(car)`: `TrafficCar.Hijack()` lo para y lo deja como coche conducible; luego la secuencia de siempre con una fase más entre `Open` y `StepIn`:
  - **`PullOut`** (`PullOutSeconds` 0.95 s): se echa hacia el hueco con las dos manos al cuello de la ropa del conductor (`HandGoal`) y, en `GrabAt`, lo saca: `NpcPopulation.SpawnDriver` (un civil o, en territorio de una banda, a veces uno de los suyos, armado o no) y `NpcBrain.PullFromCar` lo tiran fuera y atrás (`ThrowOut`, `ThrowBack`, `ThrowUp`). Las manos siguen su pecho un momento y el cuerpo hace el mismo tirón que al abrir la puerta (`Car Door Pull`).
  - El tirón avisa a `NpcAlerts.Hit` y a `WantedSystem.CarTheftAt`: los agentes que lo ven lo denuncian y los civiles que lo ven pueden llamar.
- Si se corta antes de sacarlo (no hay sitio, muere, abre un menú), el conductor se baja solo (`ReleaseDriver`, con su puerta) y huye.
- `LastJackedDriver`: el último conductor sacado (para los tests).

### Limitaciones
- Solo se sube por la puerta del conductor (no hay pasajeros ni se pasa por el asiento del copiloto).
- La puerta abierta no choca con nada: si el coche está pegado a una pared, la hoja la atraviesa (el jugador no: si no cabe, no sube).
- La búsqueda recorre `VehicleController.All` cada fotograma.

## Puertas con bisagras (`HingedDoor.cs`, `DoorMath.cs`, 2026-12-03)
Petición del usuario: las puertas de las trap houses tienen que girar sobre sus bisagras hacia el lado que toque, rápido y natural, sin desaparecer ni desplazarse, y con transición entre abrir, entrar y cerrar.
- `HingedDoor` (`Interactable`): la hoja cuelga de un pivote en el canto de las bisagras (`Configure(pivote, ángulo, dirección de la hoja, ancho, hacia dentro, casa, radio)`, lo pone el generador) y abre siempre hacia dentro. **F** abre o cierra: el jugador se para 0.4 s de cara al tirador y alarga la mano (`PlayerReach`, lo pinta `PlayerAnimator`); si está dentro, en el barrido de la hoja, da un paso al lado (`DoorNudge`, se añade solo al jugador). La hoja va 0.12 s por detrás de la mano.
- Abierta por el jugador, **se cierra sola** cuando ha pasado al otro lado y se ha alejado del vano (0.6 s libre); si no pasa, se queda abierta hasta F o hasta que se aleja 8 m. Los NPC (capa 7 con la cápsula a menos de 0.75 m del centro del vano; el vendedor de la entrada está a 1.27 m y no la sujeta) la abren al llegar y se cierra 1.5 s después de irse. Abrirla hace un ruido flojo para la trap house (`TrapHouse.Noise`).
- Collider de la hoja solo con la puerta cerrada; chirrido al abrir y pestillo al cerrar (`ProceduralSfx.DoorCreak`, `DoorLatch`).
- `DoorMath` (puro, tests en `DoorTests`): `Open` (sale deprisa y se pasa un 6 % del tope), `Close` (acelera y rebota contra el marco), `Slam` (patada: al tope en 0.12 s y dos rebotes) y `SignedOpenAngle` (signo del giro para que una hoja abra hacia un lado).

## `Interactable.cs` y `PlayerInteractor.cs`
Cosas que se usan con F a pie, aparte de los coches (ascensor, armario, caja fuerte: ver `Scripts/Home/`).
- `Interactable` (abstracta): `Radius`, `Prompt` (texto del aviso) e `Interact(player)`. Se apuntan en `Interactable.All`. `FindNearest(from, candidates)` da el más cercano dentro de su radio, en horizontal y a menos de 2 m de altura (es pura, se testea sin escena).
- `PlayerInteractor` (en el jugador): cada fotograma, a pie y sin menú, elige `Focused` (el HUD enseña su `Prompt`) y lo usa con F. `Teleport(destino)`: fundido a negro (0.35 s), mueve al jugador, gira la cámara (`ThirdPersonCamera.SetYaw`), 0.5 s en negro y vuelve la imagen; mientras, `PlayerMovement.Locked`.
- **Prioridad de F**: con un `Interactable` a mano, mientras se viaja o en el fotograma en que se usó (`UsedFrame`) o se cerró un panel (`MenuInteractable.LastClosedFrame`), `VehicleEntry` no hace nada.

## Patada (`PlayerKick.cs`, 2026-12-01)

En el jugador (lo añade `BreachDoor` la primera vez): `Kick(dirección, alImpactar)` bloquea el movimiento 0.8 s, pone de pie y llama a `alImpactar` a los 0.36 s. `PlayerKick.Pose` da la pierna derecha (cadera, rodilla e inclinación) para `PlayerAnimator`. No hay clip de patada en `Assets/animations`: es procedural.


## Alcance de F (2026-12-01)
Petición del usuario: costaba encontrar dónde pulsar F. `Interactable.UseReach` da a todo lo fijo (puertas, mostradores, ascensores, sitios que registrar, cuerpos) un alcance mínimo de `MinReach` (2.2 m) aunque su `radius` sea menor; lo que va pegado a un NPC (`StealthTakedown`, `MugTarget`) lo sobreescribe con su radio justo. `FindNearest(from, candidates, forward)` prefiere lo que tienes delante: lo de detrás cuenta como si estuviera al doble de distancia.

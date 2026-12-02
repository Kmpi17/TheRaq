# Interaction: `VehicleEntry.cs`

Va en el **jugador**. Gestiona subir y bajar de los coches con `Interact` (F).

## Flujo
- **A pie**: cada fotograma, `FindNearest` busca el `VehicleController` libre más cercano dentro de `enterRange` (3.5 m) en `VehicleController.All` (`Nearby`, para el aviso del HUD).
  - **F** con un coche abierto (el del jugador, o uno ya robado): `EnterVehicle`.
  - **F** con un coche ajeno (`VehicleLock` cerrado): empieza a **forzar la puerta** (`Forcing`, `ForceProgress`). Bloquea el movimiento, se coloca frente a la puerta del conductor en 0,35 s (`Aligning`, el tiempo no cuenta hasta entonces) y forcejea a tirones con las manos en el tirador (`ForceHandle`, `ForceNormal`, `Pull`; animación en `Scripts/Player/Docs/animacion.md`). Hay que **mantener F** los `forceSeconds` del coche (2.5 s); suena un traqueteo. Si se suelta F, se abre el inventario, se muere o alguien se lleva el coche, se pierde lo forzado. Al terminar, la cerradura queda abierta para siempre, a veces salta la alarma (35 %, 10 s) y entra.
- **F conduciendo**: llama a `ExitVehicle`.
- **Con animación** (2026-11-28): con F (y al acabar de forzar) no se entra de golpe: el jugador se pone en la puerta de cara al coche y hace el tramo de sentarse de «Entering Car» (0.42–0.6 del clip, en `EnterSeconds` 0.85 s, `Entering`) y entonces llama a `EnterVehicle`; al bajar con F hace el de levantarse de «Exiting Car» (0.3–0.6, `ExitSeconds` 0.75 s) sin poder andar. Sin los clips, como antes. `EnterVehicle`/`ExitVehicle` llamados a mano (tests, misiones) siguen siendo instantáneos. También añade `CarRadio` al jugador.

### `EnterVehicle(vehicle)`
No hace nada si ya está conduciendo o si el coche tiene conductor. Si no:
1. Marca el coche con `vehicle.SetDriver(true)`.
2. Desactiva el `CharacterController`, el `PlayerMovement` y todos los `Renderer` hijos. El GameObject **sigue activo** para poder detectar F y salir.
3. Emparenta el jugador al coche en la posición (0,0,0) local.
4. Cambia la cámara con `followCamera.SetTarget(vehicle, Vehicle)`.

### `ExitVehicle()`
1. Marca el coche con `SetDriver(false)`, con lo que queda frenado.
2. Desemparenta al jugador y lo coloca en `vehicle.ExitPoint`, solo con el yaw.
3. Reactiva el control a pie y los renderers.
4. Devuelve la cámara al jugador en modo `OnFoot`.

## API pública
- `CurrentVehicle`, `IsDriving`
- `EnterVehicle(VehicleController)`, `ExitVehicle()`
- `static FindNearest(Vector3 from, IEnumerable<VehicleController>, float range)`: es pura, se puede testear sin escena.

`followCamera` se busca con `FindAnyObjectByType<ThirdPersonCamera>()` si no está asignada.

## Limitaciones conocidas (prototipo)
- No comprueba si el `ExitPoint` está dentro de una pared.
- No hay animación de entrar o salir, ni puertas.
- La búsqueda recorre `VehicleController.All` cada fotograma (unos 50 coches). Con mucho tráfico convendrá un `OverlapSphere` o una rejilla.
- Robar no tiene consecuencias todavía (no hay policía ni testigos); la alarma solo suena.

## Bloqueos
No se sube al coche con el inventario abierto (`GameUi.MenuOpen`) ni con `PlayerMovement.Locked` (escalando, en cobertura o muerto). Al subir se apaga el CharacterController: la cobertura se suelta sola y el combate, la escalada y el HUD de mira dejan de actuar.

## `Interactable.cs` y `PlayerInteractor.cs`
Cosas que se usan con F a pie, aparte de los coches (ascensor, armario, caja fuerte: ver `Scripts/Home/`).
- `Interactable` (abstracta): `Radius`, `Prompt` (texto del aviso) e `Interact(player)`. Se apuntan en `Interactable.All`. `FindNearest(from, candidates)` da el más cercano dentro de su radio, en horizontal y a menos de 2 m de altura (es pura, se testea sin escena).
- `PlayerInteractor` (en el jugador): cada fotograma, a pie y sin menú, elige `Focused` (el HUD enseña su `Prompt`) y lo usa con F. `Teleport(destino)`: fundido a negro (0.35 s), mueve al jugador, gira la cámara (`ThirdPersonCamera.SetYaw`), 0.5 s en negro y vuelve la imagen; mientras, `PlayerMovement.Locked`.
- **Prioridad de F**: con un `Interactable` a mano, mientras se viaja o en el fotograma en que se usó (`UsedFrame`) o se cerró un panel (`MenuInteractable.LastClosedFrame`), `VehicleEntry` no hace nada.

## Patada (`PlayerKick.cs`, 2026-12-01)

En el jugador (lo añade `BreachDoor` la primera vez): `Kick(dirección, alImpactar)` bloquea el movimiento 0.8 s, pone de pie y llama a `alImpactar` a los 0.36 s. `PlayerKick.Pose` da la pierna derecha (cadera, rodilla e inclinación) para `PlayerAnimator`. No hay clip de patada en `Assets/animations`: es procedural.


## Alcance de F (2026-12-01)
Petición del usuario: costaba encontrar dónde pulsar F. `Interactable.UseReach` da a todo lo fijo (puertas, mostradores, ascensores, sitios que registrar, cuerpos) un alcance mínimo de `MinReach` (2.2 m) aunque su `radius` sea menor; lo que va pegado a un NPC (`StealthTakedown`, `MugTarget`) lo sobreescribe con su radio justo. `FindNearest(from, candidates, forward)` prefiere lo que tienes delante: lo de detrás cuenta como si estuviera al doble de distancia.

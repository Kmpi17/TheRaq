# Camera: `ThirdPersonCamera.cs`

Cámara orbital propia (no usa Cinemachine) que va en `Main Camera`. Se actualiza en `LateUpdate`, después de que se muevan el jugador y el coche.

## Funcionamiento
1. Acumula `yaw` y `pitch` a partir de `LookMouse × mouseSensitivity` y `LookStick × stickSpeed × dt`. El pitch se limita según el perfil.
2. **En modo `Vehicle`**: si no se mueve la cámara durante `autoAlignDelay` s, el yaw vuelve solo hacia la parte trasera del coche a `autoAlignSpeed` °/s.
3. Calcula el pivote (`target.position + up × height`; a pie, menos el `crouchFollow` (60 %) de lo que el CharacterController del jugador está por debajo de `PlayerMovement.StandHeight`, así que baja con él agachado y en cobertura baja, suavizado) y lanza un `SphereCast` hacia atrás. Si choca con una pared, acerca la cámara.
3b. **Hombro** (2026-11-28): a pie la cámara va siempre algo desplazada a un hombro (`walkShoulder` 0.35 m; al apuntar, `aimShoulder`). X / cruceta abajo cambia de hombro (`LeftShoulder`), suavizado. En cobertura, al llegar a un borde, se pone sola en el hombro de ese lado (`PlayerCover.EdgeDirection`).
3c. **Sensación** (2026-11-30):
   - **Campo de visión con la velocidad:** esprintando, hasta `sprintFov` (5°) más; en el coche, hasta `vehicleFov` (9°) más a toda velocidad. Apuntando, no.
   - **Vaivén al esprintar:** la cámara se mece con los pasos (`sprintSway`, 3,5 cm de lado y algo de inclinación).
   - **Sacudida:** `ThirdPersonCamera.Shake(cantidad)`, que se suma y se apaga en medio segundo; apuntando, a un tercio.
     - Disparos: `PlayerCombat.Shoot`, según el daño y los perdigones.
     - Recibir: 0,45 un balazo, 0,25 lo demás.
     - Choques con el coche: `VehicleController.Impact`, según la velocidad.
   - `AimRay` va sin la sacudida ni el vaivén, así que la mira no se mueve.
4. Gestiona el cursor: se bloquea al empezar, Esc lo suelta y un clic lo vuelve a bloquear.

## API
- `SetTarget(Transform target, Mode mode)`: la usa `VehicleEntry` para cambiar entre el jugador (`OnFoot`) y el coche (`Vehicle`).
- `SetAiming(bool)`: solo a pie. Pasa en unos 0.15 s (`aimBlendSpeed`) al perfil `aim`, al hombro: el pivote se aparta `aimShoulder` (0.6 m) hacia el hombro elegido, sin meterse en paredes. El campo de visión baja a `aimFieldOfView` (46°) y la sensibilidad a `aimSensitivity` (×0.6).
- `LeftShoulder`: hombro de la vista al apuntar (derecho por defecto). `SwapShoulder` (X, cruceta ↓) lo cambia a pie; el paso de un lado al otro es suave (`shoulderSwapSpeed`, unos 0.3 s) y pasa por el centro. No se guarda en la partida.
- `AddRecoil(up, side)`: retroceso de un disparo, en grados.
- `AimRay`: rayo por el centro de la pantalla, donde está la mira.
- `Yaw` y `AimBlend`.
- Con `GameUi.MenuOpen` no se mueve la vista ni se bloquea el cursor.

## Perfiles (`Profile`)

| Perfil | distance | height | pitch |
|---|---|---|---|
| `onFoot` | 4 m | 1.6 m | −30…70° |
| `vehicle` | 7.5 m | 2 m | −10…60° |
| `aim` | 1.9 m | 1.55 m | −50…60° |

## Colisión
`collisionMask` ignora por defecto la capa 2 (`Ignore Raycast`, el jugador), la 6 (`Vehiculo`, todos los coches conducibles) y la 7 (`Personaje`, los NPC), para que la cámara no choque con ellos (`GameLayers`). La escalada, la cobertura y las balas sí ven la capa 6. Los NPC van en la 7; los vehículos, en la 6.

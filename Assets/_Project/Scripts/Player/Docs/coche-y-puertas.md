# Coche y puertas: poses de `PlayerAnimator` (2026-12-03)

Fase 1 del plan del usuario: subir y bajar del coche abriendo la puerta y sin flotar, forzar la cerradura con una pose propia y abrir las puertas de las trap houses con la mano. Las etapas y los puntos los da `VehicleEntry` (ver `Scripts/Interaction/README.md`); aquí se explica cómo los pinta el animador.

## Qué ya no se usa
Los clips de Mixamo «Entering Car» y «Exiting Car» se siguen horneando, pero ya no se reproducen: el clip partía de otra altura de asiento y de otra posición respecto al coche, y por eso el cuerpo se elevaba y flotaba antes de aparecer sentado. Ahora todo es procedural y sale de los puntos del coche en cada fotograma.

## Andar hasta la puerta
`VehicleEntry` mueve la cápsula con `cc.Move` y llama a `PlayerMovement.SetPlanarVelocity`, así que el animador pinta el ciclo de andar normal, con los pies en el suelo (`FootIk`). Esta etapa (`Approach`) no cuenta como `boarding` para el animador: los brazos se balancean como al andar.

## Forzar (`Stage.Force`)
- **Cuerpo:** de cara a la puerta, junto a su canto (`StandToOpen`). Caderas −30° y −14°, rodillas 30° y 24°, tronco inclinado 24° y la cabeza baja hacia la cerradura (`headPitch` 14° − 10° al probar el tirador).
- **Ritmo:** `VehicleEntry.ForceRhythm(t)`, un ciclo de 1.15 s. Hay rachas en las que hurga (`busy`) y pausas en las que prueba el tirador (`probe`); nunca las dos cosas a la vez (lo comprueba `DoorTests`). Cada pocos segundos mira por encima del hombro (`GlanceYaw`, se suma a `headYaw`).
- **Manos (IK de `ArmRig`, `HandGoal`):**
  - La derecha, en puño, lleva un destornillador (`Destornillador`: mango amarillo y punta gris, URP Lit, creado una vez en `BuildTool`) con la punta en la cerradura (`LockWorld`). Se aparta 3 cm al probar y tiembla al hurgar.
  - La izquierda va de canto, apoyada en la chapa por encima y por delante de la cerradura.
- El destornillador solo se ve en esta etapa (`UpdateTool`).

## Abrir, meterse y sentarse
- `Open`: la izquierda (`FingerPose.Handle`) va al tirador (`HandleWorld`), que se mueve con la hoja (`CarDoor.OnLeaf`), así que la mano acompaña la puerta mientras da el paso atrás. El resto del cuerpo, desde 2026-12-14, con el clip *Car Door Pull* ([clips-blender.md](clips-blender.md)).
- `StepIn`: anda al hueco; de cara al coche.
- `Sit`: `SitBlend` sube de 0 a 1 y se aplica después de todas las ramas, como capa final:
  - cadera −84°, rodilla 82° y tronco −10° (echado atrás);
  - el cuerpo baja hasta que la cadera queda a `SeatHeight` (lo que medía el asiento del modelo: clearance + 0.36). La bajada se limita a entre −0.5 y −0.1 m, para que no quede ni levantado ni hundido.
  - la mano libre se agarra al marco del techo.
- `FootIk` se apaga sentado y conduciendo (los pies no buscan suelo dentro del coche).

## Cerrar, conducir y bajar
- `Close` y `ExitOpen`: la mano izquierda va al marco de la ventanilla por dentro (`InnerPullWorld`).
- `Seated`: las manos van al volante a las diez y diez (`WheelHand`) y giran con `VehicleController.Steer`. El cuerpo no se ve, pero la pose se mantiene para que al bajar no haya salto.
- `ExitOut`: lo mismo que `Sit`, al revés.
- `ExitClose`: la mano derecha empuja el canto de la ventanilla por fuera (`OuterPushWorld`).

## Puertas con bisagras
Con F en una `HingedDoor`, `HingedDoor.PlayerReach` da, durante 0.45 s, el tirador del lado del jugador. El animador lleva la mano más cercana ahí (`reachingDoor`, `reachHand`, `reachPoint`, con los dedos en `Handle`). La hoja empieza a girar 0.12 s después, para que la mano llegue antes. Mientras dura, `DoorNudge` bloquea el movimiento.

## Bloqueos
Mientras `VehicleEntry.Boarding` (salvo `Approach`), `PlayerAnimator` no lleva la pistola bajada ni los brazos relajados, y `PlayerCombat.CanAct` es falso.

## Grabaciones
`AnimationCapturePlayTests.RecordCars` (sobre la copia, con `GTACHIRAQ_CAPTURA`) graba con un aparcado de la escena:
- `saltar_coche`;
- `forzar_rodear` (empieza en el lado del copiloto);
- `forzar`, `subir`, `bajar` y `subir_abierto`.

`RecordDoors` graba la puerta de una trap house de nivel 1 (abrir desde fuera, entrar, cierre solo, abrir desde dentro) y la patada a una puerta atrancada. Las hojas están en `ingame/animaciones/v17_puertas_coche_forzar/`. Para grabar la patada, `RecordDoors` vacía y apaga las trap houses (los de dentro mataban al jugador antes).

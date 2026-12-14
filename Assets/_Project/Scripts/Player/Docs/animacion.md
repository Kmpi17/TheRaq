# Animación: `PlayerAnimator.cs` y `AnimationMath.cs`

## Clips de Mixamo (2026-11-22)
Petición del usuario: «he metido una carpeta de animations en Assets, quiero que las implementes». Los FBX de `Assets/animations/` (Mixamo, *Without Skin*, 30 fps, *In Place*) se hornean a nuestro cuerpo de piezas:
1. `AnimationImport` (editor) los importa como **Humanoid** (rotación y altura en la pose; los que no son ciclo, también la posición).
2. `AnimationBaker` (*GTAChiraq > Hornear animaciones*; lo llama también *Construir escena prototipo*) monta un esqueleto oculto con nuestros huesos en T, le hace un `Avatar` humanoide, reproduce cada clip con un `PlayableGraph` y apunta la rotación local de los 15 huesos (`Bone`) a 30 fps. Los ciclos guardan cuánto avanzan por vuelta (`cycleMotion`) y en qué fotograma va adelante el pie izquierdo (`phaseOffset`); se les quita la deriva de la pelvis.
3. Resultado: un `JointClip` por FBX en `Assets/_Project/Resources/Animaciones/` (se versionan). En juego, `JointClips.Get(nombre)`.

**Uso** (`ClipLocomotion`, en `PlayerAnimator` y `NpcAnimator`): la fase avanza con la distancia recorrida entre la zancada del clip, así que los pies no patinan. Mezcla andar/correr/esprintar por velocidad y, apuntando, adelante/de lado (*Pistol Strafe*, espejado para el otro lado)/atrás. Cojeando (`WoundState.Limp`) la fase va deprisa en la pierna herida, la rodilla no se dobla y la pelvis cae de ese lado (o el clip *Injured Walk* si existe). Las piernas toman el clip entero; el tronco, algo menos apuntando; los brazos no apuntan, ni cubren, ni pegan (lo hace el IK). *Jumping Down* da la pose en el aire y el aterrizaje; *Jumping Up*, el impulso al empezar a escalar; *Dying* / *Walking To Dying* (si iba deprisa), la muerte. `HitReaction` da el respingo al recibir: tronco y cabeza hacia la bala, la rodilla cede si es en la pierna, el hombro se va atrás si es en el brazo.

Desde 2026-12-14 hay clips hechos a mano (cojera, puerta del coche, apoyarse, fumar, hablar) y las marchas están pulidas: ver [clips-blender.md](clips-blender.md).

Desde 2026-12-13 también se hacen o retocan en Blender sobre nuestro esqueleto (`blender/animaciones/`, sin retargeting); un clip de Blender con el nombre de un FBX lo sustituye. Para añadir uno: soltar el FBX en `Assets/animations/` (o exportarlo desde Blender), hornear y usarlo por su nombre (`JointClips.First("Nombre", "Alternativa")`). Clips que ya buscan los scripts si existen: `Fast Run`/`Sprint`, `Injured Walk`/`Limping`, `Falling Back Death`.

## Procedural (base)
Animación procedural (sin Animator ni clips): `PlayerAnimator` gira las articulaciones de `Modelo` en `LateUpdate`, después de que el combate coloque la pistola, y cada articulación va hacia su pose con suavizado (`sharpness`). Rehecha el 2026-11-15 a partir de un vídeo del usuario (piernas tiesas, pataleo, brazos rígidos, sin peso ni personalidad) y de datos de la marcha real.

**Ciclo de paso** (`AnimationMath.Gait(phase, move, jog, sprint)`):
- Cada pierna sigue **curvas por claves** (`Cyclic`, Catmull-Rom con 10 claves por ciclo) de la marcha real, distintas al andar, trotar y esprintar: la cadera se flexiona ~25° y se extiende ~10° al andar (más hacia delante que hacia atrás), la rodilla amortigua ~18° al cargar el peso y se dobla ~60° en el vuelo (~100° trotando, ~128° esprintando, con el talón casi al glúteo), y el pie apoya el talón con la punta arriba y despega de punta (`FootL/R`: inclinación respecto al suelo; el tobillo la consigue compensando cadera y rodilla). La derecha va medio ciclo después.
- **Zancadas de cadencias reales** (`WalkStride` 1.7 m, `JogStride` 3.1, `SprintStride` 4.4: ~170 pasos/min trotando a 4.4 m/s y ~195 esprintando). Antes eran 1.4–2.6 m y el trote iba a ~270 pasos/min, un pataleo. La fase avanza con la distancia recorrida, así que los pies no patinan. Mezclas: `jog` de 2.6 a 4.4 m/s y `sprint` de 4.8 a 7.2 m/s; apuntando, agachado o en cobertura siempre se anda.
- Brazos contra su pierna, con el **codo retrasado** (se cierra al ir el brazo adelante y llega tarde: seguimiento), a ~90° trotando. Pelvis: **bota** (abajo en los dobles apoyos al andar; abajo en el apoyo y arriba en el vuelo al correr), **se va sobre la pierna de apoyo** (`SwayX`) y **cae del lado de la que vuela** (`PelvisRoll`); gira con la pierna que avanza y los hombros al revés (`SpineYaw`). Las caderas compensan el desplazamiento y la caída de la pelvis para que los pies no se muevan.
- **En cualquier dirección**: las piernas dan el paso hacia donde se mueve el cuerpo (`SwingAxis`), así que apuntando o en cobertura anda de lado y hacia atrás sin patinar. De lado, la pierna que cruzaría por delante da un paso corto (`SideStepHip`).

**Peso y personalidad** (encima del ciclo):
- **Inclinación**: todo el cuerpo (el `Modelo`, desde los pies) se inclina hacia dentro en las curvas (`bankPerTurn`, hasta 13°), hacia delante al arrancar y hacia atrás al frenar (por la aceleración, suavizada).
- **Aterrizaje**: tras caer, se hunde (caderas, rodillas, tronco) más cuanto más tiempo estuvo en el aire, y se recupera. **En el aire**, una pierna adelantada buscando el suelo y brazos algo abiertos.
- **Cabeza estable**: compensa la inclinación y el giro del tronco y mira al frente, con un leve cabeceo al paso.
- **Quieto**: carga el peso en una pierna (`AnimationMath.WeightShift`: la pelvis se va hacia ella y sube de ese lado, la otra rodilla se suelta, los hombros se inclinan al revés) y lo cambia cada 4.5–9 s; respira; de vez en cuando mira a un lado (18–35°) y vuelve. Brazos relajados, algo separados y con el codo un poco doblado; de base, algo cargado de hombros.
- `swagger` (0–1, 0.6): balanceo de caderas y hombros, cabeceo y brazos algo abiertos.

**Poses**:
- **Apuntando**: piernas abiertas con la izquierda adelantada y rodillas sueltas; la pistola va a la altura de la barbilla con los brazos casi estirados y gira alrededor del hombro con la mira (`PlayerCombat.AimPitch`). El pivote es el **hombro de verdad** (`PlayerAnimator.AimPivotY`): agachado o en cobertura baja la pistola baja con él (antes se quedaba a la altura de pie y, agachado, los brazos se iban por encima de la cabeza).
- **Según el arma** (2026-11-29, `WeaponHold`, ver `Scripts/Combat/README.md`): la pose de apuntar cambia con el arma (el subfusil con la culata al hombro y la cabeza ladeada sobre el arma, la AK y la recortada delante del pecho, el subfusil de bolsillo recogido) y el arma salta al disparar. Las de dos manos bajadas van **cruzadas delante del cuerpo con las dos manos** por IK (corriendo, sobre el pecho con el cañón arriba) en lugar de colgar de una mano; el bate va al hombro. `NpcAnimator` hace lo mismo. Grabado en `ingame/animaciones/v10_armas_modelos_y_poses/` (antes y después).
- **Pistola bajada**: va en la mano derecha (la coloca `PlayerAnimator`, cañón adelante y abajo) y ese brazo se balancea algo menos, con el codo más doblado. Antes la mano iba por IK a un punto fijo y el brazo iba tieso al correr.
- **Escalando** (`PlayerClimb.CurrentKind`, `EdgeY`, `EdgePoint`, `ClimbForward`, `Progress`): las dos manos agarran el borde por IK mientras los pies buscan apoyo en la pared; cerca del borde, una rodilla sube y el pecho se echa encima; ya arriba, se endereza. Al **saltar una valla o un coche**, la mano izquierda se apoya en lo alto, las piernas van recogidas y el otro brazo va **adelantado y algo arriba** (antes, en cruz). La pistola se oculta mientras se escala.
- **Agachado (C)**, fuera de la cobertura: pelvis 0.32 m más baja, muslos casi horizontales, un pie algo adelantado y las manos sobre las rodillas. Al moverse, el ciclo de andar va **encima** de esa pose (`hipSwing`), con pasos cortos (`CrouchStride`, 0.8 m por ciclo). Apuntando agachado, el tronco y la cabeza siguen la mira.
- **En cobertura** (alta: de lado contra la pared, brazos recogidos; asomándose, de cara; baja: agachado, con pasitos de lado) y **muerto** (brazos abiertos; `PlayerVitals` tumba el modelo).
- **IK de brazo** (desde 2026-11-30 con `ArmRig`: la palma al mango y la mano orientada, ver [manos.md](manos.md); `SolveTwoBone`, dos huesos de 0.3 m con el codo hacia abajo, atrás y fuera): las dos manos en la pistola al apuntar o recargar; en los **puñetazos**, el puño sale desde la guardia (el gancho, algo más alto) y la otra mano protege la cara; al **forzar un coche**, las dos manos forcejean con la puerta.
- En el coche no se anima (el modelo está oculto). Si el modelo no tiene articulaciones (uno antiguo), se apaga solo.

## Clips nuevos (2026-11-28)
- **Boxing, Boxing (1), (2), (3)**: combinaciones de ~2 s. `BoxingStrikes` (`JointClip.cs`) busca los golpes (mínimos de la flexión del codo al menos 35° por debajo de la guardia y por debajo de 95°: 1–2 por clip) y cada puñetazo **sin arma** usa uno, el que toca la mano y el golpe del combo (`PlayerCombat.Combo`), alrededor del impacto (medio segundo del clip, con el impacto al 45 %, cuando hace daño). Solo el tronco, la cabeza y los brazos (`JointPose.CopyUpperFrom`); las piernas siguen con lo suyo y no hay IK de puñetazo. Los NPC igual, alternando las manos (`NpcBrain.PunchCount`). Sin los clips, el IK de siempre.
- **Brutal Assassination** (el jugador, en el asesinato por la espalda; acaba en el suelo con la víctima) y **Hit Reaction** (la víctima forcejea).
- **Goalkeeper Diving Save**: el NPC que se tira para esquivar un coche (espejado según el lado).
- **Entering Car / Exiting Car**: horneados pero **ya no se usan** (2026-12-03): subir y bajar es procedural, con la puerta de verdad (ver [coche-y-puertas.md](coche-y-puertas.md)).
- `PlayerAnimator.PlayAction(clip, duración, desde, hasta)` hace un tramo del clip. **Regla**: en los clips de acción no se usa el desplazamiento horizontal de la pelvis (la estirada del portero se va 2,6 m; «Entering Car», 1,8 m): el personaje se queda donde lo pone el código o lo mueve su física; solo se usa la altura. Ningún clip nuevo debe ignorarla.

## Correr, andar y transiciones (2026-11-30, segunda pasada)
Petición del usuario (vídeo): corría «demasiado agachado, con zancadas exageradas; parece una estocada», el torso iba rígido, andar era tieso y no había parada ni giros. Grabado en `ingame/animaciones/v12_correr_andar_transiciones/` (antes y después).
- **Por qué parecía una estocada:** *Running* es una carrera de ~5,7 m/s (3,6 m por ciclo) y el trote del juego va a 4,4 m/s. Para que los pies no patinen el clip iba a cámara lenta: zancadas enormes y lentas. Ahora `ClipLocomotion` le mezcla el trote ligero (*Jogging (1)*) hasta que la cadencia queda en `RunCadence` (1,58 ciclos/s, unos 190 pasos/min, como mucho un 60 %). La zancada sale de la mezcla, así que los pies siguen sin patinar.
- **Esprint:** *Sprint Forward* (antes era el mismo *Running*, más deprisa). Hasta la v13 se enderezaba 7°; era un parche sobre los datos rotos y se quitó.
- **Tronco:** corriendo se inclina 6° hacia delante encima del clip (`runLean`), y la cabeza lo compensa.
- **Andar con peso (Alt mantenido, `GameInput.WalkHeld`, `PlayerMovement.IsWalking`, 1,4 m/s):** *Swagger Walk* mezclado al 65 % con *Walking*, a unos 120 pasos/min. Los NPC lo usan igual cuando andan despacio sin arma (`relaxed`).
  - Alt se lee directamente de la tecla: con una `InputAction` en Alt activa, la C de agacharse dejaba de llegar.
- **Pasos de transición** (`UpdateStep` en `PlayerAnimator`):
  - *Run To Stop* al soltar el movimiento corriendo.
  - *Running Turn 180* (espejado si gira a la izquierda) al pedir lo contrario corriendo.
  - *Left Turn 90* / *Turn 90 Right* al girar más de 35° casi quieto; apuntando, solo las piernas.

  - Desde 2026-12-13, *Left Turn 90* y *Turn 90 Right* vienen de Blender con los pies clavados (`ingame/animaciones/v18_giros_pies_blender/`). **Girar quieto** ya no usa `turnAcc`: las piernas se quedan plantadas (`legsYaw`) hasta que el cuerpo les saca 35°, y entonces el clip las lleva girando la pelvis 1:1 con él. Encima, `FootLock` bloquea los pies que pisan. Detalle y medidas en [pies-y-pasos.md](pies-y-pasos.md#bloqueo-de-pies-footlock-2026-12-13-fase-2b-del-plan-de-animaciones-con-blender).
  - **Pendiente:** con teclado, soltar W y pulsar S deja un fotograma sin dirección; salta *Run To Stop* y la media vuelta no llega.

  El giro lo hace el cuerpo (`PlayerMovement`). Del clip solo se queda lo que el cuerpo aún no ha girado, como mucho 45°: los pies van un poco por delante o por detrás y lo alcanzan. La entrada y la salida se mezclan en 0,15 s y 0,35 s.
- **Clips con varios ciclos** (*Jogging* trae 3 y *Swagger Walk* 2): `AnimationBaker.CountCycles` los cuenta y `JointClip.cycles` guarda zancada y fase por ciclo. `JointClip.LoopTime(fase, vuelta)` recorre todos los ciclos sin saltos.
  - **Regla:** en un clip de locomoción nuevo, la fase se pide siempre con `LoopTime`, nunca `fase + phaseOffset`.
- **Avance de un clip:** la velocidad del FBX. Si no trae (*In Place*), lo que va hacia atrás el pie que pisa el suelo (`StanceStride`); comprobado que las dos medidas coinciden en *Walking*, *Running* y *Pistol Run*.
- **Hornear:** al construir la escena o con *GTAChiraq > Hornear animaciones*. Los clips de giro, de parar y de saltar no van en bucle (`AnimationImport.IsLoop`: `turn`, `vault`, `to `).

## Coches: saltar por encima y forzar la puerta (2026-11-30, fase 3, v14)
Grabado con `AnimationCapturePlayTests.RecordCars` en `ingame/animaciones/v14_coches/` (sedán cerrado en el plató).
- **Saltar el coche** (`ClimbKind.SlideOver`). Antes se deslizaba agachado con una pose fija; ahora usa el clip *Vault Over Box*:
  - `PlayerClimb.VaultClip` coge el tramo de `VaultFrom` a `VaultTo` (0,3–1,6 s, a 1,6×): impulso, la mano en el capó y la caída.
  - El cuerpo va por el suelo de donde está a donde cae, al ritmo con que avanza la pelvis en el clip (`PelvisAt`).
  - El animador pone todo el cuerpo con el clip, pero sin su giro de 360° en el aire (`StripYaw`).
  - La altura de la pelvis se escala para pasar a 30 cm por encima de lo alto del coche; solo la subida, la caída no.
  - La mano izquierda va por IK al capó entre 0,38 y 1,05 s del clip.
  - El clip se carga al primer salto. Sin el clip, como antes.
- **Forzar la puerta** (`VehicleEntry`):
  - Al pulsar F se coloca solo frente a la puerta del conductor, a 0,55 m de la chapa y de cara a ella, en 0,35 s (`Aligning`; antes giraba en seco hacia el centro del coche). El tirador sale de un rayo contra la chapa (`ForceHandle`, `ForceNormal`).
  - Mientras se mantiene F forcejea a tirones (`Pull`, `PullsPerSecond` 1,6): la izquierda en el tirador y la derecha en el marco de la ventanilla. Las piernas van abiertas, con la izquierda adelantada, y en cada tirón echa el peso atrás. Las dos manos tiran hacia fuera de la chapa y tiemblan del esfuerzo.
  - El tiempo de forzar no empieza a contar hasta que está colocado. No hay clip de Mixamo de tirar de una puerta: un *Pulling* o *Opening Door* lo mejoraría.
- **Arreglo:** bloqueado (forzando o subiendo al coche) el CharacterController no toca el suelo, porque no se aplica la gravedad. El animador lo tomaba por una caída y metía la pelvis en el coche. Ahora, bloqueado y sin escalar, cuenta como en el suelo. También se quita el avance del clip de caer (*Jumping Down*): solo se usa su altura, como manda la regla de los clips de acción.

## IK de pies (2026-11-30, fase 4, v15)
Bordillos, escalones y cuestas: ver [`pies-y-pasos.md`](pies-y-pasos.md). Grabado en `ingame/animaciones/v15_pies_ik/`.
- **Ropa ancha:** revisada en las grabaciones de cerca (rodillas al subir escalones, codos con el arma). Los pantalones anchos doblan bien. No se tocó la malla en Blender: no se vio ningún fallo que lo justificara.

## NPC en su sitio (2026-11-30, fase 5, v16)
Grabado con `AnimationCapturePlayTests.RecordNpcs` en `ingame/animaciones/v16_npc_reposo/` (antes y después).
- **Reposo:** *Breathing Idle* por debajo al 75 %, cada uno en su punto del clip (`breathOffset`) y a su ritmo (`breathRate`, 0,8–1,2×). Encima siguen cargar el peso, mirar alrededor y lo que hagan las manos en su sitio. En el bidón, no.
- **Apoyarse** (`WallBehind`): en un sitio de corro, espera o venta, si hay una pared justo detrás (a menos de 0,85 m; se mira cada 2–3 s), la pelvis va hacia ella, el tronco se echa atrás y el pie derecho se apoya en la pared.
- **Fumar:** el 35 % de los NPC lleva un cigarro (con su brasa) en la derecha y le da una calada (`Puff`) cada 6–14 s: la mano a la boca por IK y la cabeza un poco atrás. Los fumadores no se cruzan de brazos.
- **Hablar:** en el corro, el que gesticula también asiente.
- **Desfase:** fase de andar, punto del reposo y ritmo distintos en cada uno, y cada uno anda a su paso (`NpcBrain.walkSpeed` ×0,85–1,15).
- **LOD de animación:** a más de 40 m se anima uno de cada 2 fotogramas, a más de 70 m uno de cada 4 y, fuera de cámara, uno de cada 8. El tiempo se acumula, así que no van más despacio. Los muertos, siempre.
- **Faltan clips de Mixamo** para que sea de verdad: *Talking* (dos o tres), *Smoking*, *Leaning On Wall*, *Sitting Idle*/*Sitting Talking*. Ahora todo es procedural encima del reposo.

## Reacciones a los golpes
`HitReaction` ya reaccionaba por zona: el tronco hacia donde iba la bala, latigazo de cabeza, la rodilla cede con un tiro en la pierna y el hombro da un tirón con uno en el brazo. Desde 2026-11-30 la pelvis además **se tambalea** (`Pelvis`): 7 cm hacia donde iba la bala, o 3 cm y 7 cm abajo si fue en la pierna. La cojera sigue en `Health.Wounds`.

## Retargeting arreglado (2026-11-30, v13)
Queja del usuario: tras la segunda pasada seguía viéndose mal. La causa no estaba en el animador sino en los datos: los clips se horneaban con un avatar sin pose T y salían con las rodillas 25–40° más estiradas y el pie girado (detalle y regla en [`Editor/Docs/animaciones.md`](../../../Editor/Docs/animaciones.md#pose-t-de-los-fbx-de-mixamo-mixamotposecs-2026-11-30)). Con la pose T forzada y los clips vueltos a hornear, correr ya no es una estocada y andando las rodillas se doblan hacia delante. Grabado en `ingame/animaciones/v13_retarget_pose_t/` (fila de arriba v12, abajo v13).
- Revisados los ajustes de la v12 con los datos buenos, grabando cada uno quitado (`ingame/animaciones/v13_retarget_pose_t/ajustes_*.png`):
  - **Enderezar 7° el esprint**: quitado. Compensaba los datos rotos; ahora manda *Sprint Forward*.
  - **Inclinar 6° el tronco al trotar** (`runLean`): se queda. La diferencia es pequeña y la carrera se ve algo más echada hacia delante.
  - **Mezcla con *Jogging (1)*** (`RunCadence`): se queda. No era un parche: *Running* es una carrera de ~5,7 m/s y el juego trota a 4,4. Sin la mezcla, la zancada es larga y lenta (unos 150 pasos/min).

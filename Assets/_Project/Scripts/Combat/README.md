# Combat: vida, energía, golpes y disparos

## Lógica pura (`CombatCore.cs`)
- `DamageInfo`: cantidad, tipo (`Melee`, `Bullet`, `Fall`), punto, dirección y quién lo hace.
- `HealthPool`: vida y chaleco. El chaleco absorbe el 70 % (`ArmorAbsorb`) de golpes y disparos hasta gastarse; las caídas lo ignoran. Muerto no se cura. `Kill()` deja la vida a 0 (tiro en la cabeza).
- `BodyZone` (`Head`, `Torso`, `Arm`, `Leg`; `Unknown` sin huesos o en caídas) y `DamageModel`: el daño por zonas, igual para el jugador y para todos los NPC, aliados o enemigos (ver *Vida realista por zonas*).
- `HitZoneMath.Classify(punto, segmentos)`: la zona del segmento del cuerpo (`BodySegment`, entre dos articulaciones y con su grosor) más cercano al punto.
- `StaminaPool`: energía. Números en `StaminaMath` (2026-12-02, «más energía»): esprintar gasta 7/s (antes 12), recupera 30/s a los 0.6 s, vuelve a esprintar con el 20 %, agotado va al 80 %, escalar cuesta un 35 % menos y el esprint se apaga poco a poco por debajo del 25 % (`SprintFade`).
  - Se recupera a `RegenRate` (22/s) tras `RegenDelay` (0.9 s) sin gastar.
  - A 0 queda **agotado** (`Exhausted`: no esprinta ni puede gastar) hasta volver al 30 %.
  - `Boost(s)` multiplica la recuperación por 2.5 (bebida energética).
- `CombatMath.Spread(base, aiming, speed, bloom, crouched)`: dispersión en grados. ×2.5 desde la cadera, y más al moverse o al encadenar tiros; agachado, ×0.7 (`CrouchSpreadFactor`).
- `CombatMath.Scatter(dir, angle, disc)`: desvía un tiro dentro de ese cono.

## `Health.cs`
Va en todo lo que se puede herir. `TakeDamage(DamageInfo)` saca la zona del punto de impacto (`ZoneAt`, si no venía en `DamageInfo.Zone`), aplica `DamageModel` y lanza los eventos `Damaged` (con la zona en `info.Zone`) y `Died`; `LastHitZone` guarda la última. Además están `Heal`, `AddArmor` y `Revive`. Los golpes buscan el componente con `GetComponentInParent<Health>()` en el collider que tocan.

`Wounds`, `BoneAt(punto)` (el hueso más cercano, para la mancha) y `SideAt(punto)` (−1 izquierda, +1 derecha). Cada bala pasa por `BloodFx` y `WoundState`; en `Update` sangra.

`ZoneAt(punto)` busca por nombre los huesos del modelo (`Craneo`, `Cuerpo`, `Hombro/Codo/Mano` y `Cadera/Rodilla/Tobillo` + `Izq`/`Der`, los de `BuildPlayerBody`) y arma los segmentos: la cabeza, del cráneo a la coronilla; el tronco, de la pelvis a los hombros; los brazos y las piernas, por tramos. Como usa las posiciones de cada momento, acierta también agachado, cubierto o animado. Sin huesos (las dianas) devuelve `Unknown`, que cuenta como tronco.

## Vida realista por zonas (`DamageModel`)
Petición del usuario (2026-11-16): vale para todo personaje, enemigo o aliado (y el jugador), y tiene que ser relativamente realista. El daño de un arma (`ItemDef.Damage`) es lo que hace **una bala en el pecho**; el resto sale de ahí:

| Zona | Bala | Con la 9 mm (50) y 100 de vida | Chaleco | Golpe (puño) |
|---|---|---|---|---|
| Cabeza | Mata siempre | 1 tiro | No protege | ×1.5 |
| Tronco (pecho, vientre) | ×1 | 2 tiros | Para el 70 % hasta gastarse | ×1 |
| Brazos y piernas | ×0.34 (`LimbBulletFactor`) | 6 tiros | No protege | ×0.6 |

- **Según las balas:** con un arma de más daño hacen falta menos tiros (una de 70 tumba en 5 en las piernas; una de 100 o más mata de uno en el pecho), y con una de menos, más. `DamageModel.ShotsToKill(daño, zona, vida, chaleco)` lo calcula.
- **Chaleco:** con 100 de chaleco, la 9 mm necesita 5 tiros en el pecho; con 50, 3. Los NPC lo llevan a veces (ver `Scripts/NPC/README.md`) y el jugador lo consigue con el objeto *Chaleco*.
- Las caídas no miran la zona ni el chaleco.

## `PlayerCombat.cs`
Depende del arma equipada en `PlayerInventory` (null = puños).
- **Puños** (clic izquierdo):
  - Combo de 3 golpes (12, 12 y un gancho de 24). Si se pulsa durante un golpe, el siguiente se encadena; si no, el combo se corta a los 0.45 s.
  - Se orienta solo al objetivo más cercano (2.5 m, ±70°) y da un paso.
  - Cada golpe gasta 7 de energía; agotado pega la mitad.
  - El golpe es un OverlapSphere delante del pecho y empuja los Rigidbody.
- **Pistola**:
  - Clic derecho apunta: `ThirdPersonCamera.SetAiming` pone la vista al hombro, y el personaje va despacio y mira a la cámara.
  - Clic izquierdo dispara, semiautomática (`FireInterval`). Desde la cadera también, con más dispersión: el personaje gira hacia la mira y la mantiene 0.6 s.
  - Puntería: el punto se busca con `AimRay`, el centro de la pantalla. El tiro sale del cañón con la dispersión de `CombatMath`. Un `Linecast` del pecho al cañón evita disparar a través de una pared pegada.
  - Cada tiro suma bloom y da retroceso a la cámara. El daño depende de dónde da (`DamageModel`, lo aplica `Health`).
  - R recarga desde el inventario (`ReloadSeconds`). Con el cargador vacío, clic y recarga sola. Cambiar de arma cancela la recarga.
  - Agujeros de bala (los 40 últimos) y fogonazo con luz.
- En cobertura sin apuntar no dispara ni pega.
- **Desde el coche (drive-by)**: conduciendo con un arma equipada, clic derecho suelta la cámara (`ThirdPersonCamera.FreeLook`, no vuelve sola detrás) y saca la mira; clic izquierdo dispara por la ventanilla del lado al que apuntas (`FireFromCar`). Solo a los lados y hacia atrás: a menos de 35° de delante la mira se pone roja (el parabrisas, `CombatMath.DriveByAllowed`). La dispersión crece con la velocidad, con tope a 20 m/s (`CombatMath.DriveBySpread`). Mismo daño, munición, recarga (R) y avisos a NPC y policía que a pie; la rueda cambia de arma también en el coche. El rayo ignora el propio coche y al jugador.
- Sonido: `ProceduralSfx`, que es ruido generado en código (provisional). También hace los sonidos de la ciudad: `Horn` (claxon del tráfico), `TrainHorn` (bocina del tren de mercancías: largo, largo, corto, largo) y `CrossingBell` (campana del paso a nivel); los del coche (`EngineLoop`, `SkidLoop`, `Crash`, `HornLoop`, `CarDoor`); los de romper cosas (`MetalClang`, `WoodBreak`, `FenceRattle`, `WaterSpray`) y `Rummage` (registrar un cuerpo). Los bucles duran 1 s con frecuencias enteras, para empalmar sin chasquido.

## `TrainingDummy.cs`
Diana de prácticas: se balancea al recibir golpes, cae al morir y se levanta a los 5 s. El generador pone tres junto al inicio (`PrototypeSceneBuilder.Training.cs`).

Tests: `Tests/EditMode/CharacterSystemsTests.cs`, `WoundsAndWeaponsTests.cs`; `Tests/PlayMode/WoundsPlayTests.cs`.

## Heridas (`Wounds.cs`, 2026-11-22)
`WoundState` (en `Health.Wounds`, lógica pura) recuerda las heridas de bala:
- **Sangrado**: cada bala en el tronco sangra 1 de vida/s (`TorsoBleed`) y no se corta sola; en un brazo o una pierna, 0.45/s y se corta sola (rozaduras). Tope 4/s. Los golpes y las caídas no sangran. Con un tiro en el pecho sin curar, a los ~50 s se muere desangrado (`Health.BledOut`). El jugador no se regenera mientras sangra.
- **Cojera** (`Limp` 0–1, del lado de la pierna herida, `LimpSide`): ~0.4 por bala de 9 mm en la pierna. Va más lento (`SpeedFactor`) y desde 0.6 no puede esprintar; la animación cojea (`ClipLocomotion`).
- **Brazo herido** (`ArmPenalty`): más dispersión (`SpreadFactor`, hasta ×2.5) y temblor en la mira.
- **Curar**: la *Venda* (barata, en el súper) corta el sangrado; el *Botiquín* lo corta, cura y deja la cojera y el brazo a la mitad (`Treat`). Revivir lo quita todo. El HUD lo avisa encima de las barras.

## Sangre (`BloodFx.cs`)
Realista contenida, estilo PS2 (petición del usuario): al dar una bala, salpicadura de partículas (que dejan gotas donde caen), mancha en la ropa pegada al hueso donde dio (`BloodFx.StainName`, hasta 8 por cuerpo), gotas en el suelo mientras sangra y un charco que crece bajo el cuerpo de quien muere desangrado o tumbado (`BloodPool`). Las manchas del suelo son quads con textura procedural (máximo 90, la más vieja se recicla) y no se pegan a personajes ni coches. `BloodFx.Disabled` lo apaga (tests).

## Chaleco visible (`ArmorVisual.cs`)
Todo personaje con huesos lleva un portaplacas negro (placas delante y detrás, laterales, tirantes y bolsillo) bajo `Columna`, visible mientras le quede chaleco (> 0.5).

## Armas (`ItemCatalog`, `WeaponModels.cs`)
| Arma | Munición | Cargador | Daño (pecho) | Notas |
|---|---|---|---|---|
| Pistola | 9 mm | 12 | 50 | Semiautomática |
| Pistola automática | 9 mm | 30 | 50 | Automática (mantener el clic), se abre mucho (`MaxBloom` 9) |
| Subfusil compacto | 9 mm | 30 | 45 | Automática, a dos manos, más controlable |
| Escopeta recortada | Cartuchos | 2 | 18 × 8 perdigones | Cono de 4.5°, alcance 30 m, a dos manos, mucho retroceso |
| Revólver .38 (2026-11-28) | .38 | 6 | 65 | Semiautomático, recarga lenta (2.8 s), no se encasquilla |
| Pistola AK corta | 7.62 | 30 | 75 | Automática, a dos manos, mucho retroceso |
| Subfusil barato | 9 mm | 32 | 45 | Automático, a dos manos, se encasquilla (`JamChance` 2,5 %) |
| Subfusil de bolsillo | 9 mm | 32 | 42 | Automático, a una mano, se encasquilla a veces (1 %) |
| Pistola de cargador largo | 9 mm | 30 | 50 | Semiautomática con el cargador de 30 asomando |
| Bate | — | — | 28 | Arma blanca a dos manos, alcance 1.25 m; el tercer golpe tumba (`NpcBrain.Shove`) |
| Navaja | — | — | 22 | Corta (`DamageKind.Cut`: sangra como una bala) |
| Botella | — | — | 20 | Se rompe al pegar y queda la botella rota; apuntando + clic, se tira (`ThrownBottle`) |
| Botella rota | — | — | 18 | Corta |

Todas son genéricas (sin marcas). `ItemDef.Automatic` dispara mientras se mantiene el botón (`PlayerCombat.TriggerPulled`), `Pellets`/`PelletSpread` reparten el tiro, `TwoHanded` pone la mano izquierda bajo el cañón (`WeaponModels.SupportLocal`). `WeaponModels.Show` cambia el modelo de la pistola por el del arma, con su boca de cañón (`MuzzleLocal`). Cada perdigón avisa a `NpcAlerts.Bullet` (supresión).

**Modelos (2026-11-29).** Las armas se hacen en Blender (`blender/armas/armas.py`: siluetas de lado extruidas, chaflanes y texturas pintadas de 128 px; 180–400 triángulos cada una) y se exportan a `Models/Armas/armas.json` + `Tex_Arma_*.png`. El generador (`PrototypeSceneBuilder.Weapons.cs`) deja un `Modelo_<id>` apagado por arma dentro de `Pistola` (también el de la pistola). `Show` enciende el del arma que se lleva; si no están los modelos de Blender, monta los de primitivas de siempre. Desde 2026-11-30 cada arma tiene su agarre de verdad (`GripPose` para la derecha, `SupportPose` para la izquierda): el centro del mango y el giro de la mano, medidos sobre el modelo, y el IK pone ahí la palma (ver `Scripts/Player/Docs/manos.md`). Un modelo nuevo necesita su `GripPose`, la boca de `MuzzleLocal` y, si es de dos manos, `SupportPose` y `SupportLocal`. `GripLocal` queda para las primitivas.

## Cómo se coge cada arma (`WeaponHold.cs`, 2026-11-29)
Lógica pura, con tests en `WeaponHoldTests`. La usan `PlayerCombat.UpdateVisuals` (`Hold`, pose al apuntar y retroceso del arma), `PlayerAnimator` y `NpcAnimator`.

| Estilo | Armas | Apuntando | Bajada |
|---|---|---|---|
| `Handgun` | pistolas, revólver | lejos, brazos casi estirados a la altura de la barbilla | en la mano derecha |
| `Compact` | subfusil de bolsillo | más recogido | en la mano derecha |
| `Shouldered` | subfusil (culata) | culata al hombro, tronco adelante y mejilla en el arma (`AimBody`) | cruzada delante con las dos manos |
| `Stockless` | AK corta, recortada, subfusil barato | más baja, delante del pecho | cruzada delante con las dos manos |
| `Melee` | bate, navaja, botellas | (la mueve el golpe) | el bate, al hombro (`ShoulderCarry`); lo demás, en la mano |

- **Llevarla a dos manos** (`Carry`): andando o quieto, «preparada baja» (`LowReadyPos`/`LowReadyEuler`, cañón al suelo a la izquierda); corriendo, sobre el pecho con el cañón arriba (`PortPos`/`PortEuler`). Va respecto a la columna (bota con ella) y las dos manos la cogen por IK (`HandTarget`).
- **Retroceso del arma** (`Recoil`): al disparar, el arma salta atrás y arriba y vuelve sola (la recortada, mucho; la de culata, poco). El de la cámara sigue siendo `ItemDef.Recoil`. En los NPC sale de `NpcBrain.LastShotTime`.

## Pendiente
- Sonido propio para cada arma (ahora todas suenan con el mismo disparo procedural).
- Recarga con un clip de Mixamo si el usuario lo añade (los puñetazos ya usan los clips «Boxing», ver `Scripts/Player/Docs/animacion.md`).
- Los NPC no llevan ni usan armas blancas (solo puños y armas de fuego); el arma blanca que lleven no se ve.

## Mecánicas de la calle (2026-11-28)
- **Encasquillarse**: las armas con `JamChance` pueden atascarse al disparar (clic seco); recargar lo arregla.
- **Disparo a ciegas** (`PlayerCombat.Fire(weapon, blind: true)`): en cobertura y sin apuntar, el clic dispara por encima de la cobertura baja o por el borde, sin asomarse, con la dispersión de `CombatMath.BlindFireSpread` (×4 + 6°). `BlindFiring` levanta el arma en la pose.
- **Empujar y desarmar** (`PlayerCombat.Shove`): sin arma, apuntar + clic. A un NPC con la pistola delante, intenta quitársela (`CombatMath.DisarmChance`: peor si te apunta o estás cansado; si sale, te quedas el arma y su cargador, `NpcBrain.Disarm`); si no, lo empuja (`NpcBrain.Shove`).
- **Botella** (`ThrownBottle.cs`): se lanza en parábola (`CombatMath.ThrowVelocity`); al chocar hace 15 de daño de golpe o avisa a los de alrededor (`NpcAlerts.Report`, 9 m) y suena a cristal (`ProceduralSfx.Glass`).
- **Asesinato por la espalda** (`StealthTakedown.cs`, un `Interactable` en cada NPC): agachado, sin apuntar, a menos de 1.3 m y detrás (`TakedownMath.IsBehind`, 115°) de alguien que no pelea ni te ha visto (`NpcBrain.CanBeTakenDown`): F. El jugador se pone detrás, hace el clip «Brutal Assassination» y la víctima forcejea con «Hit Reaction» (`NpcBrain.BeginExecution`) hasta morir (corte de 500 a mitad del clip).
- Los tiros que dan en un coche lo abollan y rompen los cristales a la altura de las ventanillas (`CarDamage.BulletHit`, también los de los NPC y los coches de banda).

## Avisos para los NPC
Cada disparo del jugador llama a `NpcAlerts.Gunshot(posición, jugador, aQuienApuntaba)` (aunque falle) y cada golpe que hace daño a `NpcAlerts.Hit`. Los NPC lo oyen (45 m y 12 m): los civiles huyen y los grupos responden o ayudan a su bando (`Scripts/NPC/`). Todo disparo o golpe nuevo debe avisar igual.

## Datos para la animación
`PlayerCombat` expone `WeaponRaised` (apuntando o justo tras disparar desde la cadera), `Punching`, `PunchExtend` (0–1, cuánto ha salido el puño), `PunchSide` (+1 derecha, −1 izquierda), `PunchIsHook`, `PunchProgress` (0–1; el golpe llega en 0.45) y `Combo` (0–2, para elegir el golpe del clip de boxeo). Los usa `PlayerAnimator` para mover los brazos. El campo `fist` (un puño suelto que salía al pegar) ya no lo pone el generador: con brazos animados no hace falta, y sin él el combate funciona igual.

## Sonido por arma (2026-11-29)

`ProceduralSfx.GunshotFor(weaponId)` genera (y guarda) un disparo distinto para cada arma con `GunshotSound.For(id)`: revólver grave y largo, AK corta seca, escopeta con mucho cuerpo, subfusiles cortos y agudos; la 9 mm, entre medias. Desde el 2026-12-20 llevan más peso (petición del usuario): chasquido, estallido, golpe grave que cae de tono y eco de ruido grave con dos rebotes, todo saturado. Lo usan `PlayerCombat`, `NpcBrain.Fight` y `GangCar`; todo disparo nuevo debe usarlo con su arma. `GlassClip`: cristal que se rompe (la botella de los NPC). Las armas de mano de los NPC están en `Scripts/NPC/README.md`.

## El arma no atraviesa paredes (2026-12-02)
`PlayerCombat.MeasureObstruction`: un SphereCast (radio 5 cm) desde el hombro en la dirección de la mira, del largo del brazo más el arma (sin contar el propio jugador ni lo que lleve `Health`). `WeaponObstruction` (0–1, suavizado; `CombatMath.WeaponObstruction`) recoge el arma hacia el pecho y levanta la boca hasta 70°. Con 0.6 o más (`WeaponBlocked`) **no dispara** (salvo a ciegas desde la cobertura) y el HUD lo dice; a cubierto, con más de 0.25 pide sitio (`PlayerCover.NeedsRoom`: se asoma 0.35 m más) y gira hacia la mira suave (900°/s) en vez de saltar.

## Piezas y acabados (2026-12-06)

`WeaponParts.cs`: las cinco piezas (cargador largo, silenciador, láser, mira de punto rojo, culata plegable), qué arma acepta cada una y lo que cambian al disparar (`Effective`). Detalle en [Docs/piezas.md](Docs/piezas.md). `WeaponLook.cs`: cómo se ven en la mano (modelos de las piezas en su hueco, la boca del cañón con silenciador, cromo, oro, cinta y suciedad).

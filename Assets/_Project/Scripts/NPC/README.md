# Scripts/NPC — la gente del barrio y las facciones

Implementa lo diseñado en [`NPCS.md`](../../../../NPCS.md) (reglas del usuario, investigación y facciones). Todo es
ficticio: ni los grupos, ni los nombres, ni la ropa copian bandas o personas reales.

## Piezas

| Archivo | Qué hace |
|---|---|
| `Factions.cs` | `Faction` (AshBlock, Kessler, Crestline, Dunmore, Larkin, Holloway, Merrin), `FactionCatalog`: bando de cada una (Holloway y Merrin, cada uno el suyo), relación (mismo bando = aliado, distinto = enemigo, civiles = neutral), territorios (rectángulos x/z), zonas en disputa (`IsDisputed`: KINGSLEY PLAZA), `Gangs`, centro de cada barrio, ropa al azar con el color de cada grupo y ropa de obrero (`WorkerOutfit`, `IsIndustrial`). Lógica pura. |
| `NpcMath.cs` | Números de la vida del barrio: civiles y pandilleros según luz del día, lluvia y nieve; probabilidad de ir armado; probabilidad de incursión; horario de las tiendas; puntuación de un sitio; sospecha del enemigo; alcance de vista; dispersión de los tiros. Lógica pura. |
| `NpcSpot.cs` | Sitio inteligente: actividad (`Hangout`, `Sit`, `Sell`, `Errand`, `Wait`, `Mourn`, `Warm`), plazas, radio, cubierto, para civiles y/o grupo, habitual, facción (o la del territorio) y tienda de la que depende. `Claim` da una plaza; `FacingFrom` hacia dónde mirar. |
| `ShopHours.cs` | Horario de un local: de 8:00 a 21:00 (la tienda de licores, siempre). Cerrado apaga el OPEN y baja la persiana entera. Lee la hora de `WeatherSystem`. |
| `NpcAlerts.cs` | Disparos (se oyen a 45 m; con silenciador a 12 m, 2026-12-06) y golpes (12 m) de los últimos 3 s, con quién y a quién. Cada aviso dice si es un disparo (`Gunshot`) y si llevaba silenciador (`Suppressed`): los testigos y la policía miran `Gunshot`, no el radio. Los avisan `PlayerCombat` y `NpcBrain`. |
| `NpcBrain.Clerk.cs` | Dependiente de tienda (`InitClerk`): civil fijo detrás del mostrador, sin NavMeshAgent; mira al jugador si está dentro, se agacha con tiros o golpes (y avisa a la policía si ha sido el jugador) y levanta las manos en el atraco (`HandsUp`, que pinta `NpcAnimator`). Lo saca y lo quita su tienda (`ShopInterior`); la población no lo cuenta ni lo quita. |
| `NpcBrain.Gunsmith.cs` | El armero (2026-12-06): dependiente de su sótano (`ShopInterior.Defends`) que no se atraca. Si el jugador le apunta, dispara a menos de 15 m o le pega, `DefendShop`: deja de atender, saca la escopeta, pasa a Crestline con rencor y pelea; `StreetRep.OnGunsmithThreatened` enfada a Crestline. `ShopHours.SetHours` le da su horario (14:00–4:00, `NpcMath.OpenBetween`). |
| `NpcBrain.Navigation.cs` | Ir a los sitios sin atascarse: `TryGo` calcula el camino antes de salir y solo va si se llega del todo (si no, otro sitio); `Watchdog` replantea a quien quiere andar y en 4 s no avanza medio metro (paseo → se para, el que se va → otra salida, el que huye → se esconde); `FreeSlot` aparta el puesto de una plaza si cae dentro de algo, y quien esté en un sitio que se le cierra encima (persiana) se va; `Remaining` usa la recta cuando Unity da distancia infinita. `Pinned` (en `NpcBrain.Clerk.cs`): los enemigos de misión, que la población no quita. |
| `NpcBrain.Police.cs` | La parte policial del cerebro (agentes, testigos que llaman al 911 y pandilleros que se dispersan o se dejan cachear). Ver [`Scripts/Police/README`](../Police/README.md). |
| `NpcBrain.cs` | La cabeza de un NPC (piensa cada 0.2 s, anda con `NavMeshAgent`; cada uno a su paso: andar ×0,85–1,15). Estados: `Idle`, `Walking`, `AtSpot`, `Flee`, `Cower`, `Stare`, `Confront`, `Combat`, `Raid`, `Leave`, `Dead`, `Respond`, `Order`, `Chase`, `Downed`, `Surrender`. |
| `NpcBrain.Fight.cs` | Cómo pelea (2026-11-22): arma al azar (`WeaponId`), puntería realista, supresión, moral (huir o rendirse), cobertura con asomarse y disparo a ciegas, moverse de lado sin cobertura, derribado (dispara sentado o se arrastra), incursión que pega y se va. Diseño y fuentes en [`docs/npcs/combate.md`](../../../../docs/npcs/combate.md). |
| `NpcBrain.Vehicles.cs` | Coches y golpes (2026-11-28): **atropellos** según la velocidad (`RunOver`: por debajo de 2 m/s nada; si no, sale volando con `NpcMath.KnockVelocity`, cae, se queda en el suelo según lo herido (`KnockLieSeconds`), le hace daño `RunOverDamage` y se levanta para huir o pelear; el coche no se para, sigue con el 93 % de la velocidad). **Esquivar coches** (`DodgeCars`, cada 0.1 s; rehecho 2026-12-02): mira la trayectoria (`NpcMath.CarApproach`), la distancia (nada a más de 28 m), su tiempo de reacción (0.12–0.4 s) y si hay algo sólido entre medias; `NpcMath.Evade` decide: apartarse andando o corriendo, echarse atrás, tirarse (solo con menos de 0.75 s, clip «Goalkeeper Diving Save») o quedarse helado (`State.Evade`, `Composure`). `PullFromCar` (le sacan de su coche al asaltarlo: cae fuera y, al levantarse, se encara o huye y llama; 2026-12-16), `Shove` (empujón), `Disarm` (le quitan la pistola) y `BeginExecution` (asesinato por la espalda, ver `Combat/README`). |
| `NpcBrain.Squad.cs` | **Pelear en grupo** (2026-11-28): el que ve al jugador **grita** y los suyos a 25 m se unen; uno de cada tres **flanquea** (`SquadMath.FlankPoint`, a 75° del frente) y los que van sin arma **rodean** (`SurroundAngle`); en su territorio, si cae uno o la pelea dura más de 15 s, **piden refuerzos** (`NpcPopulation.CallBackup`). **Reaccionan mejor**: ven los **cuerpos** a 15 m (los civiles llaman y huyen; los pandilleros van a mirar o pelean), **se acuerdan** de quién les pegó (`NpcMemory`: 3 min por un golpe, 8 por un muerto; banda entera) y con lluvia o al huir **se refugian** en un sitio cubierto (`TryShelter`). |
| `NpcPersonality.cs`, `NpcBrain.Threat.cs` | **Personalidad** (2026-12-02: cobarde, nervioso, defensivo, seguro, agresivo; `PersonalityMath`, tests en `NpcPersonalityTests`) y **reacción a que le apunten** (`ThreatPerception`: manos arriba, retroceder `State.BackOff`, helarse, huir; armado: sacar el arma o cubrirse sin disparar, `DefensiveHold`). Los desarmados nunca atacan por que les apunten. Diseño en `docs/npcs/reacciones.md`. |
| `NpcBrain.TrapHouse.cs` | **Gente de las trap houses** (2026-12-01): `InitOccupant` (en su puesto para siempre, `Pinned`; jefe y guardias de nivel 2–3 con subfusil o pistola automática a veces), `CanSeePlayerFrom` (el que duerme no ve), `HouseThink` (rehecho 2026-12-02): detección gradual con campo de visión, patrulla entre puestos, vigilar (`State.Hold`), investigar (`State.Investigate`) la última posición conocida, correa de 3 m para no salir de la casa; solo pelean si entras o la casa está en alerta. En los pisos (2026-12-07), recorrido de trabajo (`WorkRound`, `NextWorkStop`) y `HouseFlee`: quien huye se esconde en otro cuarto. Ver `docs/npcs/reacciones.md`. Ver `Scripts/TrapHouses/`. |
| `NpcBrain.TrapCustomer.cs` | **Cliente de la ventanilla** de un piso trap (2026-12-14): `InitTrapCustomer(TrapCustomers)`; hace cola, compra 10–20 s y se va por la escalera. Te mira si te acercas; con tiros o alarma huye a la escalera, o se agacha si el peligro está pegado o en medio (`TrapHouseMath.CustomerCowers`). |
| `NpcBrain.Mugging.cs` | **Atracos** (2026-12-01): `CanBeMugged`, `StartMugging` (obedece con las manos arriba, huye, se resiste o pide ayuda, según `MuggingMath`), `HandOver` (te da lo que lleva, `MugLoot`), `MugThink` (estado `HeldUp`: aguanta mientras le apuntas o estás a 2.6 m) y la llamada a la policía al irse. Apuntar a un civil a 4.5 m también empieza el atraco. Ver `Scripts/Robbery/`. |
| `GangCar.cs` | **Bandas en coche** (2026-11-28): si huyes en coche de una pelea con una banda, sale un coche suyo (`NpcPopulation.GangChaseTick`, una copia de un aparcado, como mucho uno cada 2 min) que te persigue por las calles (`PolicePath`), se pone a tu lado y dispara por la ventanilla (drive-by; una bala que da en tu coche te hiere el 35 % de las veces). Si vas a pie cerca, bajan 2–3 armados. |
| `NpcAnimator.cs` | Animación procedural sobre el mismo cuerpo que el jugador (`AnimationMath`): paso según la velocidad del agente, peso en una pierna, mirar alrededor o a quien vigila; sentado, corro (brazos cruzados o gesticulando), vendiendo, calentándose en el bidón, agachado con las manos en la cabeza, apuntando con las dos manos, puñetazo y caída al morir. Coloca la pistola. Encima, los clips de Mixamo (`ClipLocomotion`: andar, correr, de lado y atrás apuntando, cojeando; morir de pie o andando) y las poses de combate: agachado tras cobertura, derribado (sentado o boca abajo arrastrándose), rendido de rodillas y el respingo al recibir (`HitReaction`, con tambaleo de la pelvis). **Reposo y comportamientos** (2026-11-30): *Breathing Idle* desfasado y a su ritmo, apoyarse en la pared de detrás con un pie en ella, fumar (35 %, con cigarro), asentir hablando; desde 2026-12-14 con clips hechos en Blender (*Leaning Wall*, *Smoking*, *Talking*), y quien espera o vende junto a una pared se arrima a ella (`NpcBrain.WallSlot`): `Scripts/Player/Docs/clips-blender.md`; IK de pies cerca de la cámara (`FootIk`), pasos con sonido (`Footsteps`) y **LOD de animación** (`LodNear` 40 m: cada 2 fotogramas; `LodFar` 70 m: cada 4; fuera de cámara: cada 8). Ver `Scripts/Player/Docs/animacion.md`. |
| `NpcLoot.cs` | Lo que lleva encima un NPC (dinero, su pistola y balas, comida, bebida, botiquín, chaleco) según si es civil o pandillero, si iba armado o en incursión. Lógica pura. |
| `CorpseLoot.cs` | (Desde 2026-12-01 es un `LootBox`, `Scripts/Loot/`.) El cuerpo de un NPC muerto: F lo registra y abre un panel con lo que llevaba; se coge casilla a casilla o todo. |
| `NpcPopulation.cs` | Población alrededor del jugador e incursiones (ver abajo). `NpcPopulation.Instance`; `Spawn(...)` para tests y capturas; `TryRaid(force)`; `Toast(texto)` para el HUD; `TerritoryLabel`/`TerritoryColor`. |

## Reglas que se cumplen

- **Población** (cada 1 s; cada 0.5 s en coche): civiles ~34 de día (antes 22) y ~3 de madrugada; pandilleros ~8 de día y ~15 de noche; la lluvia y la
  nieve quitan muchos civiles y pocos pandilleros. Salen entre 35 y 110 m, **fuera de la vista**, en un `NpcSpot`
  (los grupos, de 1 a 3, en un sitio de su barrio y vestidos con su color). Se quitan a más de 140 m sin verse y al irse
  (`Leave`) en cuanto no se ven. Los **cuerpos se quedan** hasta que el jugador se aleja más de 140 m (y no se ven);
  como mucho 12 (`MaxCorpses`: sobran, se quita el más viejo que no se vea) y no cuentan para el tope de 40. Máximo 55 a la vez, 2 tandas por pasada (3 en coche).
- **En coche** (más de 8 m/s, 2026-11-21): el anillo donde sale la gente se adelanta lo que se recorre en 4 s (`NpcMath.SpawnLead`, como mucho 70 m), pesan más los sitios de delante y pueden salir a la vista a más de 80 m (`FogSpawnDistance`: los tapa algo la niebla y miden pocos píxeles). Lo que queda atrás, a más de 90 m y sin verse, se quita enseguida.
- **Elegir sitio** (`NpcMath.SpotScore`): los de su grupo pesan ×3 (habituales ×6); los del enemigo, nunca; con
  precipitación, lo cubierto gana; más lejos y más lleno, menos. Un 15 % de las veces, pasear a un punto al azar.
  Se quedan 60–200 s (grupo), 15–60 s (civiles), 6–14 s (recados). Si la tienda cierra, se van.
- **Civiles:** huyen de disparos, golpes y de quien les apunta de cerca; se agachan con las manos en la cabeza unos
  segundos y se van.
- **Enemigos** (Dunmore, Larkin, Holloway, Merrin Court) **en su barrio:** si te ven (22 m de día, 30 de noche, con línea de vista) la sospecha
  sube (más rápido cerca y de noche). A 1 te miran, a 2.5 te encaran (se acercan a 6 m; aviso en el HUD) y a 4 sacan el
  arma. En el coche no te reconocen. **Fuera de su barrio** no te atacan salvo en incursión o si les provocas.
- **Aliados y propios** (Ash Block, Kessler, Crestline): no te atacan; si les disparas, te guardan rencor y responden
  (ellos y los de su bando que lo vean). Defienden su zona: disparan a los enemigos que entren en su territorio (o con los que coincidan en una zona en disputa, como KINGSLEY PLAZA entre Holloway y Merrin), a los
  de una incursión y a los que ya estén peleando cerca, y ayudan si un enemigo te dispara cerca de ellos.
- **Combate** (rehecho el 2026-11-22, [`docs/npcs/combate.md`](../../../../docs/npcs/combate.md)): armados, llevan pistola casi siempre y a veces automática, subfusil o escopeta; buscan cobertura y se asoman a disparar (o se mueven de lado si no hay), fallan como en los tiroteos reales (~35 % a 5 m, ~10 % a 20 m), los presionan las balas cercanas y la moral los hace huir o rendirse. Con la pierna destrozada o muy heridos caen al suelo y disparan desde ahí o se arrastran. Sangran como el jugador. El daño es el de su arma por zonas (`Combat/README`). Sin arma, puñetazos de 7. A los 10 s sin verte lo dejan.
- **Al morir** (petición del usuario, 2026-11-17): el cuerpo se queda y no tira nada al suelo. Lleva un `CorpseLoot`
  con lo que tenía (`NpcLoot.Roll`): civiles, 70 % con 5–40 $, a veces alitas o una bebida; pandilleros, 85 % con
  15–120 $ (×1.5 en incursión), a veces balas, una bebida o un botiquín; si iba armado, su arma y la munición que le
  quedaba más algo; a veces vendas; si le queda la mitad del chaleco, el chaleco. Se registra con F (como la caja fuerte).
- **Incursiones:** cada minuto, si estás en un barrio de tu bando, se tira `NpcMath.RaidChance` (~4 % de día, ~22 % de
  noche, menos con mal tiempo; mínimo 150 s entre una y otra). Llegan 3–4 armados del grupo enemigo del jugador cuyo barrio quede más cerca (de `FactionCatalog.Gangs`) a 70–90 m,
  desde el lado de su barrio, hacia ti; aviso en el HUD. Se van a los 25 s si no encuentran pelea.
- **Obreros:** de día, en el polígono del sur (`IsIndustrial`, z < −95), el 70 % de los civiles salen con ropa de trabajo.
- **Tiendas:** cierran de 21:00 a 8:00 salvo la FOOD & LIQUOR; cerradas, persiana bajada y sin OPEN.

## Capas y montaje

- Los NPC van en la capa 7 **"Personaje"** (`GameLayers.Npc`). La cámara no choca con ella; la vista de los NPC
  (`Linecast`) ignora las capas 2 (jugador) y 7, y sus disparos sí dan al jugador.
- Cápsula hasta los hombros (1.5 m) y una esfera `Cabeza` en `Craneo` para los tiros a la cabeza (el nombre lo usa el
  combate).
- La plantilla `PlantillaNPC` (inactiva, bajo `Poblacion`) la crea el generador copiando el `Modelo` del jugador
  (`PrototypeSceneBuilder.Npc.cs`). La ropa se pone con `PlayerOutfit.Wear(ids, tonoDePiel)`, sin guardarla.
- La malla de navegación (`NavMeshSurface`, paquete `com.unity.ai.navigation`) se construye con la escena y se guarda
  en `Scenes/Prototype_NavMesh.asset` (no se versiona).

## Limitaciones y lo que falta

- Los civiles prefieren los pasos de cebra (la calzada es un área de la malla 5 veces más cara, `NpcMath.RoadArea`/`CrosswalkArea`, desde 2026-11-28), pero no esperan al semáforo.
- Solo conducen los coches de banda que persiguen (`GangCar`); no hay diálogos ni misiones de facción.
- Los NPC no usan armas blancas ni tiran botellas. La policía está en [`Scripts/Police/`](../Police/README.md) (desde el 2026-11-21): `NpcRole.Police`, estados `Respond`, `Order` y `Chase`.
- La sospecha no tiene en cuenta tu ropa (podrías ir de incógnito con los colores del enemigo: idea pendiente).
- Los NPC no se cubren ni escalan; solo esquivan con el NavMeshAgent.
- Sin sonido de voces; el aviso de "te han reconocido" sale en el HUD.

## Tests

- EditMode `NpcTests`: relaciones (también las de Holloway y Merrin), territorios (y la plaza en disputa), ropa de obrero, población día/noche y con tiempo, incursiones, horario, puntuación de
  sitios, sospecha, ropa de las facciones y plazas de un sitio.
- PlayMode `NpcPlayTests` (malla hecha en el momento): el enemigo en su barrio mira y luego dispara; el aliado no; el
  enemigo fuera de su barrio no; el civil huye de un disparo; disparar a un aliado le da rencor; un armado muerto deja
  un cuerpo que se registra con F (su pistola, balas y dinero pasan al jugador) y no tira nada al suelo.
- EditMode `DrivingAndBreakingTests`: lo que llevan encima (`NpcLoot`).
- PlayMode `NpcCapturePlayTests` (`[Explicit]`): capturas en la escena real a `ingame/npc/<GTACHIRAQ_CAPTURA>/`. `CaptureNpcs` (el bloque, Kessler, Dunmore, incursión) y `CaptureNorthAndSouth` (Holloway, Merrin, la plaza con gente y en disputa, obreros y el vagabundo).

## Vida y chaleco
Los NPC usan el mismo daño por zonas que el jugador (`DamageModel`): un tiro en la cabeza los mata, dos en el pecho también, y en brazos o piernas aguantan seis. Al aparecer, `NpcPopulation.Spawn` les pone a veces chaleco antibalas (`NpcMath.VestChance`: civiles nunca, pandilleros armados 20 %, desarmados 5 %, en incursión 40 %), con `NpcMath.VestArmor` = 100, así que aguantan unos 5 tiros en el pecho. El chaleco todavía no se ve en el modelo.

## Calle, armas de mano y semáforos (2026-11-29)

- **Armas de mano** (`NpcBrain.Fight.cs`): los pandilleros sin pistola sacan a veces bate, navaja o botella (`NpcMath.RollMelee`), que se ven en la mano (`WeaponModels.Show` en el soporte de la pistola; `HasHeldWeapon`). Pegan con el daño del arma (la mitad que el jugador, `NpcMeleeFactor`), la navaja corta (sangrado) y la botella se rompe en el primer golpe. De 4.5 a 14 m, a veces tiran la botella (`TryThrowBottle`, `ThrownBottle`).
- **Semáforos** (`NpcBrain.Crossing.cs`): andando, si lo que tiene 2.5 m delante es calzada y hay un semáforo a 22 m (`TrafficLight.Nearest`) con el muñeco en rojo para su dirección (`PedestrianSignal`, `NpcMath.CrossesAlongX`), espera en el bordillo (como mucho 40 s).
- **Calle** (`NpcBrain.Street.cs`): el cliente de tus esquinas (`ComeToBuy`, `BuyerWaiting`, `FinishBuy`; se asusta con tiros) y la crew (`JoinCrew`, `LeaveCrew`, `CrewHold`, `WarpNear`; `CrewThink` va antes que `React` en `Think`). A los de tu crew no les enfadan tus tiros. Ver `Scripts/Street/README.md`.
- `NpcSpot.SetFaction` (esquina tomada; `OriginalFaction` es la del generador) y `NpcSpot.SetShop` (sitio dentro de un local: solo con el local abierto).

## Reserva de clones (2026-12-02, rendimiento)

`NpcPopulation` tiene una reserva de `ReadyTarget` (9) clones de `PlantillaNPC` sin usar, apagados. Mientras `AutoSpawn` está encendido, hace **uno por fotograma** si faltan, y `Spawn` toma uno de ahí (`TakeClone`) en vez de hacer `Instantiate` en el momento. Antes, una pasada sacaba hasta 2–3 tandas de 1–3 personas: de 6 a 9 `Instantiate` en el mismo fotograma, que era el tirón al aparecer gente. Los NPC que se quitan **se siguen destruyendo**: no se reutilizan, porque `NpcBrain` guarda mucho estado (rencor, crew, esquina, policía, tienda…) y uno reciclado podría heredarlo. El clon se enciende igual que antes (`SetActive(true)` tras colocarlo), así que `Awake`/`Start` corren igual. Además, la gente de fondo (civiles y grupos de banda de la población normal) **sale de una en una por fotograma**: la pasada la pone en una cola (`QueuedCount`, que cuenta para los objetivos y para `maxNpcs`) y `Update` enciende una por fotograma; encender un NPC (Awake, `Health.Start`, ropa) son unos 3 ms. `Spawn` (incursiones, misiones, policía, tests) sigue siendo inmediato.

Medido (`ProfileHotspots`, peor fotograma): en coche 27,6 → 23,1 (reserva) → **11,4 ms** (reserva y cola); plaza norte 21,2 → 14,9 → **10,4 ms**; percentil 99 en coche 26,5 → 10,8 ms. Perfiles en `ingame/rendimiento/v05_coches_aparcados/`, `v06_reserva_npc/` y `v07_cola_npc/`.

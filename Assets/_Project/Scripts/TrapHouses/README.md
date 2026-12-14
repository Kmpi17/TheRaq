# Trap houses y pisos trap (`Scripts/TrapHouses/`)

Petición del usuario (2026-12-01): casas abandonadas y pisos donde una banda vende y guarda el género, con gente dentro, dificultad, recompensa y estados. Las pone el generador (`Editor/PrototypeSceneBuilder.TrapHouses.cs`; diseño en `Editor/Docs/trap-houses.md`).

| Archivo | Qué hace |
|---|---|
| `TrapHouseMath.cs` | Lógica pura (tests en `EconomyTests`): estados (`TrapState`: sin descubrir → activa → saqueada → rehaciéndose → activa), cuánto dura cada uno (saqueada 15 min reales, rehaciéndose 10), cuánta gente hay (en las casas, según la dificultad: 3, 4 y 6, con tope en los puestos; en los pisos, según el tipo, ver abajo), su dificultad al rehacerse (un nivel menos), probabilidad de ir armado por papel (`OccupantRole`: guardia, vendedor, el del sofá, el que duerme, jefe y los de trabajo de los pisos), lo que tardan en reaccionar (el que duerme, 2.5–5 s), patadas para la puerta (1, siempre) y las estrellas del mapa. También la vigilancia: `NoticeRate`, `Hunters`, `CanHunt` (tests en `NpcPersonalityTests`). |
| `TrapHouse.cs` | Una casa o piso: caja del interior (`Contains`), entrada, puestos (`NpcSpot` sin civiles ni grupos) con su papel, sitios que registrar (`LootContainer`) y puerta (`BreachDoor`). Se descubre a 20 m de la entrada (aviso y sale en el mapa con su color de estado). A 55 m saca a la gente (`NpcPopulation.Spawn`, `Pinned`, `NpcBrain.InitOccupant`) y a 85 m la quita si no hay alarma. **Vigilancia** (2026-12-02, `HouseAwareness`): la sospecha de cada uno sube poco a poco (`TrapHouseMath.NoticeRate`); desde fuera te miran pero nadie sale. Con ruido, la puerta o tiros, 1–2 van a investigar la última posición conocida (`LastKnown`, `Noise`, `Report`, `TaskFor`) y el resto vigila desde su puesto; en alerta (`Alert`, 40 s) pelean dentro de la casa, con correa de 3 m (`NpcBrain.TrapHouse.cs`, `docs/npcs/reacciones.md`). **Saqueada** cuando queda menos del 30 % del valor inicial: reputación (`StreetRep.OnTrapHouseRobbed`), se vacía y al rehacerse se repone y la puerta vuelve. Los estados se guardan en la partida (`trap=`). |
| `BreachDoor.cs` | La puerta atrancada (desde dificultad 2 y en todos los pisos): F da una patada (`PlayerKick`), golpe, sacudida de cámara y aviso a los de dentro; entre patadas la hoja tiembla sobre las bisagras. A la última **gira de golpe sobre sus bisagras** hacia dentro, da contra la pared y rebota (`DoorMath.Slam`, en tiempo real porque va en cámara lenta 1 s), y saltan el cerrojo y la tranca (`Debris`); deja de cortar la malla (`NavMeshObstacle`). Antes la hoja salía volando (2026-12-03: el usuario no quiere puertas que desaparezcan o se desplacen). `Repair` la cierra y vuelve a poner cerrojo y tranca. Las de nivel 1 son `HingedDoor` (`Scripts/Interaction/`): se abren con F, sin llave. |
| `TrapFlat.cs` | La planta de un piso trap (2026-12-07), en el mismo objeto que su `TrapHouse`: `Kind` (`TrapFlatKind`: plantación, almacén, vivienda, actividad; hay uno de cada), `Worn` (vivienda deteriorada), `Rooms` (los 6 cuartos del plano), `Spaces` (el pasillo y los cuartos, con los unidos en uno) y `Passages` (la puerta, los vanos y los pasos). Apaga las luces del piso cuando la cámara no está en él ni en su pasillo. Las casas de la calle no lo llevan. |
| `TrapCustomers.cs` | Clientes de la ventanilla del piso de actividad (2026-12-14): con el piso funcionando, sin alarma y con el vendedor vivo, llega uno cada 20–40 s por la escalera del pasillo, hasta tres a la vez; con la alarma, saqueado o rehaciéndose, nadie. Lleva la cola (`PlaceFor`) y los quita al salir (`Gone`). Cada uno: `Scripts/NPC/NpcBrain.TrapCustomer.cs`. Números en `TrapHouseMath` (`Customer…`). |
| `WorkRound.cs` | Recorrido de trabajo de un puesto (2026-12-07), junto a su `NpcSpot`: las paradas (`Stops`) por las que pasa quien lo ocupa antes de volver. Lo pone `FlatBuild.WorkPost` en el generador. |

## Gente de los pisos (2026-12-07)

| Tipo | Activo | Rehaciéndose |
|---|---|---|
| Vivienda | 4 | 2 |
| Plantación | 5 | 3 |
| Almacén | 6 | 3 |
| Actividad | 7 | 4 |

- `TrapHouseMath.Occupants(tipo, estado)`. Las estrellas solo cambian las armas (`ArmedChance`). Rehaciéndose va la mitad hacia arriba, sin jefe (`OnDuty`) y con las armas de siempre; el botín sí baja un nivel.
- `TrapHouse.Populate` ocupa los puestos **por orden**: pon primero los que deben quedar al rehacerse (el guardia, el primero) y tantos puestos como gente.

| Papel | Qué hace | Armado (nivel 1 / 2 / 3) | Va a buscarte |
|---|---|---|---|
| `Grower` | cuida las plantas, con recorrido entre las filas (8–16 s en cada parada) | 10 / 15 / 20 % | no |
| `Packer` | empaqueta en la mesa | 35 / 50 / 65 % | sí |
| `Hauler` | mueve cajas, con recorrido corto (4–9 s en cada parada) | 35 / 50 / 65 % | sí |
| `Loader` | trabaja en carga | 35 / 50 / 65 % | sí |
| `Prepper` | llena bolsitas | 35 / 50 / 65 % | sí |

El recorrido no depende del papel: anda quien tenga `WorkRound` en su puesto, que tiene que ser de pie. Para los que trabajan en una mesa vale la actividad `NpcActivity.Warm` (inclinado y con las manos delante): no hay una pose propia de trabajar.

Los NPC de dentro: `Scripts/NPC/NpcBrain.TrapHouse.cs` (vuelven a su puesto, hacen su recorrido de trabajo, en los pisos se esconden en otro cuarto en vez de huir a la calle, el que duerme no ve, a la alarma atacan; el jefe y los guardias de nivel 2–3 pueden llevar subfusil o la pistola automática).

**Limitaciones**: si el cerrojo o la tranca acaban en el tope de trozos (`Debris`, se borran los más viejos), la puerta se rehace sin ellos. Los pisos están lejos del mapa: si la policía te busca dentro, las patrullas no llegan.

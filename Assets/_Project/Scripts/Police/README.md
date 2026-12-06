# Scripts/Police — la policía

Implementa lo diseñado en [`docs/npcs/policia.md`](../../../../docs/npcs/policia.md) (investigación de Chicago y decisiones del usuario). Todo ficticio: sin nombre, escudo ni librea de la policía real.

## Piezas

| Archivo | Qué hace |
|---|---|
| `PoliceMath.cs` | `Crime` (los delitos; `Robbery`, el atraco a la tienda de licores, da nivel 2) y los números: nivel de cada delito (`LevelFor`, `Raise`), tiempo de llegada según el barrio (`ResponseDelay`, 20–40 s), probabilidad de que un testigo llame (`CallChance`, desconfianza por barrio), zona de búsqueda y tiempo para perderla (`SearchRadius`, `LoseSeconds`), patrullas por nivel (`Cars`, `Tactical`, `Helicopter`), cuándo disparan (`Lethal`), distancias y velocidades del alto y la persecución, cárcel (`JailFine`, `JailHours`), barrios con detector de disparos (`HasGunshotDetector`, `DetectorFix`) y cacheos (`FriskChance`). Lógica pura. |
| | Delitos nuevos (2026-12-01): `Crime.Burglary` (te ven registrando fuera de una trap house, nivel 1) y `Crime.Mugging` (atraco por la calle, nivel 2). Al detenerte baja el respeto (`StreetRep.OnArrested`). |
| `WantedSystem.cs` | La búsqueda (objeto `Policia` de la escena, `WantedSystem.Instance`). `Report(crimen, dónde, fuente)` sube el nivel y programa la primera patrulla; `Spotted` refresca dónde y cuándo le vieron; despacha patrullas, el camuflado y el helicóptero; `Clear`; `Arrest` (fundido, calabozo y salida); escucha el detector de disparos (`NpcAlerts`; `PoliceMath.DetectorTriggers`: no salta con silenciador, 2026-12-06), el robo de coches (`VehicleLock.Opened`) y la muerte del jugador; lanza los cacheos (`TryFrisk`). `Officers`: los agentes vivos. **Fases** (2026-12-02, `Phase`): investigando (aviso sin que te hayan visto, `Confirmed`), persecución (te vieron hace < 4 s) y búsqueda (zona que crece desde `LastKnown`, `SearchRadiusNow`, `PickSearchPoint`). Ver `docs/npcs/policia.md`. |
| `PoliceCar.cs` | La patrulla: conduce sola (`VehicleController.SetAutoInput`) por la red de calles o directa si te ve; aparca y bajan los dos agentes (`Deploy`); los recoge (`Board`) para seguir persiguiendo o para irse (`Leave`); queda abandonada si mueren los dos. Luces que alternan rojo y azul y sirena; reconoce a veces el coche robado. En búsqueda, sin verte, da vueltas por la zona (`Cruise`) sin bajar a nadie; sirena según `PoliceMath.Siren`. |
| `PolicePath.cs` | Camino por los carriles de `TrafficNetwork` (respeta el sentido): empieza en el carril por el que va el coche, en su sentido, sigue con A* entre cruces, gira en curva en cada cruce (como el tráfico, para no comerse la esquina) y acaba en el punto de la calle más cercano al objetivo; puntos cada ~6 m. |
| `PoliceHelicopter.cs` | Nivel 4: llega de lejos, da vueltas a 42 m sobre la última posición y te busca con el foco; si te ve, avisa. Modelo de cajas creado en juego. |
| `../NPC/NpcBrain.Police.cs` | La parte policial del cerebro de los NPC: agentes (buscar, alto, persecución a pie, detención, cacheo, responder a los tiroteos entre bandas), testigos que llaman y pandilleros que se dispersan o se dejan cachear. |

## Reglas que se cumplen

- **Niveles:** 1 (pegar, robar un coche delante de alguien, coche robado reconocido, detector de disparos, pistola en un cacheo), 2 (huir del alto, disparar), 3 (matar a alguien), 4 (disparar o apuntar a la policía, matar a un policía). Un delito nuevo nunca baja el nivel.
- **Aviso:** los civiles que ven el delito llaman con `CallChance` del barrio donde están (10 % en el bando del jugador, 35 % en barrios rivales, 75 % en zona de nadie) tras 4–7 s (`NpcBrain.Calling`); si mueren antes, no hay aviso, y si la víctima ha muerto, es asesinato. Los pandilleros nunca llaman. El detector avisa 3 s después de un disparo tuyo en la manzana central, Kessler o el bloque de Holloway, con la zona a 25 m. Un agente que lo ve u oye (disparo a 45 m, golpe a 12 m) avisa al momento.
- **Llegada:** la primera patrulla **llega** a los 20–25 s (calles grandes, zona de nadie, barrio norte) o 30–40 s (bloques del sur y polígono): sale `TravelSeconds` (12 s) antes, que es lo que tarda de media el viaje (medido en las capturas: 7–15 s). Si la policía ya está allí, sale a los 3 s. Refuerzos cada 10–16 s hasta tener `Cars(nivel)` patrullas persiguiendo (+1 camuflado en el nivel 3 o más); como mucho 6 coches. Salen en un carril a 70–140 m del objetivo, a más de 60 m del jugador, fuera de la vista, mirando hacia el objetivo y sin otro coche encima; de cinco sitios así, el del camino más corto por las calles (`LastSpawnInfo` dice por qué no encontró sitio).
- **Agentes** (clones de `PlantillaNPC` con uniforme, `FactionCatalog.PoliceOutfit`; la unidad táctica, de paisano con chaleco; todos con chaleco antibalas de 100):
  - Sin verte, van a la última posición y buscan alrededor (18 m).
  - Te ven (24–36 m según la luz): a 8 m o menos se paran, te apuntan y te dan el alto (`State.Order`). Quieto 2,5 s y sin el arma levantada: **detenido**. Si echas a correr (más de 2,8 m/s): nivel 2 y **persecución a pie** (`State.Chase`, 5,1 m/s: te alcanzan trotando, no esprintando); si te alcanzan (1,3 m), detenido.
  - **Disparan** si `Lethal`: en el nivel 4 siempre y en el 3 si llevas el arma levantada. Apuntarles con el arma es atacarles (nivel 4).
  - En el coche: si te paras con un agente a menos de 5 m, detenido; si te vas, vuelven a su patrulla para seguirte.
  - Oyen tiroteos entre bandas y van a por el que dispara (si no te están persiguiendo cerca).
  - Sin búsqueda, vuelven a su coche, suben y se van.
- **Patrullas:** directas si te ven a menos de 45–55 m; si no, por la red de calles. En persecución apuntan a donde vas a estar (0,4 s por delante) y frenan en las esquinas. Atascadas, marcha atrás 1,6 s. Si lo que buscan les queda detrás y van despacio, maniobran con marcha atrás. A pie, aparcan a 14–18 m y bajan; si el objetivo está lejos de la calle (un patio), aparcan al final del camino y van andando (hasta 80 m).
- **Perder la búsqueda:** sin que te vean `LoseSeconds(nivel)` (18–42 s) fuera del círculo de `SearchRadius(nivel)` (70–130 m) alrededor de la última posición; dentro, 2,5 veces más.
- **Detención:** fundido; te quitan todas las armas y balas y el 30 % del dinero que llevas; pasan 8 horas; sales donde reapareces al morir (no hay comisaría todavía) y se va toda la policía.
- **Al morir** (hospital) se acaba la búsqueda.
- **Bandas:** con un agente a menos de 18 m y a la vista, los pandilleros (no en incursión ni con rencor) se van, y el 30 % de los armados tira el arma. Los que están en un cacheo se quedan agachados con las manos en la cabeza.
- **Cacheos:** sin búsqueda, cada minuto 18–30 % (más de noche; 150 s mínimo entre uno y otro): una patrulla va a un grupo que esté en su sitio a 30–110 m, bajan los dos y lo registran 16–22 s desde que llegan al grupo. Si pasas al lado (menos de 7 m), te cachean a ti: quieto 2,5 s; con una pistola encima, nivel 1; si no, «puedes irte». Si huyes, nivel 2.
- **HUD** (`PlayerHud`): cuatro rombos bajo el barrio, que parpadean en rojo y azul si te están viendo, y el aviso del alto.

## Montaje

- `PrototypeSceneBuilder.Police.cs` crea `Policia` (con `WantedSystem`) y dos coches plantilla inactivos: `PlantillaPatrulla` (sedán blanco con franja azul oscura y barra de luces) y `PlantillaCamuflado` (sedán negro con luces tras el parabrisas). Son coches conducibles normales (`MakeDrivable`), sin cerradura: abandonados, se pueden coger.
- Los agentes salen de `NpcPopulation.SpawnPolice` y cuentan para el tope de NPC, no para los civiles ni los pandilleros. Mientras tienen patrulla, `NpcPopulation` no los quita por distancia (vuelven a ella y se van solos).

## Limitaciones y lo que falta

- No hay comisaría: se sale de la cárcel donde se reaparece al morir (petición del usuario: se hará al ampliar el mapa).
- No hay patrullas circulando con el tráfico (el usuario no lo eligió de momento).
- Sin animación de móvil para los testigos ni de manos arriba para el jugador; el alto solo se ve en el HUD.
- Las patrullas no respetan semáforos y, sin camino por la red (calles sin tráfico, aparcamientos), van directas.
- Robar o usar una patrulla abandonada no es delito todavía.
- Sin voces: lo que dicen sale en el HUD.

## Tests

- EditMode `PoliceTests`: niveles, llegada 20–40 s según el barrio, desconfianza por barrio, la búsqueda crece con el nivel, cuándo disparan, velocidad al correr, multa de la cárcel, detector de disparos y que los uniformes no salen en el armario.
- PlayMode `PolicePlayTests` (malla hecha en el momento): quieto delante del agente, detenido (pierde pistola, balas y el 30 % del dinero); huir del alto sube a nivel 2 y le persigue a pie; disparar a un agente, nivel 4 y disparan; los testigos de un tiroteo llaman.
- PlayMode `PoliceCapturePlayTests` (`[Explicit]`): capturas en la escena real a `ingame/policia/<GTACHIRAQ_CAPTURA>/`.

## Venta en la calle (2026-11-29)

`Crime.Dealing` (nivel 1): vender en una esquina delante de un agente (a 28 m y viéndote) o que llame un vecino (`CornerDealing`). Al ir a la cárcel también se confisca el género (`ItemKind.Goods`).

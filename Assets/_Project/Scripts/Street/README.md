# Calle: esquinas, venta y crew (`Scripts/Street/`)

Petición del usuario (2026-11-29). Todo va en el jugador (lo pone `PrototypeSceneBuilder.cs`); se maneja desde el móvil (`Scripts/Phone/`).

| Archivo | Qué hace |
|---|---|
| `StreetMath.cs` | Lógica pura (tests en `StreetEconomyTests`): progreso de captura, cada cuánto atacan, atacantes, precios del proveedor y de venta, ritmo de clientes, riesgo de policía y rivales, plazas de la crew y nombres. |
| `TurfSystem.cs` | Esquinas de venta: los `NpcSpot` con `NpcActivity.Sell`, habituales y con banda. **Tomar** una (de una banda enemiga): estar en ella (7 m) sin defensores de esa banda a 22 m durante 45 s (barra en pantalla); pasa a ser de tu bloque (`NpcSpot.SetFaction`) y da fama. **Ataques**: cada 6–10 min (antes cuantas más tengas) una banda va a por una de las tuyas y te avisa al móvil; si llegas en 3 min salen 3–4 atacantes (`NpcBrain.Pinned`) y, si acabas con ellos, la conservas; si no llegas, la pierdes. Los dueños se guardan en la partida (`Serialize`/`Restore`, clave `esquinas=`). |
| `CornerDealing.cs` | Vender: en una esquina tuya, a pie, sin búsqueda y con hierba o pastillas encima, cada 9–18 s viene un cliente (un civil de cerca o uno que llega andando). Con él al lado, F (`DealOffer`) le vende una unidad: hierba 20–30 $, pastillas 40–60 $, un 15 % más de noche. Riesgo: si un agente te ve a 28 m, búsqueda de nivel 1 (`Crime.Dealing`); sin agentes, a veces llama un vecino; y a veces se entera una banda rival (más en zonas en disputa) y manda gente (`NpcPopulation.CallBackup`). |
| `PlayerCrew.cs` | Tu crew: plazas según el rango (`Del bloque` 1, `Conocido en el barrio` 2, luego 3). `CrewRecruit` (F a un pandillero de tu bando que no esté peleando; agachado, F es para el asesinato). Te siguen, pelean con quien vaya a por ti o a por ellos y con quien dispares; en el coche desaparecen y bajan contigo. Si muere uno, se pierde. **No se guarda** en la partida. |
| `StreetRep.cs` | **Reputación** (2026-12-01, lógica en `StreetRepMath`, tests en `EconomyTests`): **respeto** (−1…1; sube al robar trap houses rivales y al vender al perista, baja al detenerte), **miedo** de cada barrio (sube al atracar allí: más gente obedece y menos llama a la policía) y **enfado** de cada banda (al atracar a los suyos o robar sus casas). Miedo y enfado se olvidan con el tiempo. Aviso cuando cambia la etiqueta del respeto. Se guarda en la partida (`rep=`). |

El NPC (cliente y crew) está en `Scripts/NPC/NpcBrain.Street.cs`.

**Limitaciones**: la crew no se sube a asientos de verdad (se oculta); puede pelear con la policía si la policía va a por ti; los atacantes de una esquina salen a 70 m de ti, no llegan en coche.

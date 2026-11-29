# Scripts/Missions

Encargos de **Teddy**, el mánager (personaje ficticio). Se piden desde el **móvil del jugador** (`PlayerPhone`, T, página «Teddy»; desde 2026-11-29: antes era un móvil fijo en el estudio) y se hacen uno detrás de otro.

## Piezas
| Archivo | Qué hace |
|---|---|
| `MissionCatalog.cs` | `MissionDef` (título, briefing, pasos, pago, fama, rango mínimo), `MissionStep` y `StepKind`; `MissionPlace` (un icono del mapa o el centro de un territorio, sin coordenadas a mano); el catálogo `MissionCatalog.All`; `MissionMath` (lógica pura). |
| `MissionRunner.cs` | En el jugador (lo añade el móvil si falta). Lleva el paso actual, pone el objetivo en el radar (`MapIcon.Objective`, se queda en el borde si está lejos) y el texto arriba en pantalla (OnGUI), con reloj y distancia. Falla si mueres o se acaba el tiempo. Al acabar paga, suma fama (`MusicCareer.AddFame`) y avanza `MissionRunner.Completed` (se guarda con la partida: `SaveData.Missions`). |

## Pasos (`StepKind`)
- `GoTo`: llegar al sitio (radio en planta, ignora la altura) y quedarse `Seconds` s. Si el icono se repite (hay varias tiendas de cada tipo), vale el más cercano al empezar el paso.
- `GetCar`: estar en un coche. `DriveTo`: llegar al sitio en coche.
- `Eliminate`: al acercarse a menos de 70 m salen `Count` pandilleros armados de `Enemy` en corro (`NpcPopulation.Spawn`, con `NpcBrain.Pinned`: la población no los quita ni los cuenta). Hay que acabar con todos.
- `LoseWanted`: búsqueda a 0.
- `TimeLimit` en cualquier paso (0 = sin límite).

## Misiones
1. **Que suene en el barrio**: pegar carteles en la licorería, la de empeños y la tienda de ropa (3 s en cada una). 250 $, +40 de fama.
2. **Un buga para el videoclip**: conseguir un coche y llevarlo a la puerta de tu torre en 2:30. 400 $, +30.
3. **Respuesta a Dunmore** (rango «Del bloque»): acabar con tres de Dunmore en su territorio y quitarse a la policía. 800 $, +100.

Para añadir una: otra entrada en `MissionCatalog.Build` (va al final, el orden es el de la historia). Un sitio nuevo que no sea un icono del mapa ni un territorio necesita un `MapBlip` en el generador.

## Limitaciones
- Los carteles no se ven pegados; Teddy no tiene cuerpo (es una llamada).
- Si fallas, se vuelve a llamar desde el móvil y empieza de cero.
- No hay cinemáticas ni diálogos: el briefing sale como texto.

Tests: `Tests/EditMode/MissionTests.cs` y `Tests/PlayMode/MissionPlayTests.cs` (`[Explicit]`, escena real).

# Scripts/Music

Progresión musical del jugador. Su centro es el estudio casero del sótano de T1 (lo construye `PrototypeSceneBuilder.Studio.cs`).

## `RecordingStudio` (MonoBehaviour)
Va en `Micro_Grabacion`, junto al micro de la cabina de voz.
- Con el jugador a menos de `radius` (1.8 m), a pie, Interact (**F**) empieza una sesión. Si el jugador va en coche (su CharacterController está desactivado), no cuenta.
- La sesión empieza con una cuenta de entrada de 4 golpes y luego vienen `beats` golpes (16) a `beatsPerMinute` (72). En cada golpe hay que pulsar F, con un margen de `window` segundos (0.16).
- La luz `pulseLight` late con el beat. Si el jugador se aleja del micro, la sesión se pierde.
- Al acabar, el tema suma fama a la `MusicCareer` y se guarda en PlayerPrefs.
- La interfaz es `OnGUI`: el aviso para grabar, el contador de golpes, una barra hasta el siguiente golpe, aciertos y fallos, y después la nota, la fama ganada y el rango.
- Busca al jugador por la etiqueta `Player` en `Start`.
- **Suena el beat**: `ProceduralSfx.DrillBeat` (drill a 144, el doble de los golpes: bombo, caja, charles con tresillos y un 808 que se arrastra) en bucle mientras se graba. El bucle dura 8 negras, lo mismo que la cuenta de entrada: cada golpe que hay que marcar cae en un bombo o una caja.

## `StudioSession` (lógica pura)
- `BeatTime(i)`: momento del golpe i, contando la cuenta de entrada.
- `NearestBeat(t)`: golpe más cercano a t.
- `Tap(t)`: devuelve true si t cae a tiempo en un golpe que aún no se había acertado; si no, suma un fallo.
- `Score`: (aciertos − 0.5 × fallos) / golpes, en [0, 1].
- `Duration` y `Finished(t)`: final de la sesión.

## `MusicCareer` (lógica pura)
- `Tracks` (temas grabados) y `Fame` (fama).
- `FameFor(score)`: 5 + 95 × nota², y 25 más si la nota es de 0.9 o más (de 5 a 125 por tema).
- Rangos (`RankFame` / `RankNames`): Desconocido (0), Del bloque (100), Conocido en el barrio (300), Sonando en la ciudad (700) y Leyenda del Southside (1500). `ProgressToNext` da la fracción hasta el rango siguiente.
- `Load()` y `Save()` usan PlayerPrefs (`career.tracks`, `career.fame`); con `SaveGame.Off` (tests) ni leen ni escriben. `MusicCareer.Shared` es la carrera de la partida (la comparten el estudio, la cama, la calle y las misiones); `NpcPopulation` la vuelve a leer al cargar la escena (`ResetShared`).
- **Regalías**: `DailyRoyalties` = temas × `RoyaltyPerTrack[rango]` (2, 5, 10, 20 o 40 $), con tope de 2500 $. Se cobran al dormir en casa pasando a otro día (`Bed`).
- `AddFame`: fama que no viene de grabar (misiones de `Scripts/Missions/`).

## `StreetFame`
Lo añade `NpcPopulation`. Con rango «Del bloque» o más, cada 2 s hay una probabilidad (`Chance`: 8 % por rango, tope 35 %) de que alguien que pasa a menos de 7 m (civil o pandillero no hostil, que no esté huyendo ni peleando) te reconozca: aviso en pantalla con una frase según el rango (`Line`) y te mira. Como mucho una vez cada 40 s; en coche no.

## Limitaciones
- El beat es uno solo, generado en código (provisional).
- La fama desbloquea la tercera misión de Teddy, da regalías y hace que te reconozcan; aún no hay mejoras del estudio ni conciertos.
- La interfaz es OnGUI provisional.
- F es la misma tecla que la de subir al coche. En el sótano no hay coches, así que no chocan.

Tests: `Tests/EditMode/MusicCareerTests.cs`.

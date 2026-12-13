# Animaciones de Mixamo: `AnimationImport.cs` y `AnimationBaker.cs`

- **`AnimationImport`** (`AssetPostprocessor`): todo FBX de `Assets/animations/` se importa como **Humanoid** con avatar propio. `IsLoop(nombre)` decide si es un ciclo (walk, run, strafe, idle, crawl, sprint, limp…; no lo son dying, death, jump, hit, reaction, punch, reload, landing ni los «X To Y»). Rotación y altura de la raíz van en la pose; en los que no son ciclo, también la posición.
- **`AnimationBaker`** (*GTAChiraq > Hornear animaciones*, `BakeAll()`, en batch `GTAChiraq.Editor.AnimationBaker.BakeBatch`). Lo llama también `PrototypeSceneBuilder.Build` al empezar.
  1. Reimporta los FBX que aún no sean Humanoid y les pone la pose T (`MixamoTPose.FixAll`, ver abajo).
  2. Monta un esqueleto oculto con los huesos del cuerpo de piezas (`Cuerpo`, `Columna`, `Craneo`, hombros, codos, manos, caderas, rodillas, tobillos, mismas posiciones que `BuildPlayerBody`, más dos puntas de pie que solo existen aquí para que el avatar sepa hacia dónde mira el pie) en pose T y le hace un avatar humanoide (`AvatarBuilder.BuildHumanAvatar`).
  3. Reproduce cada clip con un `PlayableGraph` en modo editor a 30 fps y guarda la rotación local de los 15 huesos (`Bone`) y la posición de la pelvis.
  4. Ciclos: `cycleMotion` (lo que avanza por vuelta, de `averageSpeed` o, si falla, del paso de los pies), `phaseOffset` (fotograma con el pie izquierdo adelante) y se quita la deriva de la pelvis.
  5. Guarda `Assets/_Project/Resources/Animaciones/<nombre del FBX>.asset` (`JointClip`). Se versionan.

- **`BlenderClipImport`** (2026-12-13): después de los FBX, `BakeAll` pasa también los JSON de `Assets/animations/blender/` (los escribe `blender/animaciones/clips_unity.py` desde el `Esqueleto` de Blender, ya en los 15 huesos y en ejes de Unity) a `JointClip`, **sin retargeting**. Si uno se llama como un FBX, lo sustituye. Los ciclos sacan zancada, fase y pelvis sin deriva con lo mismo que los de Mixamo (`AnimationBaker.FinishLoop`, con los pies de `SampleFeet`). Un JSON con otro esqueleto, otros fps o datos incompletos da un error en la consola y se salta. Detalle y convenios: [`blender/animaciones/README.md`](../../../../blender/animaciones/README.md).

Uso en juego: ver [`Scripts/Player/Docs/animacion.md`](../../Scripts/Player/Docs/animacion.md). Si cambian las posiciones de las articulaciones del cuerpo, hay que cambiarlas también en el esqueleto del horneador y volver a hornear.

## Pose T de los FBX de Mixamo: `MixamoTPose.cs` (2026-11-30)
**El fallo:** los FBX *Without Skin* no traen pose T: su pose de reposo es más o menos el primer fotograma del clip. Unity hacía el avatar de cada FBX con esa pose y el retargeting le restaba esa postura a todo el clip. Medido con `RetargetDiagnostics`: las rodillas salían **25–40° más estiradas** que en Mixamo (andando se doblaban hacia atrás; corriendo, las piernas abiertas como en una estocada) y el pie giraba hasta 160°. Cada clip salía mal de una forma distinta, porque cada uno empieza en una postura. Las pasadas anteriores de «mejorar animaciones» ponían parches encima de esos datos rotos.

**El arreglo:** `MixamoTPose` coloca el esqueleto de cada FBX en pose T (pelvis de frente, columna y cuello hacia arriba, brazos en cruz, piernas rectas, pie plano hacia delante), la escribe en el `humanDescription` del importador y reimporta. Lo marca en `userData` (`tpose-v1`) para no repetirlo. Lo llama `BakeAll` antes de hornear; a mano, *GTAChiraq > Animaciones: forzar pose T de Mixamo* (todos otra vez).

**Regla:** todo FBX nuevo de `Assets/animations/` pasa por `MixamoTPose` antes de hornearse (ya lo hace `BakeAll`). Si una animación se ve rara, primero se mide con `RetargetDiagnostics` y luego se toca el código del animador; nunca se compensa a ojo.

**Comprobar:** `RetargetDiagnostics` (*GTAChiraq > Diagnóstico de retargeting*, batch `GTAChiraq.Editor.RetargetDiagnostics.Run`) reproduce *Walking*, *Running*, *Jogging (1)*, *Sprint Forward* y *Pistol Run* en el esqueleto del FBX y en el de horneado. Escribe `Logs/retarget.txt` con la flexión de rodillas y codos y la dirección del pie en los dos. Tras el arreglo coinciden al grado (los pies, a unos 5–10°).

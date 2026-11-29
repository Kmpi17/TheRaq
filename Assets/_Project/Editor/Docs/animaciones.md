# Animaciones de Mixamo: `AnimationImport.cs` y `AnimationBaker.cs`

- **`AnimationImport`** (`AssetPostprocessor`): todo FBX de `Assets/animations/` se importa como **Humanoid** con avatar propio. `IsLoop(nombre)` decide si es un ciclo (walk, run, strafe, idle, crawl, sprint, limp…; no lo son dying, death, jump, hit, reaction, punch, reload, landing ni los «X To Y»). Rotación y altura de la raíz van en la pose; en los que no son ciclo, también la posición.
- **`AnimationBaker`** (*GTAChiraq > Hornear animaciones*, `BakeAll()`, en batch `GTAChiraq.Editor.AnimationBaker.BakeBatch`). Lo llama también `PrototypeSceneBuilder.Build` al empezar.
  1. Reimporta los FBX que aún no sean Humanoid.
  2. Monta un esqueleto oculto con los huesos del cuerpo de piezas (`Cuerpo`, `Columna`, `Craneo`, hombros, codos, manos, caderas, rodillas, tobillos, mismas posiciones que `BuildPlayerBody`) en pose T y le hace un avatar humanoide (`AvatarBuilder.BuildHumanAvatar`).
  3. Reproduce cada clip con un `PlayableGraph` en modo editor a 30 fps y guarda la rotación local de los 15 huesos (`Bone`) y la posición de la pelvis.
  4. Ciclos: `cycleMotion` (lo que avanza por vuelta, de `averageSpeed` o, si falla, del paso de los pies), `phaseOffset` (fotograma con el pie izquierdo adelante) y se quita la deriva de la pelvis.
  5. Guarda `Assets/_Project/Resources/Animaciones/<nombre del FBX>.asset` (`JointClip`). Se versionan.

Uso en juego: ver [`Scripts/Player/Docs/animacion.md`](../../Scripts/Player/Docs/animacion.md). Si cambian las posiciones de las articulaciones del cuerpo, hay que cambiarlas también en el esqueleto del horneador y volver a hornear.

# Animaciones en Blender

Animaciones del personaje hechas o retocadas en Blender (con Blender MCP y Keyframe Coach), sobre el **mismo esqueleto que el juego** (19 huesos desde el 2026-12-16: pecho, cuello y clavículas) (`Esqueleto` de `blender/personajes/personaje_base.blend`). Sin retargeting: lo que se ve aquí es lo que sale en Unity. Plan de trabajo y diagnóstico de los clips: [`docs/animaciones/plan-blender.md`](../../docs/animaciones/plan-blender.md).

## `clips_unity.py` (2026-12-13, fase 1)
En Blender, con el personaje cargado (`personaje_base.blend`, o después de `personaje_base.py`):
```python
exec(open(r"E:/gtachiraq/blender/animaciones/clips_unity.py", encoding="utf-8").read())
arm = bpy.data.objects["Esqueleto"]
importar(arm, r"E:/gtachiraq/Assets/_Project/Resources/Animaciones/Walking.asset")  # clip del juego -> acción "Walking"
exportar(arm, bpy.data.actions["Walking"], loop=True)  # -> Assets/animations/blender/Walking.json
```
- **`importar(arm, ruta)`**: lee un `JointClip` del juego (`.asset` en texto) o un JSON exportado y lo pone como acción del esqueleto (cuaterniones, una clave por fotograma, 30 fps). En los ciclos añade al final el primer fotograma repetido y hace avanzar el cuerpo su zancada, para ver si los pies patinan.
- **`exportar(arm, acción, loop)`**: escribe `Assets/animations/blender/<nombre>.json`. Al hornear en Unity (*GTAChiraq > Hornear animaciones*, o al construir la escena), `BlenderClipImport` lo pasa a `Resources/Animaciones/<nombre>.asset`. **Si se llama como un FBX de Mixamo, lo sustituye**: así se arregla un clip sin tocar el código. Un nombre nuevo se usa en el juego con `JointClips.Get(nombre)`.
- **`comparar(a, b)`**: diferencia máxima entre dos clips (grados por hueso, pelvis y avance).

**Convenios** (los comprueba el exportador o el importador de Unity):
- Se animan los **huesos**, no el objeto `Esqueleto`: lo que se mueva el objeto no se exporta.
- **Ciclos**: el último fotograma del rango de la acción repite el primero y no se guarda. El avance del cuerpo (la posición de `Cuerpo` entre el primero y el último) es la zancada; la pelvis se guarda sin ese avance. Un ciclo hecho en el sitio vale: Unity saca la zancada de los pies, aunque da un 8 % menos en *Walking*, así que es mejor animarlo avanzando.
- **Clips de acción**: la pelvis va tal cual, pero el juego solo usa su altura (regla de `Scripts/Player/Docs/animacion.md`).
- **30 fps** y huesos con nombres del juego (al menos `Cuerpo`); si no, Unity lo rechaza con un error en la consola. Los que falten (un clip de 15 huesos de antes del pecho) quedan en reposo.
- Ejes: Blender (Z arriba, mira a −Y, izquierda +X) → Unity con `(x, y, z) → (−x, z, −y)`, como `exportar_unity.py`. La rotación local del juego es `C (D_padre⁻¹ D) Cᵀ`, con `D` = rotación en pose × rotación en reposo⁻¹ de cada hueso, así que el giro (roll) de los huesos de Blender no importa.

**Comprobado** (2026-12-13): *Walking* del juego → Blender → JSON → horneado de Unity sale igual que el original (0,05° como mucho, que es el redondeo del `.asset`; la misma zancada, 1,756 m, y la misma fase). En Blender, en la fase del clip el pie izquierdo va delante. Test: `BlenderClipImportTests` (EditMode).

## `arreglos.py` (2026-12-13, fase 2)
Después de `clips_unity.py`, en sus globales: `exec(open(r"E:/gtachiraq/blender/animaciones/arreglos.py", encoding="utf-8").read())`.
- **`costura(arm, acción)`**: por hueso, cuánto salta el bucle al volver al principio frente a lo que gira en un fotograma normal.
- **`resbalon(arm, acción, desde, hasta, pelvis_fija)`**: por pie, lo máximo (m) que se mueve en horizontal mientras pisa (a menos de 3 cm de lo más bajo del clip), en el tramo `desde`–`hasta` (0–1) que usa el juego. Con `pelvis_fija`, como lo pone el juego en los giros y al parar (`PlayerAnimator` quita a la pelvis su desplazamiento horizontal).
- **`fijar_pies(arm, acción, pelvis_fija)`**: deja la pelvis en su sitio (si se pide) y mantiene los pies donde estaban en el clip con IK de dos huesos (polo calibrado para que la rodilla quede donde la del clip). Mientras pisan, clavados donde pisaron, con 2 fotogramas de transición al despegar; la rotación del pie se conserva. Hornea el resultado en claves de cadera, rodilla y tobillo y quita las ayudas.

**Regla (2026-12-13):** un arreglo de clip se mide **en el juego** antes de darlo por bueno (`AnimationCapturePlayTests.RecordTurns` escribe el resbalón en el log). Que esté bien en Blender no basta: el animador fija la pelvis, gira el cuerpo con la cápsula y mezcla el clip a su manera. En la fase 2, *Running Turn 180* estaba perfecto en Blender y empeoraba en el juego.

## `poses.py` y `clips_nuevos.py` (2026-12-14, fase 3)
Clips hechos a mano. Después de los dos anteriores, en los mismos globales: `exec` de `poses.py` y de `clips_nuevos.py`, y `for c in TODOS: hacer(arm, c)`.
- **`poses.py`** es el aparejo: cada clip es un diccionario de canales (`pel_y`, `esp_rx`, `pieI_z`…) con unas pocas claves `(fotograma, valor)` que se ponen como curvas Bezier en un vacío «CTRL <clip>»; los pies y, si se pide, las manos van por IK. `hornear` lo pasa a los 15 huesos de antes (aún no mueve pecho, cuello ni clavículas: el juego los deja en reposo y reparte él el giro procedural) y `hacer` lo exporta. `retraso` hace que cabeza, tronco y brazos lleguen unos fotogramas tarde.
- **`clips_nuevos.py`** tiene los datos de los siete clips. Para cambiar uno se tocan ahí sus claves y se vuelve a hacer, no la acción horneada.
- **Regla:** bajar la pelvis dobla las rodillas mucho más de lo que parece (3 cm, unos 31°; 1 cm, unos 18°). De pie y relajado, `pel_y` entre −0,01 y −0,02.

## `pulido.py` (2026-12-14, fase 4)
Después de los anteriores: `pulir_todos(arm, guardar=True)`. Pule *Walking*, *Swagger Walk*, *Jogging (1)*, *Running* y *Sprint Forward* partiendo siempre de `originales/<clip>.json` (el de Mixamo ya horneado), así que se puede repetir. Cose el bucle, aplana y clava el pie que pisa, saca la suela del suelo, echa la pelvis sobre la pierna que apoya, retrasa brazos y cabeza y rehace las piernas con IK. Los números de cada clip están en `PULIDO`.
- **Braceo de las carreras** (`BRACEO`, `bracear`): hecho de cero, codos a unos 90° y pegados, cada brazo con la pierna contraria. Queja del usuario (2026-12-14): corriendo sin arma «como si tuviese un arma larga»; los clips cruzaban los antebrazos delante y abrían los codos.
- **Regla:** en un clip de Mixamo, mirar el cabeceo del pie a mitad del apoyo y la rodilla. Si el pie no está plano, la rodilla va doblada de más y se anda agachado.

**Sin Blender MCP**, igual sin ventana: `blender.exe -b personaje_base.blend --python-expr "exec(open(r'E:/gtachiraq/blender/animaciones/clips_unity.py', encoding='utf-8').read()); ..."`.

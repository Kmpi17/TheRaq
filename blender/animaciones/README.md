# Animaciones en Blender

Animaciones del personaje hechas o retocadas en Blender (con Blender MCP y Keyframe Coach), sobre el **mismo esqueleto de 15 huesos que el juego** (`Esqueleto` de `blender/personajes/personaje_base.blend`). Sin retargeting: lo que se ve aquí es lo que sale en Unity. Plan de trabajo y diagnóstico de los clips: [`docs/animaciones/plan-blender.md`](../../docs/animaciones/plan-blender.md).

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
- **30 fps** y los 15 huesos con sus nombres; si no, Unity lo rechaza con un error en la consola.
- Ejes: Blender (Z arriba, mira a −Y, izquierda +X) → Unity con `(x, y, z) → (−x, z, −y)`, como `exportar_unity.py`. La rotación local del juego es `C (D_padre⁻¹ D) Cᵀ`, con `D` = rotación en pose × rotación en reposo⁻¹ de cada hueso, así que el giro (roll) de los huesos de Blender no importa.

**Comprobado** (2026-12-13): *Walking* del juego → Blender → JSON → horneado de Unity sale igual que el original (0,05° como mucho, que es el redondeo del `.asset`; la misma zancada, 1,756 m, y la misma fase). En Blender, en la fase del clip el pie izquierdo va delante. Test: `BlenderClipImportTests` (EditMode).

**Sin Blender MCP**, igual sin ventana: `blender.exe -b personaje_base.blend --python-expr "exec(open(r'E:/gtachiraq/blender/animaciones/clips_unity.py', encoding='utf-8').read()); ..."`.

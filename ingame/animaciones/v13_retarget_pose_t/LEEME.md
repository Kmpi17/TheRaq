# v13 — retargeting con pose T (2026-11-30)
Grabado con `AnimationCapturePlayTests.RecordAnimations` sobre la copia. Arriba, la fila «después» de v12; abajo, v13. La cámara de v12 estaba más cerca, así que el tamaño no se compara.

Cambio: los FBX de Mixamo se importaban sin pose T y el retargeting estropeaba rodillas y pies (`MixamoTPose`, `Editor/Docs/animaciones.md`). No se ha tocado el animador.

`ajustes_correr_lado.png` y `ajustes_esprintar_lado.png`: los ajustes de la v12, de arriba abajo. Primera fila: como está. Segunda: sin inclinar el tronco. Tercera: sin inclinar el tronco y sin mezclar el trote. Se quitó solo el enderezado del esprint; detalle en `Scripts/Player/Docs/animacion.md`.

# v14 — coches: saltar por encima y forzar la puerta (2026-11-30)

Grabado con `AnimationCapturePlayTests.RecordCars` (escena nueva: sedán aparcado y cerrado en el plató).

- `saltar_coche_*`: salto por encima con el clip de Mixamo «Vault Over Box» (tramo 0,3–1,6 s, sin su giro de 360° en el aire), la mano izquierda plantada en el capó por IK y la altura de la pelvis escalada a la del coche. Antes se deslizaba agachado por encima con una pose fija.
- `forzar_*`: al mantener F se coloca solo frente a la puerta del conductor (0,35 s andando y girando, antes giraba en seco hacia el centro del coche), pone la izquierda en el tirador y la derecha en el marco de la ventanilla y forcejea a tirones (1,6 por segundo), echando el peso atrás en cada uno.
- Arreglado de paso: bloqueado junto al coche (forzando o subiendo), el animador creía que estaba cayendo y metía la pelvis en el coche.

No hay «antes» grabado: la escena del coche no existía en el grabador. `hoja_coches.png` es la hoja de todas las vistas.

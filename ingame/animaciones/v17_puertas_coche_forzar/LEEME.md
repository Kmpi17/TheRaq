# v17: puertas con bisagras, subir y bajar del coche y forzar (2026-12-03, fase 1 del plan)

Grabado con `AnimationCapturePlayTests.RecordCars` y `RecordDoors`, sobre la escena regenerada. Las hojas `hoja_*.png` tienen una fila por vista (frente, juego, lado); los fotogramas sueltos están en `frames/`.

## Coche (un aparcado de la escena)
- `saltar_coche`: salto por encima (sin cambios).
- `forzar_rodear`: empieza en el lado del copiloto. Con F mantenido rodea el coche andando por la esquina hasta la puerta del conductor; antes se deslizaba a través del coche y acababa mirando hacia atrás.
- `forzar`: de cara a la puerta, junto al canto, con las rodillas dobladas y el tronco inclinado. La derecha hurga en la cerradura con un destornillador, a rachas, y prueba el tirador; la izquierda va apoyada en la chapa. Mira de reojo de vez en cuando.
- `subir`: forzar, abrir con la izquierda en el tirador mientras da un paso atrás, meterse en el hueco, sentarse y cerrar tirando del marco. La carrocería tiene un hueco de verdad y un interior oscuro con asiento y volante, así que se le ve sentarse. Antes se elevaba, flotaba y aparecía sentado.
- `subir_abierto`: lo mismo con un coche abierto, sin forzar.
- `bajar`: abre empujando, saca las piernas, se levanta, sale del barrido de la puerta y la cierra de un empujón.

## Puertas de trap houses
- `puerta_abrir`: casa de nivel 1. Con F, la mano va al pomo y la hoja gira hacia dentro sobre las bisagras.
- `puerta_entrar` y `puerta_cierra_sola`: entra andando; al haber pasado y alejarse del vano, la puerta se cierra sola.
- `puerta_abrir_dentro`: desde dentro, se aparta del barrido de la hoja al abrir.
- `patada_0`: puerta atrancada. A la patada final, la hoja gira de golpe hacia dentro contra la pared, rebota y salta el cerrojo; antes salía volando. Para grabarla se vacían las trap houses: los de dentro mataban al jugador antes.

`VehicleBoardingPlayTests` comprueba lo mismo con números: en ningún fotograma sube más de 12 cm ni salta de sitio, la puerta se abre del todo y acaba cerrada, y al bajar acaba de pie fuera.
